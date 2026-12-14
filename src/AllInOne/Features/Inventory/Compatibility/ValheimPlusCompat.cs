using SlotSettings = ExtraSlots.ExtraSlots;
using System;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.InventoryFeatures;

internal static class ValheimPlusCompat
{
	[HarmonyPatch]
	private static class ValheimPlus_ValheimPlusPlugin_PatchAll_ReapplyCompatibility
	{
		private static MethodBase target;

		private static bool Prepare()
		{
			if (!IsActive || assembly == null)
			{
				return false;
			}
			Type type = assembly.GetType("ValheimPlus.ValheimPlusPlugin", throwOnError: false);
			if ((object)target == null)
			{
				target = ((type != null) ? AccessTools.Method(type, "PatchAll") : null);
			}
			return target != null;
		}

		private static MethodBase TargetMethod()
		{
			return target;
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			ApplyCompatibilityPatches();
		}
	}

	public const string GUID = "org.bepinex.plugins.valheim_plus";

	private const string VPlusHarmonyID = "mod.valheim_plus";

	private static readonly System.Version MinimumSupportedVersion = new System.Version(0, 10, 1, 1);

	private static PluginInfo plugin;

	private static Assembly assembly;

	private static ConfigEntry<bool> playerEnabled;

	private static ConfigEntry<float> baseMegingjordBuff;

	internal static bool IsActive => plugin != null && IsSupportedVersion(plugin.Metadata.Version);

	internal static void CheckForCompatibility()
	{
		if (Chainloader.PluginInfos.TryGetValue("org.bepinex.plugins.valheim_plus", out plugin))
		{
			if (!IsSupportedVersion(plugin.Metadata.Version))
			{
				SlotSettings.LogWarning($"ValheimPlus compatibility requires {MinimumSupportedVersion} or newer. Found {plugin.Metadata.Version}; no compatibility patches were applied.");
				plugin = null;
				return;
			}
			assembly = plugin.Instance.GetType().Assembly;
			plugin.Instance.Config.TryGetEntry("Player", "enabled", out playerEnabled);
			plugin.Instance.Config.TryGetEntry("Player", "baseMegingjordBuff", out baseMegingjordBuff);
			ApplyCompatibilityPatches();
		}
	}

	private static bool IsSupportedVersion(System.Version version)
	{
		return version != null && version.CompareTo(MinimumSupportedVersion) >= 0;
	}

	private static void ApplyCompatibilityPatches()
	{
		if (IsActive)
		{
			assembly.RemoveHarmonyPatch(typeof(Player), "SetInventorySize", "ValheimPlus.GameClasses.Player_SetInventorySize_Patch", "Transpiler", "let ExtraSlots own player inventory topology");
			assembly.RemoveHarmonyPatch(typeof(Player), "Load", "ValheimPlus.GameClasses.Player_Load_InventorySize_Patch", "Prefix", "let ExtraSlots own player inventory topology");
			assembly.RemoveHarmonyPatch(typeof(Player), "OnSpawned", "ValheimPlus.GameClasses.Player_OnSpawned_InventorySize_Patch", "Postfix", "let ExtraSlots own player inventory topology");
			OrderAutoStackAroundExtraSlots();
		}
	}

	private static void OrderAutoStackAroundExtraSlots()
	{
		MethodBase methodBase = AccessTools.Method(typeof(Inventory), "StackAll", new Type[2]
		{
			typeof(Inventory),
			typeof(bool)
		});
		Type type = assembly?.GetType("ValheimPlus.GameClasses.Inventory_StackAll_Patch", throwOnError: false);
		if (methodBase == null || type == null)
		{
			return;
		}
		MethodInfo prefix = AccessTools.Method(type, "Prefix");
		MethodInfo postfix = AccessTools.Method(type, "Postfix");
		if (prefix == null || postfix == null)
		{
			return;
		}
		Patches patchInfo = Harmony.GetPatchInfo(methodBase);
		Patch patch = patchInfo?.Prefixes.FirstOrDefault((Patch entry) => entry.owner == "mod.valheim_plus" && entry.PatchMethod == prefix);
		Patch patch2 = patchInfo?.Postfixes.FirstOrDefault((Patch entry) => entry.owner == "mod.valheim_plus" && entry.PatchMethod == postfix);
		if (patch != null && patch2 != null)
		{
			bool flag = patch.before?.Contains(SlotSettings.instance.harmony.Id) ?? false;
			bool flag2 = patch2.after?.Contains(SlotSettings.instance.harmony.Id) ?? false;
			if (!(flag && flag2))
			{
				assembly.RemoveHarmonyPatch(methodBase, "ValheimPlus.GameClasses.Inventory_StackAll_Patch", "Prefix", "reorder Auto Stack before ExtraSlots protected-item handling");
				assembly.RemoveHarmonyPatch(methodBase, "ValheimPlus.GameClasses.Inventory_StackAll_Patch", "Postfix", "reorder Auto Stack after ExtraSlots protected-item handling");
				string[] before = (patch.before ?? Array.Empty<string>()).Append(SlotSettings.instance.harmony.Id).Distinct().ToArray();
				string[] after = (patch2.after ?? Array.Empty<string>()).Append(SlotSettings.instance.harmony.Id).Distinct().ToArray();
				Harmony harmony = new Harmony("mod.valheim_plus");
				harmony.Patch(methodBase, new HarmonyMethod(prefix)
				{
					priority = patch.priority,
					before = before,
					after = patch.after
				}, new HarmonyMethod(postfix)
				{
					priority = patch2.priority,
					before = patch2.before,
					after = after
				});
				SlotSettings.LogDebug("Ordered ValheimPlus Auto Stack outside ExtraSlots protected-item StackAll scope.");
			}
		}
	}

	internal static StatusEffect ProjectCarryWeightEffect(StatusEffect effect)
	{
		if (IsActive)
		{
			ConfigEntry<bool> configEntry = playerEnabled;
			if (configEntry != null && configEntry.Value && baseMegingjordBuff != null && effect is SE_Stats { m_addMaxCarryWeight: 0 } sE_Stats)
			{
				SE_Stats sE_Stats2 = (SE_Stats)sE_Stats.Clone();
				sE_Stats2.m_addMaxCarryWeight = sE_Stats2.m_addMaxCarryWeight - 150f + baseMegingjordBuff.Value;
				return sE_Stats2;
			}
		}
		return effect;
	}
}
