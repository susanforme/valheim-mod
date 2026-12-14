using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using BepInEx.Bootstrap;

namespace Vapok.Common.Managers;

internal static class ItemExtensions
{
	internal static readonly ConditionalWeakTable<ItemDrop.ItemData, ItemInfo> itemInfo = new ConditionalWeakTable<ItemDrop.ItemData, ItemInfo>();

	private static readonly ConditionalWeakTable<ItemDrop.ItemData, Dictionary<string, ForeignItemInfo?>> foreignItemInfo = new ConditionalWeakTable<ItemDrop.ItemData, Dictionary<string, ForeignItemInfo>>();

	public static ItemInfo Data(this ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return new ItemInfo(new ItemDrop.ItemData());
		}
		if (itemInfo.TryGetValue(item, out ItemInfo value))
		{
			return value;
		}
		itemInfo.Add(item, value = new ItemInfo(item));
		return value;
	}

	public static ForeignItemInfo? Data(this ItemDrop.ItemData item, string mod)
	{
		if (item == null)
		{
			return null;
		}
		Dictionary<string, ForeignItemInfo> orCreateValue = ItemExtensions.foreignItemInfo.GetOrCreateValue(item);
		if (orCreateValue.TryGetValue(mod, out var value))
		{
			return value;
		}
		if (!Chainloader.PluginInfos.TryGetValue(mod, out var value2))
		{
			return null;
		}
		object obj = value2.Instance.GetType().Assembly.GetType(typeof(ItemExtensions).FullName)?.GetMethod("Data", BindingFlags.Static | BindingFlags.Public, null, new Type[1] { typeof(ItemDrop.ItemData) }, Array.Empty<ParameterModifier>())?.Invoke(null, new object[1] { item });
		if (obj != null)
		{
			return orCreateValue[mod] = new ForeignItemInfo(item, obj);
		}
		LogManager.Log.Warning("Mod " + mod + " has an " + typeof(ItemExtensions).FullName + " class, but no Data(ItemDrop.ItemData) method could be called on it.");
		return orCreateValue[mod] = null;
	}
}
