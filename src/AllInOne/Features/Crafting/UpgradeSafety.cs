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

	private static bool _appliedNoBreak;

	private static bool _appliedAlways;

	private static bool _hasApplied;

	internal static void Enforce()
	{
		if (ObjectDB.instance == null || AllInOnePlugin.UpgradeNeverBreak == null)
		{
			return;
		}
		bool value = AllInOnePlugin.UpgradeNeverBreak.Value;
		bool value2 = AllInOnePlugin.UpgradeAlwaysSucceed.Value;
		if (_hasApplied && _appliedNoBreak == value && _appliedAlways == value2)
		{
			return;
		}
		List<GameObject> items = ObjectDB.instance.m_items;
		if (items == null || items.Count == 0)
		{
			return;
		}
		int num = 0;
		for (int i = 0; i < items.Count; i++)
		{
			GameObject gameObject = items[i];
			if (gameObject == null)
			{
				continue;
			}
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			if (component == null || component.m_itemData == null || component.m_itemData.m_shared == null)
			{
				continue;
			}
			ItemDrop.ItemData.SharedData shared = component.m_itemData.m_shared;
			if (!Originals.TryGetValue(shared, out var value3))
			{
				value3.UpgradeChance = shared.m_upgradeChance;
				value3.BreakChance = shared.m_breakChance;
				Originals[shared] = value3;
			}
			if (!(value3.UpgradeChance <= 0f) || !(value3.BreakChance <= 0f))
			{
				float num2 = (value2 ? 1f : value3.UpgradeChance);
				float num3 = (value ? 0f : value3.BreakChance);
				if (shared.m_upgradeChance != num2 || shared.m_breakChance != num3)
				{
					shared.m_upgradeChance = num2;
					shared.m_breakChance = num3;
					num++;
				}
			}
		}
		if (num > 0 || Originals.Count > 0)
		{
			_hasApplied = true;
			_appliedNoBreak = value;
			_appliedAlways = value2;
		}
		if (num > 0)
		{
			AllInOnePlugin.Log.LogInfo("Reforge safety: items " + num + (value ? " / never destroys" : "") + (value2 ? " / always succeeds" : ""));
		}
	}
}
