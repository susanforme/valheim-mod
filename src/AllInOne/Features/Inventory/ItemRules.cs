using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static partial class InventorySize
{
	private const int MaximumStack = 9999;
	private const float MaximumWeight = 100000f;

	private sealed class StackState
	{
		internal WeakReference<ItemDrop.ItemData.SharedData> Shared;
		internal int Original, Applied;
		internal string Prefab;
	}

	private sealed class WeightState { internal int Revision; }

	private static readonly ConditionalWeakTable<ItemDrop.ItemData.SharedData, StackState> StackStates = new();
	private static readonly List<StackState> TrackedStacks = new();
	private static readonly ConditionalWeakTable<Inventory, WeightState> WeightStates = new();
	private static readonly Dictionary<string, int> StackOverrides = new(StringComparer.Ordinal);
	private static readonly Dictionary<string, float> WeightOverrides = new(StringComparer.Ordinal);

	private static ConfigEntry<float> stackMultiplier, weightMultiplier;
	private static ConfigEntry<bool> weightEnabled;
	private static ConfigEntry<string> stackOverrides, weightOverrides;
	private static (int Limit, float Multiplier, string Overrides) appliedStacks = (0, 0f, "");
	private static (bool Enabled, float Multiplier, string Overrides) appliedWeights = (false, 1f, "");
	private static ObjectDB appliedDatabase;
	private static List<GameObject> appliedItems;
	private static int appliedItemCount, weightRevision, stacksSincePruned;
	private static bool refreshingDatabase;

	[ThreadStatic] private static Inventory loadingInventory;

	internal static void Bind()
	{
		const string section = "9. Inventory";
		stackMultiplier = Settings.Bind(section, "StackSizeMultiplier", 0f, Loc.T("inventory.rules.stackMultiplier"),
			Loc.T("inventory.rules.stackMultiplier.help"), new AcceptableValueRange<float>(0f, 100f));
		stackOverrides = Settings.Bind(section, "StackSizeOverrides", "", Loc.T("inventory.rules.stackOverrides"),
			Loc.T("inventory.rules.stackOverrides.help"));
		weightEnabled = Settings.Bind(section, "ItemWeightRules", false, Loc.T("inventory.rules.weightEnabled"),
			Loc.T("inventory.rules.weightEnabled.help"));
		weightMultiplier = Settings.Bind(section, "ItemWeightMultiplier", 1f, Loc.T("inventory.rules.weightMultiplier"),
			Loc.T("inventory.rules.weightMultiplier.help"), new AcceptableValueRange<float>(0f, 100f));
		weightOverrides = Settings.Bind(section, "ItemWeightOverrides", "", Loc.T("inventory.rules.weightOverrides"),
			Loc.T("inventory.rules.weightOverrides.help"));
	}

	internal static bool IsServerPatch(Type type) =>
		type == typeof(Patch_ObjectDB_Awake) || type == typeof(Patch_ObjectDB_CopyOtherDB) ||
		type == typeof(Patch_Inventory_Load) || type == typeof(Patch_Inventory_LoadWithFlag) ||
		type == typeof(Patch_Inventory_LoadOld) || type == typeof(Patch_Inventory_AddItem_NoTruncate) ||
		type == typeof(Patch_ItemDrop_StackRules) || type == typeof(Patch_ItemWeight) ||
		type == typeof(Patch_ItemUnitWeight) || type == typeof(Patch_Inventory_RuleWeight) ||
		type == typeof(Patch_Inventory_RuleSession) || type == typeof(Patch_ItemSplitLegacyStack);

	internal static void EnforceStackSize()
	{
		var player = Player.m_localPlayer;
		if (player) RefreshInventoryWeight(player.GetInventory());
	}

	internal static void EnsurePrefabs()
	{
		if (stackMultiplier == null || refreshingDatabase) return;
		bool ready = Settings.Ready;
		float stackFactor = stackMultiplier.Value;
		float weightFactor = weightMultiplier.Value;
		var newStacks = ready && AllInOnePlugin.BigStacks.Value
			? (AllInOnePlugin.MaxStackSize.Value, float.IsNaN(stackFactor) ? 0f : stackFactor, stackOverrides.Value)
			: (0, 0f, "");
		var newWeights = ready && weightEnabled.Value
			? (true, float.IsNaN(weightFactor) ? 1f : weightFactor, weightOverrides.Value)
			: (false, 1f, "");
		if (appliedWeights != newWeights)
		{
			appliedWeights = newWeights;
			WeightOverrides.Clear();
			foreach (var rule in ParseRules(newWeights.Item3))
				if (float.TryParse(rule.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float amount) &&
					amount >= 0 && amount <= MaximumWeight) WeightOverrides[rule.Key] = amount;
			weightRevision++;
		}
		bool stackRulesChanged = appliedStacks != newStacks;
		if (stackRulesChanged)
		{
			appliedStacks = newStacks;
			StackOverrides.Clear();
			foreach (var rule in ParseRules(newStacks.Item3))
				if (int.TryParse(rule.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int amount) &&
					amount >= 1 && amount <= MaximumStack) StackOverrides[rule.Key] = amount;
		}

		var database = ObjectDB.instance;
		var items = database ? database.m_items : null;
		int itemCount = items?.Count ?? 0;
		if (!stackRulesChanged && ReferenceEquals(appliedDatabase, database) && ReferenceEquals(appliedItems, items) &&
			appliedItemCount == itemCount) return;
		appliedDatabase = database;
		appliedItems = items;
		appliedItemCount = itemCount;
		refreshingDatabase = true;
		try
		{
			if (items != null)
				foreach (var prefab in items)
					if (prefab && prefab.TryGetComponent<ItemDrop>(out var drop))
						TrackStack(drop.m_itemData.m_shared, prefab.name);
			ApplyTrackedStacks();
		}
		finally { refreshingDatabase = false; }
	}

	private static IEnumerable<KeyValuePair<string, string>> ParseRules(string text)
	{
		foreach (string entry in (text ?? "").Split(','))
		{
			int equals = entry.IndexOf('=');
			if (equals <= 0) continue;
			string prefab = entry.Substring(0, equals).Trim();
			if (prefab.Length != 0)
				yield return new KeyValuePair<string, string>(prefab, entry.Substring(equals + 1).Trim());
		}
	}

	private static StackState TrackStack(ItemDrop.ItemData.SharedData shared, string prefab, StackState template = null)
	{
		if (StackStates.TryGetValue(shared, out var existing)) return existing;
		int current = shared.m_maxStackSize;
		var tracked = new StackState
		{
			Shared = new WeakReference<ItemDrop.ItemData.SharedData>(shared),
			Prefab = prefab,
			Original = template != null && template.Applied == current ? template.Original : current,
			Applied = current
		};
		StackStates.Add(shared, tracked);
		TrackedStacks.Add(tracked);
		if (++stacksSincePruned >= 1024)
		{
			stacksSincePruned = 0;
			TrackedStacks.RemoveAll(state => !state.Shared.TryGetTarget(out _));
		}
		return tracked;
	}

	private static void ApplyStack(ItemDrop.ItemData.SharedData shared, StackState state)
	{
		if (shared.m_maxStackSize != state.Applied) state.Original = shared.m_maxStackSize;
		int target = state.Original;
		if (target > 1 && appliedStacks.Limit > 0 && Settings.Ready)
		{
			if (StackOverrides.TryGetValue(state.Prefab, out int value)) target = value;
			else if (appliedStacks.Multiplier > 0)
				target = Mathf.Clamp(Mathf.RoundToInt(target * appliedStacks.Multiplier), 1, MaximumStack);
			else target = Math.Max(target, appliedStacks.Limit);
		}
		shared.m_maxStackSize = state.Applied = target;
	}

	private static void ApplyTrackedStacks()
	{
		for (int i = TrackedStacks.Count - 1; i >= 0; i--)
		{
			var state = TrackedStacks[i];
			if (state.Shared.TryGetTarget(out var shared)) ApplyStack(shared, state);
			else
			{
				TrackedStacks[i] = TrackedStacks[TrackedStacks.Count - 1];
				TrackedStacks.RemoveAt(TrackedStacks.Count - 1);
			}
		}
	}

	internal static void ObserveItem(ItemDrop.ItemData item)
	{
		if (item?.m_shared == null || !item.m_dropPrefab) return;
		var shared = item.m_shared;
		if (!StackStates.TryGetValue(shared, out var tracked))
		{
			var prefab = item.m_dropPrefab;
			StackState template = null;
			if (prefab.TryGetComponent<ItemDrop>(out var drop) && drop.m_itemData.m_shared != shared)
				template = TrackStack(drop.m_itemData.m_shared, prefab.name);
			tracked = TrackStack(shared, prefab.name, template);
		}
		ApplyStack(shared, tracked);
	}

	internal static void ResetStackRules()
	{
		appliedStacks = (0, 0, "");
		appliedDatabase = null;
		appliedItems = null;
		appliedItemCount = 0;
		StackOverrides.Clear();
		ApplyTrackedStacks();
		if (appliedWeights.Enabled) weightRevision++;
		appliedWeights = (false, 1f, "");
		WeightOverrides.Clear();
	}

	internal static float WeightAdjustment(ItemDrop.ItemData item)
	{
		if (!appliedWeights.Enabled || !Settings.Ready || item?.m_shared == null) return 0f;
		float original = item.m_shared.m_weight;
		string prefab = item.m_dropPrefab ? item.m_dropPrefab.name :
			StackStates.TryGetValue(item.m_shared, out var stack) ? stack.Prefab : null;
		float effective = prefab != null && WeightOverrides.TryGetValue(prefab, out float weight)
			? weight : Mathf.Clamp(original * appliedWeights.Multiplier, 0f, MaximumWeight);
		float qualityFactor = 1f + (item.m_quality - 1) * item.m_shared.m_scaleWeightByQuality;
		return (effective - original) * qualityFactor;
	}

	internal static void RefreshInventoryWeight(Inventory inventory)
	{
		if (weightRevision == 0 || inventory == null || inventory.m_temoraryInventory) return;
		var state = WeightStates.GetValue(inventory, _ => new WeightState());
		if (state.Revision == weightRevision) return;
		// Mark before computing equipped backpacks, whose contents can ask for their own weight.
		state.Revision = weightRevision;
		inventory.UpdateTotalWeight();
	}

	internal static Inventory BeginInventoryLoad(Inventory inventory)
	{
		EnsurePrefabs();
		var previous = loadingInventory;
		loadingInventory = inventory;
		return previous;
	}

	internal static void EndInventoryLoad(Inventory previous) => loadingInventory = previous;

	// The game serializes the saved quantity as a ushort. Keep an existing oversized
	// stack in its original slot where possible. Its room for new items stays zero.
	internal static int ClampNewStack(int stack, int limit, Inventory inventory) =>
		ReferenceEquals(loadingInventory, inventory) && stack <= ushort.MaxValue ? stack : Mathf.Min(stack, limit);
}

[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.Awake))]
internal static class Patch_ObjectDB_Awake
{
	private static void Postfix() => InventorySize.EnsurePrefabs();
}

[HarmonyPatch(typeof(ObjectDB), nameof(ObjectDB.CopyOtherDB))]
internal static class Patch_ObjectDB_CopyOtherDB
{
	private static void Postfix() => InventorySize.EnsurePrefabs();
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.Load), typeof(ZPackage))]
internal static class Patch_Inventory_Load
{
	private static void Prefix(Inventory __instance, out Inventory __state) => __state = InventorySize.BeginInventoryLoad(__instance);
	private static void Finalizer(Inventory __state) => InventorySize.EndInventoryLoad(__state);
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.Load), typeof(ZPackage), typeof(bool))]
internal static class Patch_Inventory_LoadWithFlag
{
	private static void Prefix(Inventory __instance, out Inventory __state) => __state = InventorySize.BeginInventoryLoad(__instance);
	private static void Finalizer(Inventory __state) => InventorySize.EndInventoryLoad(__state);
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.LoadOld))]
internal static class Patch_Inventory_LoadOld
{
	private static void Prefix(Inventory __instance, out Inventory __state) => __state = InventorySize.BeginInventoryLoad(__instance);
	private static void Finalizer(Inventory __state) => InventorySize.EndInventoryLoad(__state);
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.AddItem), typeof(int), typeof(int), typeof(float), typeof(Vector2i),
	typeof(bool), typeof(int), typeof(int), typeof(long), typeof(string), typeof(Dictionary<string, string>),
	typeof(int), typeof(bool), typeof(bool), typeof(bool))]
internal static class Patch_Inventory_AddItem_NoTruncate
{
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var stackLimit = AccessTools.Field(typeof(ItemDrop.ItemData.SharedData), nameof(ItemDrop.ItemData.SharedData.m_maxStackSize));
		var quantity = AccessTools.Field(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.m_stack));
		var min = AccessTools.Method(typeof(Mathf), nameof(Mathf.Min), new[] { typeof(int), typeof(int) });
		for (int i = 1; i + 1 < code.Count; i++)
		{
			if (!code[i - 1].LoadsField(stackLimit) || !code[i].Calls(min) ||
				code[i + 1].opcode != OpCodes.Stfld || !Equals(code[i + 1].operand, quantity)) continue;
			var loadInventory = new CodeInstruction(OpCodes.Ldarg_0);
			code[i].MoveLabelsTo(loadInventory);
			code[i].MoveBlocksTo(loadInventory);
			code[i].operand = AccessTools.Method(typeof(InventorySize), nameof(InventorySize.ClampNewStack));
			code.Insert(i, loadInventory);
			return code;
		}
		AllInOnePlugin.Log.LogWarning(Loc.T("inventory.rules.saveGuardUnavailable"));
		return code;
	}
}

[HarmonyPatch(typeof(ItemDrop), nameof(ItemDrop.Awake))]
internal static class Patch_ItemDrop_StackRules
{
	private static void Postfix(ItemDrop __instance) => InventorySize.ObserveItem(__instance.m_itemData);
}

[HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetWeight))]
internal static class Patch_ItemWeight
{
	[HarmonyBefore(global::ExtraSlots.ExtraSlots.pluginID)]
	private static void Postfix(ItemDrop.ItemData __instance, int stackOverride, ref float __result)
	{
		// The base item is adjusted without scaling contents added by AdventureBackpacks.
		__result += InventorySize.WeightAdjustment(__instance) * (stackOverride >= 0 ? stackOverride : __instance.m_stack);
	}
}

[HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.GetNonStackedWeight))]
internal static class Patch_ItemUnitWeight
{
	private static void Postfix(ItemDrop.ItemData __instance, ref float __result) => __result += InventorySize.WeightAdjustment(__instance);
}

[HarmonyPatch(typeof(Inventory), nameof(Inventory.GetTotalWeight))]
internal static class Patch_Inventory_RuleWeight
{
	private static void Prefix(Inventory __instance) => InventorySize.RefreshInventoryWeight(__instance);
}

[HarmonyPatch(typeof(ZNet), nameof(ZNet.OnDestroy))]
internal static class Patch_Inventory_RuleSession
{
	private static void Postfix(ZNet __instance)
	{
		if (ZNet.instance == null || ReferenceEquals(__instance, ZNet.instance)) InventorySize.ResetStackRules();
	}
}

[HarmonyPatch(typeof(ItemDrop.ItemData), nameof(ItemDrop.ItemData.CanRemoveFromStack))]
internal static class Patch_ItemSplitLegacyStack
{
	private static void Postfix(ItemDrop.ItemData __instance, ref bool __result) => __result |= __instance.m_stack > 1;
}
