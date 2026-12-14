// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class WispLight
{
	private static Dictionary<string, float> _baseRange;

	private static Dictionary<string, float> BaseRange()
	{
		if (_baseRange != null)
		{
			return _baseRange;
		}
		if (ObjectDB.instance == null)
		{
			return null;
		}
		List<StatusEffect> list = new List<StatusEffect>(ObjectDB.instance.m_StatusEffects);
		foreach (GameObject item in ObjectDB.instance.m_items)
		{
			ItemDrop itemDrop = ((item != null) ? item.GetComponent<ItemDrop>() : null);
			if (itemDrop != null && itemDrop.m_itemData.m_shared.m_equipStatusEffect != null)
			{
				list.Add(itemDrop.m_itemData.m_shared.m_equipStatusEffect);
			}
		}
		Dictionary<string, float> dictionary = new Dictionary<string, float>();
		foreach (StatusEffect item2 in list)
		{
			SE_Demister sE_Demister = item2 as SE_Demister;
			if (!(sE_Demister == null) && !(sE_Demister.m_ballPrefab == null))
			{
				ParticleSystemForceField componentInChildren = sE_Demister.m_ballPrefab.GetComponentInChildren<ParticleSystemForceField>(includeInactive: true);
				if (componentInChildren != null)
				{
					dictionary[sE_Demister.m_ballPrefab.name] = componentInChildren.endRange;
				}
			}
		}
		if (dictionary.Count > 0)
		{
			_baseRange = dictionary;
		}
		return dictionary;
	}

	internal static void Apply(Demister demister)
	{
		if (demister == null || demister.m_forceField == null || AllInOnePlugin.WispRange == null)
		{
			return;
		}
		Dictionary<string, float> dictionary = BaseRange();
		if (dictionary != null && dictionary.TryGetValue(Utils.GetPrefabName(demister.transform.root.gameObject), out var value))
		{
			float num = value * Mathf.Clamp(AllInOnePlugin.WispRange.Value, 50f, 500f) / 100f;
			if (!Mathf.Approximately(demister.m_forceField.endRange, num))
			{
				demister.m_forceField.endRange = num;
			}
		}
	}

	internal static void ApplyAll()
	{
		foreach (Demister demister in Demister.GetDemisters())
		{
			Apply(demister);
		}
	}
}

[HarmonyPatch(typeof(Demister), "OnEnable")]
internal static class Patch_Demister_OnEnable
{
	private static void Postfix(Demister __instance)
	{
		WispLight.Apply(__instance);
	}
}
