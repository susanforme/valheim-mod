using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CampWatchdog
{
	private sealed class Record
	{
		public int Repairs;

		public float Last = -9999f;
	}

	private const string CampPrefix = "ImmersiveTrader_Location_";

	private const int MaxRepairsPerCamp = 4;

	private const int MaxRepairsOnReport = 2;

	private const float MinSecondsBetweenRepairs = 90f;

	private static readonly FieldInfo? ZonesField = typeof(ZoneSystem).GetField("m_zones", BindingFlags.Instance | BindingFlags.NonPublic);

	private static FieldInfo? _rootField;

	private static readonly Dictionary<string, Record> Records = new Dictionary<string, Record>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<Vector2s> Suspects = new HashSet<Vector2s>();

	private static readonly List<ZDO> Scratch = new List<ZDO>();

	private static string _lastSummary = string.Empty;

	private static List<string> _problems = new List<string>();

	internal static bool FirstPassDone;

	private static readonly Dictionary<string, float> MissingFor = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, float> Asked = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

	private static readonly MethodInfo? PokeZoneMethod = typeof(ZoneSystem).GetMethod("PokeLocalZone", BindingFlags.Instance | BindingFlags.NonPublic);

	private static readonly Dictionary<string, int> RemoteTries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private const int MaxRemoteTries = 240;

	private static bool? _detectionWorks;

	private static ZoneSystem? _detectionFor;

	internal static List<string> Problems()
	{
		return new List<string>(_problems);
	}

	private static string CampName(ZoneSystem.LocationInstance instance)
	{
		string id = instance.m_location?.m_prefabName ?? "?";
		if (id.StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal))
		{
			id = id.Substring("ImmersiveTrader_Location_".Length);
		}
		return TraderRegistry.Traders.FirstOrDefault((TraderDefinition t) => t.Id == id)?.Name ?? id;
	}

	internal static IEnumerator Run(ZoneSystem zones)
	{
		FirstPassDone = false;
		yield return new WaitForSeconds(45f);
		while (zones != null && ZoneSystem.instance == zones)
		{
			try
			{
				if (ServerReady(zones))
				{
					ServerPass(zones, immediate: false);
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Camp watchdog (server) skipped a pass: " + ex.Message);
			}
			try
			{
				if (ServerReady(zones) && FirstPassDone)
				{
					ExistingWorldCampGeneration.AutoForce(zones);
				}
			}
			catch (Exception ex2)
			{
				Plugin.Log.LogWarning("Camp watchdog: the automatic placement of missing camps failed: " + ex2.Message);
			}
			try
			{
				ClientPass(5f);
			}
			catch (Exception ex3)
			{
				Plugin.Log.LogWarning("Camp watchdog (client) skipped a pass: " + ex3.Message);
			}
			yield return new WaitForSeconds(5f);
		}
	}

	private static bool ServerReady(ZoneSystem zones)
	{
		if (MultiplayerNetwork.IsServerAuthority && zones.LocationsGenerated && ZDOMan.instance != null)
		{
			return ZNetScene.instance != null;
		}
		return false;
	}

	internal static string RunNow()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || !ServerReady(instance))
		{
			return string.Empty;
		}
		try
		{
			return ServerPass(instance, immediate: true);
		}
		catch (Exception ex)
		{
			return "Camp watchdog could not run: " + ex.Message;
		}
	}

	private static string ServerPass(ZoneSystem zones, bool immediate)
	{
		List<(Vector2s, ZoneSystem.LocationInstance)> list = (from pair in zones.m_locationInstances
			where IsCamp(pair.Value)
			select (Zone: pair.Key, Instance: pair.Value)).ToList();
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		List<string> list2 = new List<string>();
		HashSet<Vector2s> hashSet = new HashSet<Vector2s>();
		bool flag = false;
		bool flag2 = DetectionWorks(zones);
		foreach (var (vector2s, instance) in list)
		{
			if (!instance.m_placed)
			{
				num2++;
				bool flag3 = IsGenerated(zones, vector2s);
				if (flag3)
				{
					list2.Add(CampName(instance) + ": registered, its zone was generated without the camp (the watchdog places it)");
				}
				if (TryGetRoot(zones, vector2s, out GameObject root))
				{
					if (flag3 && hashSet.Add(vector2s) && (immediate || Suspects.Contains(vector2s)))
					{
						Reseat(zones, vector2s, instance, root, destroyProxies: false, "registered, its zone is loaded, but the camp was never placed");
					}
				}
				else if (flag3 && !flag)
				{
					flag = true;
					if (PlaceFarCamp(zones, vector2s, instance, flag3))
					{
						num4++;
					}
				}
			}
			else
			{
				if (!flag2)
				{
					continue;
				}
				if (ProxyCount(vector2s, instance) > 0)
				{
					num++;
					continue;
				}
				num3++;
				list2.Add(CampName(instance) + ": marked placed, but its location object is gone (the watchdog places it again)");
				hashSet.Add(vector2s);
				if (immediate || Suspects.Contains(vector2s))
				{
					TryGetRoot(zones, vector2s, out GameObject root2);
					Reseat(zones, vector2s, instance, root2, destroyProxies: false, "marked as placed, but its location object is gone from the world");
				}
			}
		}
		Suspects.Clear();
		foreach (Vector2s item in hashSet)
		{
			Suspects.Add(item);
		}
		_problems = list2;
		FirstPassDone = true;
		string text = $"{list.Count} camps: {num} standing, {num2} not placed yet, {num3} without a location object";
		if (text != _lastSummary)
		{
			_lastSummary = text;
			Plugin.Log.LogDebug("Camp watchdog: " + text + ".");
		}
		return "Camp watchdog: " + text + ((num4 > 0) ? $"; {num4} placed from the server just now" : "") + ".";
	}

	private static bool PlaceFarCamp(ZoneSystem zones, Vector2s zone, ZoneSystem.LocationInstance instance, bool generated)
	{
		string text = instance.m_location?.m_prefabName ?? "?";
		RemoteTries.TryGetValue(text, out var value);
		if (value >= 240)
		{
			return false;
		}
		RemoteTries[text] = value + 1;
		if (value == 0)
		{
			Plugin.Log.LogWarning($"Camp watchdog: {text} is registered in zone {zone}, which was generated without the camp, and nobody is near it. The server loads that zone itself to place the camp.");
		}
		try
		{
			if (PokeZoneMethod == null)
			{
				return false;
			}
			PokeZoneMethod.Invoke(zones, new object[1] { zone });
			if (zones.m_locationInstances.TryGetValue(zone, out var value2) && !value2.m_placed && TryGetRoot(zones, zone, out GameObject root))
			{
				ExistingWorldCampGeneration.Materialize(zones, zone, root);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Camp watchdog: placing " + text + " from the server failed (" + ex.GetBaseException().Message + "); it is tried again.");
			return false;
		}
		if (!zones.m_locationInstances.TryGetValue(zone, out var value3) || !value3.m_placed)
		{
			return false;
		}
		Plugin.Log.LogWarning($"Camp watchdog: {text} placed in zone {zone} from the server (try {value + 1}); nobody had to go there.");
		try
		{
			MultiplayerNetwork.BroadcastTraderLocations();
		}
		catch (Exception)
		{
		}
		return true;
	}

	internal static void ServerRequest(long sender, string traderId)
	{
		if (MultiplayerNetwork.IsServerAuthority && !(ZoneSystem.instance == null) && !(ZNet.instance == null))
		{
			ZNetPeer peer = ZNet.instance.GetPeer(sender);
			if (peer != null)
			{
				RequestAt(peer.m_refPos, traderId);
			}
		}
	}

	private static void RequestAt(Vector3 whereThePlayerIs, string traderId)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || string.IsNullOrEmpty(traderId))
		{
			return;
		}
		string b = "ImmersiveTrader_Location_" + traderId;
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> item in instance.m_locationInstances.ToList())
		{
			ZoneSystem.LocationInstance value = item.Value;
			if (string.Equals(value.m_location?.m_prefabName, b, StringComparison.OrdinalIgnoreCase))
			{
				if (!(Utils.DistanceXZ(whereThePlayerIs, value.m_position) > 250f))
				{
					TryGetRoot(instance, item.Key, out GameObject root);
					Reseat(instance, item.Key, value, root, destroyProxies: true, "a player stands at the camp and nothing of it is built on their side");
				}
				break;
			}
		}
	}

	private static bool Reseat(ZoneSystem zones, Vector2s zone, ZoneSystem.LocationInstance instance, GameObject? root, bool destroyProxies, string why)
	{
		string text = instance.m_location?.m_prefabName ?? "?";
		if (!Records.TryGetValue(text, out Record value))
		{
			value = (Records[text] = new Record());
		}
		int num = (destroyProxies ? 2 : 4);
		if (value.Repairs >= num || Time.time - value.Last < 90f)
		{
			return false;
		}
		value.Repairs++;
		value.Last = Time.time;
		int num2 = (destroyProxies ? DestroyProxies(zone, instance) : 0);
		instance.m_placed = false;
		zones.m_locationInstances[zone] = instance;
		Plugin.Log.LogWarning(string.Format("Camp watchdog: {0} in zone {1} - {2}. Placing it again ({3} old location object(s) removed, repair {4}/{5}){6}.", text, zone, why, num2, value.Repairs, 4, (root == null) ? "; its zone is not loaded, the server loads it" : ""));
		if (root != null)
		{
			ExistingWorldCampGeneration.Materialize(zones, zone, root);
		}
		return true;
	}

	private static bool IsCamp(ZoneSystem.LocationInstance instance)
	{
		return (instance.m_location?.m_prefabName ?? string.Empty).StartsWith("ImmersiveTrader_Location_", StringComparison.Ordinal);
	}

	private static bool IsGenerated(ZoneSystem zones, Vector2s zone)
	{
		if (typeof(ZoneSystem).GetField("m_generatedZones", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(zones) is HashSet<Vector2s> hashSet)
		{
			return hashSet.Contains(zone);
		}
		return false;
	}

	private static bool TryGetRoot(ZoneSystem zones, Vector2s zone, out GameObject root)
	{
		root = null;
		if (!(ZonesField?.GetValue(zones) is IDictionary dictionary) || !dictionary.Contains(zone))
		{
			return false;
		}
		object obj = dictionary[zone];
		if (obj == null)
		{
			return false;
		}
		if ((object)_rootField == null)
		{
			_rootField = obj.GetType().GetField("m_root", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		}
		GameObject gameObject = _rootField?.GetValue(obj) as GameObject;
		if (gameObject == null)
		{
			return false;
		}
		root = gameObject;
		return true;
	}

	private static int ProxyCount(Vector2s zone, ZoneSystem.LocationInstance instance)
	{
		return Proxies(zone, instance).Count;
	}

	private static List<ZDO> Proxies(Vector2s zone, ZoneSystem.LocationInstance instance)
	{
		List<ZDO> list = new List<ZDO>();
		ZDOMan instance2 = ZDOMan.instance;
		if (instance2 == null || instance.m_location == null)
		{
			return list;
		}
		HashSet<int> hashSet = new HashSet<int>();
		try
		{
			string name = LocationPrefab.Name(instance.m_location);
			if (!string.IsNullOrEmpty(name))
			{
				hashSet.Add(name.GetStableHashCode());
			}
		}
		catch (Exception)
		{
		}
		string prefabName = instance.m_location.m_prefabName;
		if (!string.IsNullOrEmpty(prefabName))
		{
			hashSet.Add(prefabName.GetStableHashCode());
		}
		if (hashSet.Count == 0)
		{
			return list;
		}
		Scratch.Clear();
		instance2.FindSectorObjects(zone, new SimulationDistance(0, 0), Scratch);
		foreach (ZDO item in Scratch)
		{
			if (item != null && hashSet.Contains(item.GetInt(ZDOVars.s_location)))
			{
				list.Add(item);
			}
		}
		Scratch.Clear();
		return list;
	}

	private static bool DetectionWorks(ZoneSystem zones)
	{
		if (_detectionFor == zones && _detectionWorks == true)
		{
			return true;
		}
		int num = 0;
		foreach (KeyValuePair<Vector2s, ZoneSystem.LocationInstance> locationInstance in zones.m_locationInstances)
		{
			if (locationInstance.Value.m_placed && locationInstance.Value.m_location != null && !IsCamp(locationInstance.Value))
			{
				if (Proxies(locationInstance.Key, locationInstance.Value).Count > 0)
				{
					_detectionFor = zones;
					_detectionWorks = true;
					return true;
				}
				if (++num >= 40)
				{
					break;
				}
			}
		}
		if ((_detectionFor != zones || _detectionWorks != false) && num > 0)
		{
			Plugin.Log.LogWarning($"Camp watchdog: could not find the location objects of the game's own locations ({num} tried); camps are not judged lost on this basis.");
		}
		_detectionFor = zones;
		_detectionWorks = false;
		return false;
	}

	private static int DestroyProxies(Vector2s zone, ZoneSystem.LocationInstance instance)
	{
		ZDOMan instance2 = ZDOMan.instance;
		if (instance2 == null)
		{
			return 0;
		}
		List<ZDO> list = Proxies(zone, instance);
		foreach (ZDO item in list)
		{
			item.SetOwner(ZDOMan.GetSessionID());
			instance2.DestroyZDO(item);
		}
		return list.Count;
	}

	internal static string Describe(bool places = true)
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || ZDOMan.instance == null)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		foreach (TraderDefinition trader in TraderRegistry.Traders.Where((TraderDefinition t) => !t.IsLegendary))
		{
			List<KeyValuePair<Vector2s, ZoneSystem.LocationInstance>> list2 = instance.m_locationInstances.Where((KeyValuePair<Vector2s, ZoneSystem.LocationInstance> p) => IsCamp(p.Value) && string.Equals(p.Value.m_location.m_prefabName, "ImmersiveTrader_Location_" + trader.Id, StringComparison.OrdinalIgnoreCase)).Take(1).ToList();
			if (list2.Count == 0)
			{
				list.Add((places ? "  " : "") + trader.Name + ": " + (ExistingWorldCampGeneration.StillSearching ? "searching for a place, check again later" : "not there, report at the discord"));
				continue;
			}
			Vector2s key = list2[0].Key;
			ZoneSystem.LocationInstance value = list2[0].Value;
			string text;
			if (value.m_placed)
			{
				text = ((ProxyCount(key, value) > 0) ? "standing" : "broken, rebuilt when you get there");
			}
			else
			{
				text = (IsGenerated(instance, key) ? "broken, rebuilt when you get there" : "ready, appears when you get there");
			}
			list.Add(places ? $"  {trader.Name}: x={value.m_position.x:0} z={value.m_position.z:0} - {text}" : (trader.Name + ": " + text));
		}
		return (places ? "Camps:\n" : "") + string.Join("\n", list);
	}

	private static void ClientPass(float seconds)
	{
		if (MultiplayerNetwork.IsDedicatedServer)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || ZNetScene.instance == null || ZoneSystem.instance == null)
		{
			return;
		}
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (trader.IsLegendary || !TraderLocationDirectory.TryGet(trader.Id, out var at))
			{
				continue;
			}
			if (Utils.DistanceXZ(localPlayer.transform.position, at) > 60f || !ZNetScene.instance.IsAreaReady(at))
			{
				MissingFor.Remove(trader.Id);
				continue;
			}
			if (TraderLocationAnchor.IsLoadedNear(trader.Id, at, 150f))
			{
				MissingFor.Remove(trader.Id);
				continue;
			}
			MissingFor.TryGetValue(trader.Id, out var value);
			value += seconds;
			MissingFor[trader.Id] = value;
			if (!(value < 25f) && (!Asked.TryGetValue(trader.Id, out var value2) || !(Time.time - value2 < 300f)))
			{
				Asked[trader.Id] = Time.time;
				int hash = ("ImmersiveTrader_Location_" + trader.Id).GetStableHashCode();
				bool flag = ZoneSystem.instance.m_locations.Any((ZoneSystem.ZoneLocation l) => l.m_prefabName != null && l.m_prefabName.GetStableHashCode() == hash);
				int num = UnityEngine.Object.FindObjectsByType<LocationProxy>(FindObjectsSortMode.None).Count((LocationProxy p) => p != null && Utils.DistanceXZ(p.transform.position, at) < 80f);
				Plugin.Log.LogWarning($"Camp watchdog: {trader.Id} - the player stands {Utils.DistanceXZ(localPlayer.transform.position, at):0} m from the camp's place ({at.x:0}, {at.z:0}) and nothing of it is loaded here; " + $"the location is known to this client: {flag}; location objects within 80 m: {num}. Asking the server to place it again.");
				if (MultiplayerNetwork.IsServerAuthority)
				{
					RequestAt(localPlayer.transform.position, trader.Id);
				}
				else
				{
					MultiplayerNetwork.RequestCampPlacement(trader.Id);
				}
			}
		}
	}
}
