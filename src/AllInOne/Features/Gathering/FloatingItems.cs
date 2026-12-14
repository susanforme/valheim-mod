// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class FloatingItems
{
	private static Floating _template;

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.FloatingItems != null)
			{
				return AllInOnePlugin.FloatingItems.Value;
			}
			return false;
		}
	}

	internal static void Add(ItemDrop item)
	{
		GameObject gameObject = item.gameObject;
		if (!(gameObject.GetComponent<Floating>() != null) && !(gameObject.GetComponent<Rigidbody>() == null) && !(gameObject.GetComponentInChildren<Collider>() == null) && !(gameObject.GetComponent<ZNetView>() == null))
		{
			Floating floating = gameObject.AddComponent<Floating>();
			Floating floating2 = Template();
			if (!(floating2 == null))
			{
				floating.m_waterLevelOffset = floating2.m_waterLevelOffset;
				floating.m_forceDistance = floating2.m_forceDistance;
				floating.m_force = floating2.m_force;
				floating.m_balanceForceFraction = floating2.m_balanceForceFraction;
				floating.m_damping = floating2.m_damping;
				floating.m_impactEffects = floating2.m_impactEffects;
			}
		}
	}

	private static Floating Template()
	{
		if (_template != null)
		{
			return _template;
		}
		if (ObjectDB.instance == null)
		{
			return null;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("Wood");
		if (itemPrefab != null)
		{
			_template = itemPrefab.GetComponent<Floating>();
		}
		return _template;
	}
}

[HarmonyPatch(typeof(ItemDrop), "Awake")]
internal static class Patch_ItemDrop_Awake_Floating
{
	private static void Postfix(ItemDrop __instance)
	{
		if (FloatingItems.Enabled && !(__instance == null))
		{
			FloatingItems.Add(__instance);
		}
	}
}
