// Client-only presentation. No game state is written by the hover patches.
using System;
using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Domestication.Display;

[HarmonyPatch]
internal static class TameHover
{
	private static RectTransform label;
	private static float original;
	private static bool Holding(Player player) => TameModule.Active && player &&
		TameModule.useTamingTool.Value && player.GetCurrentWeapon()?.m_dropPrefab?.name == "LMTY_TamingTool";

	internal static void Reset()
	{
		if (label) label.sizeDelta = new Vector2(original,label.sizeDelta.y);
		label = null;
	}

	internal static void Tick()
	{
		if (!Hud.instance || !Hud.instance.m_hoverName || !TameModule.increaseHoverWidth.Value || !Holding(Player.m_localPlayer))
		{
			if (label) Reset();
			return;
		}
		var rect = Hud.instance.m_hoverName.rectTransform;
		if (rect != label)
		{
			Reset();
			label = rect;
			original = label.sizeDelta.x;
		}
		rect.sizeDelta = new Vector2(original * TameModule.HoverWidthMultiplier.Value,rect.sizeDelta.y);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player),"FindHoverObject")]
	private static void Extend(Player __instance, out float __state)
	{
		__state = __instance.m_maxInteractDistance;
		if (Holding(__instance)) __instance.m_maxInteractDistance = TameModule.increasedInteractDistance.Value;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player),"FindHoverObject")]
	private static void Restore(Player __instance, float __state, ref GameObject hover, Character hoverCreature)
	{
		__instance.m_maxInteractDistance = __state;
		if (!Holding(__instance)) return;
		if (hoverCreature && Vector3.Distance(hoverCreature.transform.position,__instance.transform.position) <= TameModule.increasedInteractDistance.Value)
		{
			if (!hover) hover = hoverCreature.gameObject;
		}
		if (hover && !hover.GetComponentInParent<Character>() && Vector3.Distance(hover.transform.position,__instance.transform.position) > __state)
			hover = null;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Character),nameof(Character.GetHoverText))]
	private static void Describe(Character __instance, ref string __result)
	{
		if (!Holding(Player.m_localPlayer) || !__instance.TryGetComponent<Tameable>(out var tame) ||
			!tame.m_nview || !tame.m_nview.IsValid() ||
			!TameModule.Rules.TryGetValue(Utils.GetPrefabName(__instance.name),out var rule)) return;
		string details;
		if (__instance.IsTamed()) details = Breeding(__instance);
		else
		{
			details = TameModule.CanEat(tame.m_nview.GetZDO()) ?
				Loc.T("TameHover.Taming_s", Mathf.CeilToInt(tame.GetRemainingTime()), tame.m_tamingTime) : Loc.T("TameHover.Taming_not_unlocked");
			if (rule.Trades.Count > 0)
				details += Loc.T("TameHover.Recruit_with") + string.Join(Loc.T("common.list"), rule.Trades.Select(t =>
					(ObjectDB.instance.GetItemPrefab(t.Key)?.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_name ?? t.Key) + " × " + t.Value));
		}
		var ai = tame.GetComponent<MonsterAI>();
		if (ai && ai.m_consumeItems.Count > 0)
			details += Loc.T("TameHover.Accepts") + string.Join(Loc.T("common.list"), ai.m_consumeItems.Where(i => i).Select(i => i.m_itemData.m_shared.m_name));
		__result += "\n" + Localization.instance.Localize(details);
	}

	private static string Breeding(Character creature)
	{
		if (!creature.TryGetComponent<Procreation>(out var proc) || !proc.m_offspring) return Loc.T("TameHover.Cannot_breed");
		if (proc.IsDue()) return Loc.T("TameHover.Due_soon");
		if (proc.IsPregnant())
		{
			var start = proc.m_nview.GetZDO().GetLong(ZDOVars.s_pregnant);
			var remaining = proc.m_pregnancyDuration - (ZNet.instance.GetTime().Ticks - start) / (double)TimeSpan.TicksPerSecond;
			return Loc.T("TameHover.Pregnant_due_in_s", Math.Max(0,Math.Ceiling(remaining)));
		}
		if (!proc.ReadyForProcreation()) return Loc.T("TameHover.Needs_food_to_breed");
		var prefab = ZNetScene.instance.GetPrefab(proc.m_nview.GetZDO().GetPrefab());
		var position = proc.transform.position;
		if (SpawnSystem.GetNrOfInstances(prefab,position,proc.m_totalCheckRange) +
			SpawnSystem.GetNrOfInstances(proc.m_offspring,position,proc.m_totalCheckRange) >= proc.m_maxCreatures)
			return Loc.T("TameHover.Too_many_nearby_creatures");
		return SpawnSystem.GetNrOfInstances(prefab,position,proc.m_partnerCheckRange,false,true) < 2 ? Loc.T("TameHover.Needs_a_mate") : Loc.T("TameHover.Ready_to_breed");
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ItemDrop),nameof(ItemDrop.GetHoverText))]
	private static void Egg(ItemDrop __instance, ref string __result)
	{
		if (!TameModule.Active || !__instance.m_nview || !__instance.m_nview.IsValid() ||
			!__instance.GetComponent<EggGrow>()) return;
		var key = __instance.m_itemData.m_stack > 1 ? "$item_chicken_egg_stacked" :
			__instance.m_nview.GetZDO().GetFloat(ZDOVars.s_growStart) > 0 ? "$item_chicken_egg_warm" : "$item_chicken_egg_cold";
		string status = Localization.instance.Localize(key);
		if (!string.IsNullOrEmpty(__result) && !__result.Contains(status)) __result += " " + status;
	}
}
