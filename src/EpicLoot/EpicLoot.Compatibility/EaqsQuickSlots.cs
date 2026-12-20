using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Bootstrap;

namespace EpicLoot.Compatibility;

internal static class EaqsQuickSlots
{
	private const string PluginGuid = "randyknapp.mods.equipmentandquickslots";

	private const string ApiType = "EquipmentAndQuickSlots.API";

	private const string GetItemsMethod = "GetQuickSlotItems";

	private static bool _bound;

	private static Func<List<ItemDrop.ItemData>> _getItems;

	public static void AppendItems(List<ItemDrop.ItemData> items)
	{
		if (!_bound)
		{
			_bound = true;
			_getItems = Bind();
		}
		if (_getItems == null)
		{
			return;
		}
		try
		{
			items.AddRange(_getItems());
		}
		catch (Exception ex)
		{
			_getItems = null;
			EpicLoot.LogWarningForce("Equipment and Quick Slots' quick slot query threw and is no longer used: " + ex.Message);
		}
	}

	private static Func<List<ItemDrop.ItemData>> Bind()
	{
		if (!Chainloader.PluginInfos.TryGetValue("randyknapp.mods.equipmentandquickslots", out var value) || value.Instance == null)
		{
			return null;
		}
		MethodInfo methodInfo = value.Instance.GetType().Assembly.GetType("EquipmentAndQuickSlots.API", throwOnError: false)?.GetMethod("GetQuickSlotItems", BindingFlags.Static | BindingFlags.Public, null, Type.EmptyTypes, null);
		Func<List<ItemDrop.ItemData>> obj = ((methodInfo == null) ? null : (Delegate.CreateDelegate(typeof(Func<List<ItemDrop.ItemData>>), methodInfo, throwOnBindFailure: false) as Func<List<ItemDrop.ItemData>>));
		if (obj == null)
		{
			EpicLoot.LogWarningForce(string.Format("Equipment and Quick Slots {0} has no {1}; ", value.Metadata.Version, "GetQuickSlotItems") + "its quick slots are not treated as hotbar items.");
		}
		return obj;
	}
}
