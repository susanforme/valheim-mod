using System;
using AllInOne.InventoryFeatures;
using UnityEngine;

namespace AllInOne;

internal static class WildRarity
{
	private delegate bool TryRarity(ItemDrop.ItemData item, ref int rarity);
	private static readonly Type Beam;
	private static readonly TryRarity TryGet;
	private static readonly Func<int, string> GetColor;
	private static bool warned;

	// Bind once, after InventoryModule has resolved the optional plugin.
	static WildRarity()
	{
		var assembly = EpicLootCompat.assembly;
		Beam = assembly?.GetType("EpicLoot.LootBeams.LootBeam");
		var api = assembly?.GetType("EpicLoot.API");
		if (api == null) return;
		TryGet = (TryRarity)Delegate.CreateDelegate(typeof(TryRarity), api, "TryGetRarity", false, false);
		GetColor = (Func<int, string>)Delegate.CreateDelegate(typeof(Func<int, string>), api, "GetRarityColorByIndex", false, false);
	}

	// Read only the public rarity API. Do not change the beam, even when Epic
	// Loot hides it because its beam budget is exhausted.
	internal static bool Resolve(Behaviour target, ref Color color, out bool rarity)
	{
		rarity = false;
		if (!EpicLootCompat.isEnabled) return true;
		var drop = target as ItemDrop ?? (target as PickableItem)?.m_itemPrefab;
		if (!drop) return true;
		try
		{
			int index = 0;
			if (TryGet != null && TryGet(drop.m_itemData, ref index))
			{
				rarity = true;
				return GetColor != null && ColorUtility.TryParseHtmlString(GetColor(index), out color);
			}
			return Beam == null || !drop.GetComponent(Beam);
		}
		catch (Exception error)
		{
			if (!warned) AllInOnePlugin.Log.LogWarning("Skipped wild loot outline after Epic Loot API failure: " + error.Message);
			warned = true;
			return false;
		}
	}
}
