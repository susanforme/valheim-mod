using System.Collections.Generic;
using HarmonyLib;

// Local writes and remote replication take different paths in Valheim.
// Capture identifiers only. Never serialize, send RPCs or invoke UI from a
// ZDO mutation, including one in the middle of a multi-container commit.
namespace AllInOne.Logistics;

[HarmonyPatch]
internal static class StockEvents
{
	private enum Kind : byte { Other, Storage, Coverage }
	private static readonly Dictionary<int, Kind> Types = new();
	[System.ThreadStatic] private static bool listening;
	private static ZNetScene catalog;
	private static int prefabCount, namedCount;
	private static string benchName;
	private static volatile bool rulesChanged;

	internal static void RulesChanged(object sender, BepInEx.Configuration.SettingChangedEventArgs args) =>
		rulesChanged = true;

	internal static void Tick()
	{
		var scene = ZNetScene.instance;
		var net = ZNet.instance;
		listening = BaseStock.HasViewers && net && net.IsServer() && !net.HaveStopped && scene && ZDOMan.instance != null &&
			(LogisticsModule.Enabled || CraftFromContainers.Enabled);
		if (!listening) return;
		if (scene != catalog || prefabCount != scene.m_prefabs.Count || namedCount != scene.m_namedPrefabs.Count)
		{
			Types.Clear();
			catalog = scene;
			prefabCount = scene.m_prefabs.Count;
			namedCount = scene.m_namedPrefabs.Count;
			var bench = scene.GetPrefab("piece_workbench".GetStableHashCode());
			benchName = bench ? bench.GetComponent<CraftingStation>()?.m_name : null;
			rulesChanged = true;
		}
		if (!rulesChanged) return;
		rulesChanged = false;
		BaseStock.Invalidate();
	}

	internal static void Reset()
	{
		listening = false;
		Types.Clear();
		catalog = null;
	}

	private static Kind Classify(int hash)
	{
		if (Types.TryGetValue(hash, out var kind)) return kind;
		if (hash == 0 || !catalog) return Kind.Other;
		var prefab = catalog.GetPrefab(hash);
		if (!prefab) return Kind.Other;
		if (prefab.GetComponentInChildren<Container>(true)) kind = Kind.Storage;
		else if (prefab.GetComponent<PrivateArea>() || benchName != null &&
			(prefab.GetComponent<CraftingStation>()?.m_name == benchName ||
			 prefab.GetComponent<StationExtension>()?.m_craftingStation?.m_name == benchName)) kind = Kind.Coverage;
		return Types[hash] = kind;
	}

	private static void Record(ZDO record)
	{
		if (record == null || !record.Persistent) return;
		switch (Classify(record.GetPrefab()))
		{
			case Kind.Storage: BaseStock.Mark(record.m_uid); break;
			case Kind.Coverage:
				var prefab = catalog.GetPrefab(record.GetPrefab());
				if (!prefab) { BaseStock.Invalidate(); break; }
				var extension = prefab.GetComponent<StationExtension>();
				var station = extension ? extension.m_craftingStation : prefab.GetComponent<CraftingStation>();
				var ward = prefab.GetComponent<PrivateArea>();
				float radius = ward ? ward.m_radius : 0f;
				if (station)
				{
					float reach = StationCoverage.SearchRadius(station, StationCoverage.CustomRange ?? station.m_rangeBuild);
					if (extension) reach += extension.m_maxStationDistance;
					radius = System.Math.Max(radius, reach);
				}
				BaseStock.Invalidate(record.GetPosition(), radius + 8f);
				break;
		}
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZDOMan), nameof(ZDOMan.SetDirtySector))]
	private static void AllInOne_LocalWrite(ZDO zdo)
	{
		if (listening) Record(zdo);
	}

	// RPC_ZDOData does not call SetDirtySector for all incoming changes.
	[HarmonyPostfix, HarmonyPatch(typeof(ZDO), nameof(ZDO.Deserialize))]
	private static void AllInOne_Replicated(ZDO __instance)
	{
		if (listening) Record(__instance);
	}

	// An ownership-only packet bypasses Deserialize. The revision is
	// assigned by the caller after this hook, so read it only at flush time.
	[HarmonyPostfix, HarmonyPatch(typeof(ZDO), nameof(ZDO.SetOwnerInternal))]
	private static void AllInOne_Owner(ZDO __instance)
	{
		if (listening && __instance.Persistent && Classify(__instance.GetPrefab()) == Kind.Storage)
			BaseStock.Mark(__instance.m_uid);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZDOMan), "HandleDestroyedZDO")]
	private static void AllInOne_Removing(ZDOMan __instance, ZDOID uid)
	{
		if (listening) Record(__instance.GetZDO(uid));
	}
}
