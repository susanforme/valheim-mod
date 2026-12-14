using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch.Client;

[HarmonyPatch]
internal static class RemoteVisibility
{
	private sealed class Sample
	{
		internal ZDO Data;
		internal uint Revision;
		internal float Since, Check;
		internal bool Grounded;
	}

	private static readonly ConditionalWeakTable<ZNetView, Sample> Samples = new();
	private static int? ground;

	private static Sample Stalled(ZNetView view)
	{
		if (!view || !view.IsValid() || view.IsOwner()) return null;
		var current = view.GetZDO();
		var sample = Samples.GetOrCreateValue(view);
		if (!ReferenceEquals(current, sample.Data) || current.DataRevision != sample.Revision)
		{
			sample.Data = current;
			sample.Revision = current.DataRevision;
			sample.Since = Time.time;
		}
		return Time.time - sample.Since >= 3 ? sample : null;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Fish), "SetVisible", typeof(bool))]
	private static void FishVisibility(Fish __instance, ref bool visible)
	{
		if (!visible || !Performance.Fish.Value || Stalled(__instance.m_nview) is not { } sample) return;
		float surface = __instance.m_inWater;
		if (surface <= -10000)
		{
			if (!ZoneSystem.instance) return;
			surface = ZoneSystem.instance.m_waterLevel + 3;
		}
		var position = __instance.transform.position;
		if (position.y - __instance.m_height <= surface + 0.5f) return;
		if (Time.time >= sample.Check)
		{
			ground ??= LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "terrain", "vehicle");
			sample.Grounded = Physics.Raycast(position + Vector3.up * 0.1f, Vector3.down, 1.1f, ground.Value, QueryTriggerInteraction.Ignore);
			sample.Check = Time.time + 1;
		}
		visible = sample.Grounded;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Character), "SetVisible", typeof(bool))]
	private static void SeaVisibility(Character __instance, ref bool visible)
	{
		if (!visible || !Performance.Sea.Value || !__instance.m_canSwim || __instance.IsPlayer() ||
			__instance.GetBaseAI() is not MonsterAI { m_avoidLand: true, m_avoidWater: false } ||
			Stalled(__instance.m_nview) == null || __instance.IsTamed()) return;
		float level = __instance.GetLiquidLevel();
		if (level > -10000 && __instance.transform.position.y > level - __instance.m_swimDepth + 0.75f) visible = false;
	}
}

[HarmonyPatch(typeof(Minimap), "UpdatePins")]
internal static class PlayerMarkers
{
	private static readonly List<Transform> Top = new();

	[HarmonyPriority(Priority.Last)]
	private static void Postfix(Minimap __instance)
	{
		if (!Performance.Players.Value || __instance.m_playerPins == null || __instance.m_playerPins.Count == 0) return;
		var root = __instance.m_mode == Minimap.MapMode.Large ? __instance.m_pinRootLarge : __instance.m_pinRootSmall;
		if (!root) return;
		Top.Clear();
		foreach (var pin in __instance.m_playerPins)
			if (pin.m_uiElement && pin.m_uiElement.parent == root) Top.Add(pin.m_uiElement);
		if (PortalMap.Active)
			foreach (var pin in __instance.m_pins)
				if (pin.m_type == Minimap.PinType.Icon4 && pin.m_uiElement && pin.m_uiElement.parent == root) Top.Add(pin.m_uiElement);
		int start = root.childCount - Top.Count;
		for (int i = 0; i < Top.Count; ++i)
			if (Top[i].GetSiblingIndex() != start + i)
			{
				foreach (var marker in Top) marker.SetAsLastSibling();
				break;
			}
		Top.Clear();
	}
}
