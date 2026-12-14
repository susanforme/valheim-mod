// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class AutoRepair
{
	private static CraftingStation _last;

	private static MethodInfo _canRepair;

	private static readonly List<ItemDrop.ItemData> _worn = new List<ItemDrop.ItemData>();

	internal static void Poll()
	{
		Player localPlayer = Player.m_localPlayer;
		if (AllInOnePlugin.AutoRepair == null || !AllInOnePlugin.AutoRepair.Value || localPlayer == null || InventoryGui.instance == null)
		{
			_last = null;
			return;
		}
		CraftingStation craftingStation = (InventoryGui.IsVisible() ? localPlayer.GetCurrentCraftingStation() : null);
		if (craftingStation == _last)
		{
			return;
		}
		_last = craftingStation;
		if (craftingStation == null || !craftingStation.CheckUsable(localPlayer, showMessage: false))
		{
			return;
		}
		if (_canRepair == null)
		{
			_canRepair = AccessTools.Method(typeof(InventoryGui), "CanRepair");
		}
		if (_canRepair == null)
		{
			return;
		}
		_worn.Clear();
		localPlayer.GetInventory().GetWornItems(_worn);
		int num = 0;
		for (int i = 0; i < _worn.Count; i++)
		{
			ItemDrop.ItemData itemData = _worn[i];
			object obj = _canRepair.Invoke(InventoryGui.instance, new object[1] { itemData });
			if (obj is bool && (bool)obj)
			{
				float maxDurability = itemData.GetMaxDurability();
				if (!(maxDurability <= 0f))
				{
					localPlayer.RaiseSkill(Skills.SkillType.Crafting, 1f - itemData.m_durability / maxDurability);
					itemData.m_durability = maxDurability;
					num++;
				}
			}
		}
		if (num != 0)
		{
			craftingStation.m_repairItemDoneEffects.Create(craftingStation.transform.position, Quaternion.identity);
			localPlayer.Message(MessageHud.MessageType.Center, Loc.F("auto_repaired", "{0} items repaired", num));
		}
	}
}
