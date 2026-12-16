using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaHost
{
	internal static Func<ItemDrop.ItemData, bool> IsCargo = DefaultIsCargo;

	internal static Func<Vector3, Quaternion, string> PlaceKeeper;

	internal static Func<bool, string> ContractCargo;

	internal static Action<ZDO, long> StampCargo;

	internal static Action<ItemDrop> CargoItem;

	internal static Action<string> ContractCleared;

	internal static bool PretendCargo;

	private static string[] prefixes;

	private static string prefixesFor;

	private static HashSet<string> tradeCargo;

	private static HashSet<string> TradeCargo()
	{
		if (tradeCargo != null)
		{
			return tradeCargo;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		try
		{
			Type type = AccessTools.TypeByName("ImmersiveTrader.TreasureRegistry");
			FieldInfo fieldInfo = ((type != null) ? AccessTools.Field(type, "Treasures") : null);
			IEnumerable enumerable = ((fieldInfo != null) ? (fieldInfo.GetValue(null) as IEnumerable) : null);
			if (enumerable != null)
			{
				foreach (object item in enumerable)
				{
					PropertyInfo property = item.GetType().GetProperty("Id");
					string text = ((property != null) ? (property.GetValue(item, null) as string) : null);
					if (!string.IsNullOrEmpty(text))
					{
						hashSet.Add("ImmersiveTrader_" + text);
					}
				}
			}
			SeaLog.Info("cargo: " + hashSet.Count + " trade cargo item(s) of Immersive Trader known" + ((type == null) ? " (the mod is not installed)." : "."));
		}
		catch (Exception ex)
		{
			SeaLog.Warn("cargo: the trade cargo of Immersive Trader could not be read: " + ex.Message);
		}
		tradeCargo = hashSet;
		return hashSet;
	}

	private static bool DefaultIsCargo(ItemDrop.ItemData item)
	{
		if (item == null || item.m_dropPrefab == null)
		{
			return false;
		}
		string name = item.m_dropPrefab.name;
		if (TradeCargo().Contains(name))
		{
			return true;
		}
		if (prefixesFor != SeaSettings.CargoPrefixes)
		{
			prefixesFor = SeaSettings.CargoPrefixes;
			prefixes = (prefixesFor ?? "").Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries);
			for (int i = 0; i < prefixes.Length; i++)
			{
				prefixes[i] = prefixes[i].Trim();
			}
		}
		string[] array = prefixes;
		foreach (string text in array)
		{
			if (text.Length > 0 && name.StartsWith(text, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}
}
