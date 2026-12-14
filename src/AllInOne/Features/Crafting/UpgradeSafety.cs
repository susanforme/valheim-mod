// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class UpgradeSafety
{
	private struct Original
	{
		internal float UpgradeChance;

		internal float BreakChance;
	}

	private static readonly Dictionary<ItemDrop.ItemData.SharedData, Original> Originals = new Dictionary<ItemDrop.ItemData.SharedData, Original>();

	private static ObjectDB database;
	private static bool noBreak, always;

	internal static void Reset()
	{
		foreach (var entry in Originals)
		{
			var item = entry.Key;
			if (always && item.m_upgradeChance == 1f) item.m_upgradeChance = entry.Value.UpgradeChance;
			if (noBreak && item.m_breakChance == 0f) item.m_breakChance = entry.Value.BreakChance;
		}
		Originals.Clear();
		database = null;
		noBreak = always = false;
	}

	internal static void Enforce()
	{
		if (!Settings.Ready || AllInOnePlugin.UpgradeNeverBreak == null) return;
		var db = ObjectDB.instance;
		bool protect = AllInOnePlugin.UpgradeNeverBreak.Value;
		bool guarantee = AllInOnePlugin.UpgradeAlwaysSucceed.Value;
		if (ReferenceEquals(database, db) && noBreak == protect && always == guarantee) return;
		Reset();
		if (db == null || db.m_items == null || db.m_items.Count == 0) return;
		database = db;
		noBreak = protect;
		always = guarantee;
		if (!noBreak && !always) return;
		foreach (var prefab in db.m_items)
		{
			if (prefab == null) continue;
			var item = prefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
			if (item == null || (item.m_upgradeChance <= 0f && item.m_breakChance <= 0f) ||
				Originals.ContainsKey(item)) continue;
			Originals.Add(item, new Original { UpgradeChance = item.m_upgradeChance, BreakChance = item.m_breakChance });
			if (always) item.m_upgradeChance = 1f;
			if (noBreak) item.m_breakChance = 0f;
		}
	}
}
