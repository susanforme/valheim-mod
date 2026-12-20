using System;
using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot.General;

internal static class Extensions
{
	public static List<T> shuffleList<T>(this List<T> inputList)
	{
		return inputList.shuffleList(null);
	}

	public static List<T> shuffleList<T>(this List<T> inputList, System.Random random)
	{
		T val = default;
		List<T> list = new List<T>();
		list.AddRange(inputList);
		int count = inputList.Count;
		for (int i = 0; i < count; i++)
		{
			int index = random?.Next(i, count) ?? UnityEngine.Random.Range(i, count);
			val = list[i];
			list[i] = list[index];
			list[index] = val;
		}
		return list;
	}

	public static bool EpicLootHasElementalDamage(this ItemDrop.ItemData item)
	{
		return item.m_shared.m_damages.m_fire + item.m_shared.m_damages.m_frost + item.m_shared.m_damages.m_lightning + item.m_shared.m_damages.m_poison + item.m_shared.m_damages.m_spirit > 0f;
	}

	public static float EpicLootGetTotalDamage(this HitData.DamageTypes damage)
	{
		return damage.GetTotalDamage() - damage.m_chop - damage.m_pickaxe;
	}

	public static float EpicLootGetTotalDamageAgainstPlayer(this HitData.DamageTypes damage)
	{
		return damage.GetTotalDamage() - damage.m_chop - damage.m_pickaxe - damage.m_spirit;
	}

	public static bool TryLocalize(string token, out string localized)
	{
		localized = Localization.instance.Localize("$" + token);
		return !string.Equals(localized, "[" + token + "]", StringComparison.Ordinal);
	}
}
