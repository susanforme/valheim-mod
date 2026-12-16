using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using HarmonyLib;

namespace ImmersiveTrader;

internal static class ReportWorld
{
	private const string OurPrefix = "ImmersiveTrader";

	internal static void Report(StringBuilder sb)
	{
		sb.AppendLine("--- World (Immersive Trader) ---");
		ZoneSystem instance = ZoneSystem.instance;
		if (ZNet.instance == null || instance == null)
		{
			sb.AppendLine("No world is loaded.");
		}
		else
		{
			sb.AppendLine("World id: " + ZNet.instance.GetWorldUID());
			if (!ZNet.instance.IsServer())
			{
				sb.AppendLine("Locations and explored zones: held by the server (this is a client).");
			}
			else
			{
				sb.AppendLine("Locations still being generated: " + (instance.LocationsGenerated ? "no" : "yes"));
				IEnumerable enumerable = AccessTools.Field(typeof(ZoneSystem), "m_generatedZones")?.GetValue(instance) as IEnumerable;
				sb.AppendLine("Explored zones: " + ((enumerable == null) ? "?" : enumerable.Cast<object>().Count().ToString()));
				List<string> list = instance.m_locationInstances.Values.Select((ZoneSystem.LocationInstance i) => i.m_location?.m_prefabName ?? "").ToList();
				int num = Enumerable.Count(list, (string n) => n.StartsWith("ImmersiveTrader", StringComparison.Ordinal));
				int num2 = Enumerable.Count(list, (string n) => n.Length == 0);
				sb.AppendLine($"Locations in the world's list: {list.Count} (ours {num}, the game's and other mods' {list.Count - num - num2}, without a name {num2})");
			}
		}
		sb.AppendLine("Search for missing camps:" + ExistingWorldCampGeneration.SearchNote());
		List<string> list2 = ExistingWorldCampGeneration.SearchLog();
		if (list2.Count == 0)
		{
			sb.AppendLine("  (nothing was searched for or surveyed in this session)");
		}
		foreach (string item in list2)
		{
			sb.AppendLine("  " + item);
		}
		sb.AppendLine();
	}
}
