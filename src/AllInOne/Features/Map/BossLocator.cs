// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class BossLocator
{
	private static AccessTools.FieldRef<ZoneSystem, List<ZoneSystem.ZoneLocation>> _locationsRef;

	private static AccessTools.FieldRef<ZNetScene, List<GameObject>> _prefabsRef;

	internal static Vector3 FilterFrom;

	internal static float FilterRange;

	private static float _bulkUntil;

	private static readonly HashSet<string> BulkLabels = new HashSet<string>();

	private static readonly Dictionary<string, string> KnownLabels = new Dictionary<string, string>
	{
		{ "Crypt2", "$location_forestcrypt" },
		{ "Crypt3", "$location_forestcrypt" },
		{ "Crypt4", "$location_forestcrypt" },
		{ "SunkenCrypt4", "$location_sunkencrypt" },
		{ "TrollCave02", "$location_forestcave" },
		{ "MountainCave02", "$location_mountaincave" },
		{ "BearCave", "$location_bearcave" },
		{ "TheDarkestHole", "$location_darkesthole" },
		{ "TheHole01", "$location_thehole" },
		{ "MorgenHole1", "$location_morgenhole" },
		{ "MorgenHole2", "$location_morgenhole" },
		{ "MorgenHole3", "$location_morgenhole" },
		{ "Mistlands_DvergrTownEntrance1", "$location_dvergrtown" },
		{ "Mistlands_DvergrTownEntrance2", "$location_dvergrtown" },
		{ "DN_Bossroom", "$location_dnbossroom" },
		{ "MorkBorg", "$location_morkhalla" },
		{ "Hildir_cave", "$location_mountaincave" },
		{ "Hildir_crypt", "$location_forestcrypt" }
	};

	private static readonly string[,] BossAltars = new string[10, 2]
	{
		{ "Eikthyrnir", "$enemy_eikthyr" },
		{ "GDKing", "$enemy_gdking" },
		{ "Bonemass", "$enemy_bonemass" },
		{ "Dragonqueen", "$enemy_dragon" },
		{ "GoblinKing", "$enemy_goblinking" },
		{ "Mistlands_DvergrBossEntrance1", "$enemy_seekerqueen" },
		{ "Mistlands_DvergrTownEntrance", "$enemy_seekerqueen" },
		{ "Ashlands_Boss", "$enemy_fader" },
		{ "FaderLocation", "$enemy_fader" },
		{ "DN_Bossroom", "$enemy_frozenking" }
	};

	internal static bool Bulking => Time.time < _bulkUntil;

	internal static int RevealAll()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return 0;
		}
		if (ZoneSystem.instance == null || Game.instance == null || Minimap.instance == null)
		{
			Message(localPlayer, Loc.T("map_ready_yet", "Map is not ready yet"));
			return 0;
		}
		if (_locationsRef == null)
		{
			_locationsRef = AccessTools.FieldRefAccess<ZoneSystem, List<ZoneSystem.ZoneLocation>>("m_locations");
		}
		if (_locationsRef == null)
		{
			Message(localPlayer, Loc.T("could_read_location_list", "Could not read the location list"));
			return 0;
		}
		List<ZoneSystem.ZoneLocation> list = _locationsRef(ZoneSystem.instance);
		if (list == null || list.Count == 0)
		{
			Message(localPlayer, Loc.T("location_list_empty", "Location list is empty"));
			return 0;
		}
		Vector3 position = localPlayer.transform.position;
		HashSet<string> hashSet = new HashSet<string>();
		int num = 0;
		foreach (KeyValuePair<string, Vegvisir.VegvisrLocation> item in CollectFromRunestones())
		{
			if (hashSet.Add(item.Key))
			{
				Vegvisir.VegvisrLocation value = item.Value;
				Game.instance.DiscoverClosestLocation(item.Key, position, value.m_pinName, (int)value.m_pinType, showMap: true, value.m_discoverAll);
				num++;
				AllInOnePlugin.Log.LogInfo("Runestone location: " + item.Key + " -> " + value.m_pinName);
			}
		}
		for (int i = 0; i < BossAltars.GetLength(0); i++)
		{
			string text = BossAltars[i, 0];
			string text2 = BossAltars[i, 1];
			if (!hashSet.Contains(text) && LocationExists(list, text))
			{
				hashSet.Add(text);
				string text3 = (Resolves(text2) ? text2 : text);
				Game.instance.DiscoverClosestLocation(text, position, text3, 9);
				num++;
				AllInOnePlugin.Log.LogInfo("Boss altar: " + text + " -> " + text3);
			}
		}
		Message(localPlayer, (num > 0) ? Loc.F("searching_locations", "Searching {0} locations...", num) : Loc.T("no_map_locations_found", "No map locations found"));
		return num;
	}

	internal static bool IsOurBulkAnswer(string pinName)
	{
		if (!Bulking)
		{
			return false;
		}
		if (string.IsNullOrEmpty(pinName))
		{
			return false;
		}
		return BulkLabels.Contains(pinName);
	}

	internal static int RevealPlaces()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return 0;
		}
		if (ZoneSystem.instance == null || Game.instance == null || Minimap.instance == null)
		{
			Message(localPlayer, Loc.T("map_ready_yet", "Map is not ready yet"));
			return 0;
		}
		List<ZoneSystem.ZoneLocation> locations = ZoneSystem.instance.m_locations;
		if (locations == null || locations.Count == 0)
		{
			Message(localPlayer, Loc.T("location_list_empty", "Location list is empty"));
			return 0;
		}
		Vector3 position = localPlayer.transform.position;
		float value = AllInOnePlugin.DungeonPinRange.Value;
		float rangeSq = ((value <= 0f) ? float.MaxValue : (value * value));
		List<ZoneSystem.ZoneLocation> list = new List<ZoneSystem.ZoneLocation>();
		for (int i = 0; i < locations.Count; i++)
		{
			ZoneSystem.ZoneLocation zoneLocation = locations[i];
			if (zoneLocation != null && IsSpecial(zoneLocation))
			{
				list.Add(zoneLocation);
			}
		}
		if (list.Count == 0)
		{
			Message(localPlayer, Loc.T("no_map_locations_found", "No map locations found"));
			return 0;
		}
		int num = ((ZoneSystem.instance.m_locationInstances.Count > 0) ? PinLocally(list, position, rangeSq) : AskServer(list, position, value));
		Message(localPlayer, (num > 0) ? Loc.F("places_pinned", "{0} places pinned", num) : Loc.T("no_map_locations_found", "No map locations found"));
		return num;
	}

	private static int PinLocally(List<ZoneSystem.ZoneLocation> wanted, Vector3 from, float rangeSq)
	{
		HashSet<string> hashSet = new HashSet<string>();
		for (int i = 0; i < wanted.Count; i++)
		{
			hashSet.Add(wanted[i].m_prefabName);
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		foreach (ZoneSystem.LocationInstance value4 in ZoneSystem.instance.m_locationInstances.Values)
		{
			if (value4.m_location != null)
			{
				string prefabName = value4.m_location.m_prefabName;
				if (hashSet.Contains(prefabName))
				{
					dictionary[prefabName] = ((!dictionary.TryGetValue(prefabName, out var value)) ? 1 : (value + 1));
				}
			}
		}
		int value2 = AllInOnePlugin.DungeonPinRarity.Value;
		if (value2 > 0)
		{
			List<string> list = new List<string>();
			foreach (KeyValuePair<string, int> item in dictionary)
			{
				if (item.Value > value2)
				{
					list.Add(item.Key);
				}
			}
			for (int j = 0; j < list.Count; j++)
			{
				hashSet.Remove(list[j]);
			}
			if (list.Count > 0)
			{
				AllInOnePlugin.Log.LogInfo("Common places skipped: " + string.Join(", ", list.ToArray()));
			}
		}
		List<KeyValuePair<float, ZoneSystem.LocationInstance>> list2 = new List<KeyValuePair<float, ZoneSystem.LocationInstance>>();
		foreach (ZoneSystem.LocationInstance value5 in ZoneSystem.instance.m_locationInstances.Values)
		{
			if (value5.m_location != null && hashSet.Contains(value5.m_location.m_prefabName))
			{
				float sqrMagnitude = (value5.m_position - from).sqrMagnitude;
				if (!(sqrMagnitude > rangeSq))
				{
					list2.Add(new KeyValuePair<float, ZoneSystem.LocationInstance>(sqrMagnitude, value5));
				}
			}
		}
		list2.Sort((KeyValuePair<float, ZoneSystem.LocationInstance> a, KeyValuePair<float, ZoneSystem.LocationInstance> b) => a.Key.CompareTo(b.Key));
		int num = Mathf.Max(1, AllInOnePlugin.DungeonPinMax.Value);
		int num2 = 0;
		for (int num3 = 0; num3 < list2.Count; num3++)
		{
			if (num2 >= num)
			{
				break;
			}
			ZoneSystem.LocationInstance value3 = list2[num3].Value;
			string name = LabelFor(value3.m_location);
			if (!MapPins.HasPin(name, value3.m_position))
			{
				Minimap.instance.AddPin(value3.m_position, PinKind(value3.m_location), name, save: true, isChecked: false, 0L);
				num2++;
			}
		}
		AllInOnePlugin.Log.LogInfo("Local places: " + list2.Count + " in range, " + num2 + " pinned");
		return num2;
	}

	private static int AskServer(List<ZoneSystem.ZoneLocation> wanted, Vector3 from, float range)
	{
		_bulkUntil = Time.time + 30f;
		FilterFrom = from;
		FilterRange = range;
		BulkLabels.Clear();
		int value = AllInOnePlugin.DungeonPinRarity.Value;
		int num = 0;
		for (int i = 0; i < wanted.Count; i++)
		{
			ZoneSystem.ZoneLocation zoneLocation = wanted[i];
			if (value <= 0 || zoneLocation.m_quantity <= value)
			{
				string text = LabelFor(zoneLocation);
				BulkLabels.Add(text);
				Game.instance.DiscoverClosestLocation(zoneLocation.m_prefabName, from, text, (int)PinKind(zoneLocation), showMap: false, discoverAll: true);
				num++;
			}
		}
		AllInOnePlugin.Log.LogInfo("Asked server for " + num + " place types");
		return num;
	}

	private static bool IsSpecial(ZoneSystem.ZoneLocation loc)
	{
		if (string.IsNullOrEmpty(loc.m_prefabName))
		{
			return false;
		}
		if (IsBossAltar(loc.m_prefabName))
		{
			return false;
		}
		if (loc.m_interiorRadius > 0f)
		{
			return true;
		}
		if (loc.m_iconAlways || loc.m_iconPlaced)
		{
			return true;
		}
		return KnownLabels.ContainsKey(loc.m_prefabName);
	}

	internal static bool IsBossAltar(string name)
	{
		for (int i = 0; i < BossAltars.GetLength(0); i++)
		{
			if (BossAltars[i, 0] == name)
			{
				return true;
			}
		}
		return false;
	}

	private static Minimap.PinType PinKind(ZoneSystem.ZoneLocation loc)
	{
		if (loc.m_iconAlways)
		{
			return Minimap.PinType.Icon1;
		}
		return Minimap.PinType.Icon2;
	}

	internal static string LabelFor(ZoneSystem.ZoneLocation loc)
	{
		if (KnownLabels.TryGetValue(loc.m_prefabName, out var value) && Resolves(value))
		{
			return value;
		}
		return loc.m_prefabName;
	}

	private static Dictionary<string, Vegvisir.VegvisrLocation> CollectFromRunestones()
	{
		Dictionary<string, Vegvisir.VegvisrLocation> dictionary = new Dictionary<string, Vegvisir.VegvisrLocation>();
		Vegvisir[] array = Resources.FindObjectsOfTypeAll<Vegvisir>();
		for (int i = 0; i < array.Length; i++)
		{
			Harvest(array[i], dictionary);
		}
		if (ZNetScene.instance != null)
		{
			if (_prefabsRef == null)
			{
				_prefabsRef = AccessTools.FieldRefAccess<ZNetScene, List<GameObject>>("m_prefabs");
			}
			if (_prefabsRef != null)
			{
				List<GameObject> list = _prefabsRef(ZNetScene.instance);
				if (list != null)
				{
					for (int j = 0; j < list.Count; j++)
					{
						if (!(list[j] == null))
						{
							Harvest(list[j].GetComponentInChildren<Vegvisir>(includeInactive: true), dictionary);
						}
					}
				}
			}
		}
		AllInOnePlugin.Log.LogInfo("Runestone locations found: " + dictionary.Count);
		return dictionary;
	}

	private static bool LocationExists(List<ZoneSystem.ZoneLocation> locations, string name)
	{
		for (int i = 0; i < locations.Count; i++)
		{
			ZoneSystem.ZoneLocation zoneLocation = locations[i];
			if (zoneLocation != null && (zoneLocation.m_prefabName == name || zoneLocation.m_name == name))
			{
				return true;
			}
		}
		return false;
	}

	private static void Harvest(Vegvisir v, Dictionary<string, Vegvisir.VegvisrLocation> into)
	{
		if (v == null || v.m_locations == null)
		{
			return;
		}
		for (int i = 0; i < v.m_locations.Count; i++)
		{
			Vegvisir.VegvisrLocation vegvisrLocation = v.m_locations[i];
			if (vegvisrLocation != null && !string.IsNullOrEmpty(vegvisrLocation.m_locationName) && !into.ContainsKey(vegvisrLocation.m_locationName))
			{
				into[vegvisrLocation.m_locationName] = vegvisrLocation;
			}
		}
	}

	private static bool Resolves(string token)
	{
		string text = Localization.instance.Localize(token);
		if (!string.IsNullOrEmpty(text) && text[0] != '[')
		{
			return text[0] != '$';
		}
		return false;
	}

	private static void Message(Player player, string text)
	{
		player.Message(MessageHud.MessageType.Center, text);
	}
}

[HarmonyPatch(typeof(Game), "RPC_DiscoverLocationResponse")]
internal static class Patch_Game_DiscoverLocationResponse_Bulk
{
	private static bool Prefix(string pinName, int pinType, Vector3 pos)
	{
		if (!BossLocator.IsOurBulkAnswer(pinName))
		{
			return true;
		}
		if (BossLocator.FilterRange > 0f)
		{
			float num = pos.x - BossLocator.FilterFrom.x;
			float num2 = pos.z - BossLocator.FilterFrom.z;
			if (num * num + num2 * num2 > BossLocator.FilterRange * BossLocator.FilterRange)
			{
				return false;
			}
		}
		if (Minimap.instance != null)
		{
			Minimap.instance.DiscoverLocation(pos, (Minimap.PinType)pinType, pinName, showMap: false);
		}
		return false;
	}
}

[HarmonyPatch(typeof(Player), "Message")]
internal static class Patch_Player_Message_QuietPins
{
	private static bool Prefix(string msg)
	{
		if (!BossLocator.Bulking)
		{
			return true;
		}
		if (string.IsNullOrEmpty(msg))
		{
			return true;
		}
		if (msg.IndexOf("$msg_pin_exist") < 0)
		{
			return msg.IndexOf("$msg_pin_added") < 0;
		}
		return false;
	}
}
