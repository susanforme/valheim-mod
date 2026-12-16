using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class TraderPlacementCheck
{
	[HarmonyPatch(typeof(Player), "OnSpawned")]
	private static class ReportOnSpawn
	{
		private static void Postfix(Player __instance)
		{
			if (_reported || (object)__instance != Player.m_localPlayer)
			{
				return;
			}
			_reported = true;
			try
			{
				foreach (string item in Report())
				{
					Plugin.Log.LogDebug("Trader placement: " + item);
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Trader placement check failed: " + ex.Message);
			}
		}
	}

	internal const float StarterMaxFromSpawn = 1000f;

	internal const float StarterMinApart = 1000f;

	internal const float StarterLeastApart = 600f;

	internal const float StarterStep = 100f;

	internal const string StarterGroup = "ImmersiveTrader_MeadowsStarters";

	private const float StarterCheckMax = 1250f;

	private static bool _reported;

	internal static bool IsStarter(ZoneSystem.ZoneLocation? location)
	{
		if (location != null)
		{
			return location.m_group == "ImmersiveTrader_MeadowsStarters";
		}
		return false;
	}

	internal static List<string> Report()
	{
		List<string> list = new List<string>();
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null)
		{
			list.Add("World not loaded.");
			return list;
		}
		Vector3 b = Vector3.zero;
		Dictionary<string, Vector3> dictionary = new Dictionary<string, Vector3>(StringComparer.OrdinalIgnoreCase);
		foreach (ZoneSystem.LocationInstance value3 in instance.m_locationInstances.Values)
		{
			string text = value3.m_location?.m_prefabName ?? string.Empty;
			if (text == "StartTemple")
			{
				b = value3.m_position;
			}
			int num = text.IndexOf("ImmersiveTrader_Location_", StringComparison.OrdinalIgnoreCase);
			if (num >= 0)
			{
				dictionary[text.Substring(num + "ImmersiveTrader_Location_".Length)] = value3.m_position;
			}
		}
		if (dictionary.TryGetValue("midka", out var value) && dictionary.TryGetValue("troldad", out var value2))
		{
			float num2 = Flat(value, b);
			float num3 = Flat(value2, b);
			float num4 = Flat(value, value2);
			bool flag = num2 <= 1250f && num3 <= 1250f && num4 >= 600f;
			list.Add(string.Format("{0}: Midka {1:0} m from spawn, Troldad {2:0} m from spawn, {3:0} m apart ", flag ? "OK" : "VIOLATION", num2, num3, num4) + $"(rule: <= {1250f:0} m, {1000f:0} m apart, at least {600f:0} m when there was no place).");
		}
		else
		{
			list.Add("Midka/Troldad camps not generated (existing world or placement failed).");
		}
		float waterLevel = instance.m_waterLevel;
		foreach (TraderDefinition item in TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary))
		{
			if (!dictionary.ContainsKey(item.Id))
			{
				list.Add("MISSING CAMP: " + item.Id + " - no generated location.");
			}
		}
		foreach (KeyValuePair<string, Vector3> item2 in dictionary.OrderBy((KeyValuePair<string, Vector3> p) => p.Key))
		{
			string key = item2.Key;
			if ((key == "spalony_zenek" || key == "skjold_cinderborn") ? true : false)
			{
				bool flag2 = AshlandsCampPlacement.Accept("ImmersiveTrader_" + item2.Key, item2.Value);
				list.Add((flag2 ? "OK" : "LAVA CAMP") + ": " + item2.Key + " full camp footprint " + (flag2 ? "is clear of procedural lava." : "overlaps lava; this previously generated site needs a new world/location."));
			}
			if (item2.Key == "grimvald" || CoastalCampPlacement.IsWaterCamp(item2.Key))
			{
				bool flag3 = CoastalCampPlacement.Accept("ImmersiveTrader_" + item2.Key, item2.Value, waterLevel);
				list.Add((flag3 ? "OK" : "VIOLATION") + ": " + item2.Key + " coastal/water placement (procedural terrain).");
				if (CoastalCampPlacement.IsWaterCamp(item2.Key))
				{
					continue;
				}
			}
			float num5 = CoastalCampPlacement.Height(item2.Value);
			if (num5 < waterLevel + 0.5f)
			{
				list.Add($"WET CAMP: {item2.Key} ground {num5 - waterLevel:0.0} m vs sea level (NPC guard moves it to dry land).");
			}
		}
		return list;
		static float Flat(Vector3 a, Vector3 vector)
		{
			return Vector2.Distance(new Vector2(a.x, a.z), new Vector2(vector.x, vector.z));
		}
	}
}
