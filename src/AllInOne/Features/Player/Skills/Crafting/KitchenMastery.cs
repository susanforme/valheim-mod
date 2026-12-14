using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

// The station owner records the cook on each successful placement. This keeps
// different cooks independent and survives station ownership changes.
internal static class KitchenMastery
{
	private static readonly int LevelKey = SaveKeys.SkillCookLevel.GetStableHashCode();
	private static readonly List<int> SlotKeys = new();
	private static float publishAt;

	internal static void ResetSession() => publishAt = 0;

	private static int SlotKey(int slot)
	{
		while (SlotKeys.Count <= slot) SlotKeys.Add((SaveKeys.SkillKitchen + SlotKeys.Count).GetStableHashCode());
		return SlotKeys[slot];
	}

	private static bool Enabled => Settings.Ready && SkillServices.Settings?.KitchenMasteryEnabled.Value == true;

	[HarmonyPatch(typeof(Player), nameof(Player.UpdateStats), typeof(float))]
	private static class PublishLevel
	{
		private static void Postfix(Player __instance)
		{
			if (Settings.Dedicated || __instance != Player.m_localPlayer || Time.unscaledTime < publishAt ||
				!Enabled || !__instance.m_nview || !__instance.m_nview.IsValid() || !__instance.m_nview.IsOwner()) return;
			publishAt = Time.unscaledTime + 1f;
			var actor = __instance.m_nview.GetZDO();
			float level = SkillRuntime.SignedFactor(__instance, Skills.SkillType.Cooking);
			if (!Mathf.Approximately(actor.GetFloat(LevelKey), level)) actor.Set(LevelKey, level);
		}
	}

	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.RPC_AddItem))]
	private static class CaptureCook
	{
		private static void Prefix(CookingStation __instance, long sender, out (int Slot, float Factor) __state)
		{
			__state = (-1, 0);
			var view = __instance.m_nview;
			if (!Enabled || !view || !view.IsValid() || !view.IsOwner() || sender == 0) return;
			int slot = __instance.GetFreeSlot();
			if (slot < 0) return;
			foreach (var player in Player.GetAllPlayers())
			{
				if (!player || player.IsDead() || !player.m_nview || !player.m_nview.IsValid()) continue;
				var actor = player.m_nview.GetZDO();
				if (actor.GetOwner() != sender) continue;
				if (!WorldAccess.Within(player.transform.position, __instance.transform.position, player.m_maxInteractDistance + 1f) ||
					!WorldAccess.CanChange(__instance.transform.position, player.GetPlayerID())) return;
				float factor = !Settings.Dedicated && player == Player.m_localPlayer
					? SkillRuntime.SignedFactor(player, Skills.SkillType.Cooking) : actor.GetFloat(LevelKey);
				__state = (slot, Mathf.Clamp(SkillRuntime.SafeFinite(factor), -1f, 1f));
				return;
			}
		}

		private static void Postfix(CookingStation __instance, string itemName, bool __runOriginal, (int Slot, float Factor) __state)
		{
			if (!__runOriginal || __state.Slot < 0 || __state.Factor == 0) return;
			var view = __instance.m_nview;
			if (!view || !view.IsValid() || !view.IsOwner()) return;
			__instance.GetSlot(__state.Slot, out var added, out var elapsed, out var status, out _);
			if (added == itemName && elapsed == 0 && status == CookingStation.Status.NotDone)
				view.GetZDO().Set(SlotKey(__state.Slot), __state.Factor);
		}
	}

	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.SetSlot))]
	private static class ClearCook
	{
		private static void Postfix(CookingStation __instance, int slot, string itemName, float cookedTime, bool __runOriginal)
		{
			if (!__runOriginal || slot < 0 || slot >= __instance.m_slots.Length ||
				!string.IsNullOrEmpty(itemName) && cookedTime != 0) return;
			var view = __instance.m_nview;
			if (!view || !view.IsValid() || !view.IsOwner()) return;
			var record = view.GetZDO();
			int key = SlotKey(slot);
			if (record.GetFloat(key) != 0) record.Set(key, 0f);
		}
	}

	// Vanilla tests the burn threshold first (cookTime * 2), then doneness.
	// Adjust those reads after Production has applied its speed multiplier.
	// Never change the station's shared conversion or its item definitions.
	[HarmonyPatch(typeof(CookingStation), nameof(CookingStation.UpdateCooking))]
	private static class Thresholds
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			var code = new List<CodeInstruction>(instructions);
			var read = AccessTools.Method(typeof(CookingStation), nameof(CookingStation.GetSlot));
			var cookTime = AccessTools.Field(typeof(CookingStation.ItemConversion), nameof(CookingStation.ItemConversion.m_cookTime));
			int get = code.FindIndex(i => i.Calls(read));
			var loads = code.FindAll(i => i.LoadsField(cookTime));
			if (get < 5 || !code[get - 5].IsLdloc() || loads.Count != 2) return code;
			int burn = code.IndexOf(loads[0]);
			if (burn + 2 >= code.Count || code[burn + 1].opcode != OpCodes.Ldc_R4 ||
				!Equals(code[burn + 1].operand, 2f) || code[burn + 2].opcode != OpCodes.Mul) return code;
			var slot = code[get - 5];
			foreach (var load in loads)
			{
				code.InsertRange(code.IndexOf(load) + 1, new[]
				{
					new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(slot.opcode, slot.operand),
					new CodeInstruction(load == loads[0] ? OpCodes.Ldc_I4_1 : OpCodes.Ldc_I4_0),
					new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(Thresholds), nameof(Adjust)))
				});
			}
			return code;
		}

		private static float Adjust(float duration, CookingStation station, int slot, bool burn)
		{
			if (!Enabled) return duration;
			float factor = station.m_nview.GetZDO().GetFloat(SlotKey(slot));
			if (factor == 0) return duration;
			var settings = SkillServices.Settings;
			float threshold = CraftRewardRules.CookTime(duration, factor, settings.KitchenMasterySpeedAt100.Value,
				settings.KitchenMasteryBurnGraceAt100.Value, burn);
			return burn ? threshold * .5f : threshold;
		}
	}
}
