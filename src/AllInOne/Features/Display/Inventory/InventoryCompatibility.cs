using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;

namespace AllInOne.Display;

// Use the optional plugin's public API without bundling its placeholder API DLL.
internal static class AzuInventory
{
	private static readonly Type Api = FindApi();

	private static Type FindApi()
	{
		if (!Chainloader.PluginInfos.TryGetValue("Azumatt.AzuExtendedPlayerInventory", out var plugin) || !plugin.Instance) return null;
		var assembly = plugin.Instance.GetType().Assembly;
		return assembly.GetType("AzuEPI.API") ?? assembly.GetType("AzuExtendedPlayerInventory.API");
	}

	internal static bool IsLoaded() => Api?.GetMethod("GetAddedRows", new[] { typeof(int) }) != null;

	internal static int GetAddedRows(int width) =>
		(int)Api.GetMethod("GetAddedRows", new[] { typeof(int) }).Invoke(null, new object[] { width });

	private static T Slots<T>(string method, string property) where T : class
	{
		var info = Api?.GetMethod(method, Type.EmptyTypes)?.Invoke(null, null);
		return info?.GetType().GetProperty(property)?.GetValue(info) as T;
	}

	internal static Func<Player, ItemDrop.ItemData>[] Items =>
		Slots<Func<Player, ItemDrop.ItemData>[]>("GetSlots", "GetItemFuncs");

	internal static int QuickCount => Slots<string[]>("GetQuickSlots", "SlotNames")?.Length ?? 0;

	internal static int QuickUsed =>
		(Api?.GetMethod("GetQuickSlotsItems", Type.EmptyTypes)?.Invoke(null, null) as List<ItemDrop.ItemData>)?.Count ?? 0;
}
