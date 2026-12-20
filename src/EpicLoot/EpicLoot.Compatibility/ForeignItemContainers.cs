using System;
using System.Collections.Generic;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace EpicLoot.Compatibility;

public static class ForeignItemContainers
{
	private const string BackpacksGuid = "org.bepinex.plugins.backpacks";

	private const string KeyPrefix = "org.bepinex.plugins.backpacks#";

	private const char CustomDataSeparator = '#';

	private const string ContainerTypeName = "Backpacks.ItemContainer";

	private static readonly Dictionary<string, bool> ContainerKeys = new Dictionary<string, bool>();

	private static bool _resolvedBackpacks;

	private static bool _backpacksPresent;

	private static bool BackpacksPresent
	{
		get
		{
			if (!_resolvedBackpacks)
			{
				_resolvedBackpacks = true;
				_backpacksPresent = Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.backpacks");
			}
			return _backpacksPresent;
		}
	}

	public static bool HasContainer(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return false;
		}
		if (API.IsRegisteredItemContainer(item) || BowsBeforeHoesCompat.IsQuiver(item))
		{
			return true;
		}
		if (!BackpacksPresent || item.m_customData == null || item.m_customData.Count == 0)
		{
			return false;
		}
		try
		{
			foreach (KeyValuePair<string, string> customDatum in item.m_customData)
			{
				if (customDatum.Key != null && customDatum.Key.StartsWith("org.bepinex.plugins.backpacks#", StringComparison.Ordinal) && IsContainerKey(customDatum.Key))
				{
					return true;
				}
			}
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not inspect foreign container data (" + ex.Message + "); treating the item as having no container.");
			return false;
		}
		return false;
	}

	private static bool IsContainerKey(string customDataKey)
	{
		if (ContainerKeys.TryGetValue(customDataKey, out var value))
		{
			return value;
		}
		bool flag = false;
		string text = customDataKey.Substring("org.bepinex.plugins.backpacks#".Length);
		int num = text.IndexOf('#');
		if (num >= 0)
		{
			text = text.Substring(0, num);
		}
		Type type = ((text.Length == 0) ? null : AccessTools.TypeByName(text));
		while (type != null)
		{
			if (type.FullName == "Backpacks.ItemContainer")
			{
				flag = true;
				break;
			}
			type = type.BaseType;
		}
		ContainerKeys[customDataKey] = flag;
		return flag;
	}
}
