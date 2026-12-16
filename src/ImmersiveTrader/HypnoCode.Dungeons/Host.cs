using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;
using ImmersiveTrader;
using ImmersiveTrader.Armor;
using ImmersiveTrader.Dungeons;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Host
{
	internal sealed class Fixed<T>
	{
		internal readonly T Value;

		internal Fixed(T value)
		{
			Value = value;
		}
	}

	internal sealed class DungLog
	{
		private static readonly Regex Setup = new Regex("^IT dung( creatures| rig| pieces| registered|:)", RegexOptions.Compiled);

		private static bool told;

		internal void LogInfo(object data)
		{
			string text = (data as string) ?? data?.ToString() ?? string.Empty;
			if (Setup.IsMatch(text) && !text.Contains("removed") && !text.Contains("stayed in the crypt"))
			{
				if (!told)
				{
					told = true;
					Plugin.Log.LogDebug("IT dung: the set-up messages (prefabs, trophies, creatures, rigs) are logged at the Debug level; the BepInEx.cfg log levels show them.");
				}
				Plugin.Log.LogDebug(text);
			}
			else
			{
				Plugin.Log.LogInfo(text);
			}
		}

		internal void LogWarning(object data)
		{
			Plugin.Log.LogWarning(data);
		}

		internal void LogError(object data)
		{
			Plugin.Log.LogError(data);
		}

		internal void LogDebug(object data)
		{
			Plugin.Log.LogDebug(data);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "UpdateRegisters")]
	internal static class OldTrophyIds
	{
		private static readonly string[][] Old = new string[9][]
		{
			new string[2] { "ITD_TrophyMire", "ITD_TrophyColossus" },
			new string[2] { "ITD Trophy Colossus", "ITD_TrophyColossus" },
			new string[2] { "ITD_Trophy_Colossus", "ITD_TrophyColossus" },
			new string[2] { "ITD_TrophyFrostGuardian", "ITD_TrophyIsvard" },
			new string[2] { "ITD Trophy Isvard", "ITD_TrophyIsvard" },
			new string[2] { "ITD_Trophy_Isvard", "ITD_TrophyIsvard" },
			new string[2] { "ITD_TrophyWarrior", "ITD_TrophyDraugmar" },
			new string[2] { "ITD Trophy Draugmar", "ITD_TrophyDraugmar" },
			new string[2] { "ITD_Trophy_Draugmar", "ITD_TrophyDraugmar" }
		};

		private static readonly FieldInfo byHash = AccessTools.Field(typeof(ObjectDB), "m_itemByHash");

		private static void Postfix(ObjectDB __instance)
		{
			Dictionary<int, GameObject> dictionary = ((byHash != null) ? (byHash.GetValue(__instance) as Dictionary<int, GameObject>) : null);
			if (dictionary == null)
			{
				return;
			}
			string[][] old = Old;
			foreach (string[] array in old)
			{
				if (dictionary.TryGetValue(array[1].GetStableHashCode(), out var value))
				{
					dictionary[array[0].GetStableHashCode()] = value;
				}
			}
		}
	}

	internal static readonly DungLog Log = new DungLog();

	internal static readonly Fixed<int> MinRooms = new Fixed<int>(6);

	internal static readonly Fixed<int> MaxRooms = new Fixed<int>(10);

	internal static readonly Fixed<bool> Ceiling = new Fixed<bool>(value: true);

	internal static readonly Fixed<string> ChestPrefab = new Fixed<string>("TreasureChest_forestcrypt");

	internal static readonly Fixed<string> SpawnerPrefab = new Fixed<string>("Spawner_Skeleton");

	internal static readonly Fixed<float> SpawnerChance = new Fixed<float>(0.5f);

	internal static readonly Fixed<float> FillSpeed = new Fixed<float>(0.6f);

	internal static readonly Fixed<string> WaterLook = new Fixed<string>("crypt");

	internal static readonly Fixed<string> WaterStyleName = new Fixed<string>("Game");

	internal const string SeaName = "IT";

	private static readonly string[][] SeaWords = new string[5][]
	{
		new string[2] { "sea events", "it event list" },
		new string[2] { "sea event ", "it event " },
		new string[2] { "sea pirates", "it event ship" },
		new string[2] { "sea pirate ", "it event ship " },
		new string[2] { "sea ", "it event " }
	};

	internal const string RowanPrefix = "itsea_";

	internal const string Name = "IT dung";

	internal const string AssetPrefix = "ImmersiveTrader.Dungeons.assets.";

	internal const string GateLocked = "itd_locked";

	internal const string GateKey = "itd_key";

	internal const string KeyPrefix = "itdung_";

	internal const bool RegisterMarkers = false;

	internal static readonly string[] RoomPrefabs = new string[2] { "testdung_room", "itdung_room" };

	private const string Resources = "ImmersiveTrader.Dungeons.templates.";

	private static readonly Regex TestDungNames = new Regex("(?<![A-Za-z0-9_])TD_[A-Za-z0-9_]*", RegexOptions.Compiled);

	private static readonly Dictionary<string, string> Named = new Dictionary<string, string>
	{
		["TD_CryptWarden"] = "ITD_meadowsboss",
		["TD_CryptWarden_Warrior"] = "ITD_bfboss",
		["TD_CryptWarden_Mire"] = "ITD_swampboss",
		["TD_FrostGuardian"] = "ITD_mountainboss",
		["TD_TrophyFrostGuardian"] = "ITD_TrophyIsvard",
		["TD_TrophyWarrior"] = "ITD_TrophyDraugmar",
		["TD_TrophyMire"] = "ITD_TrophyColossus"
	};

	internal const bool HammerGates = false;

	internal static bool SeaIslands => false;

	internal static string TemplatesWhere => "ImmersiveTrader.dll";

	internal static string CreaturesWhere => null;

	internal static string ItemId(string id)
	{
		id = Replaced(id);
		if (id == null || (!id.StartsWith("TD", StringComparison.Ordinal) && !id.StartsWith("NomadMage", StringComparison.Ordinal) && !id.StartsWith("VioletRaven", StringComparison.Ordinal)))
		{
			return id;
		}
		return ArmorIds.Prefab(id);
	}

	private static string Replaced(string id)
	{
		return id switch
		{
			"TD_PlainsStuddedHelm" => "IT_HornedFrostguardHelmet",
			"TD_PlainsStuddedJerkin" => "IT_HornedFrostguardChest",
			"TD_PlainsStuddedLegs" => "IT_HornedFrostguardLegs",
			"TD_MistlandsScaleHelm" => "IT_AmethystShadowplateHelmet",
			"TD_MistlandsScaleJerkin" => "IT_AmethystShadowplateChest",
			"TD_MistlandsScaleLegs" => "IT_AmethystShadowplateLegs",
			_ => id,
		};
	}

	internal static string SeaLine(string line)
	{
		if (line == null)
		{
			return line;
		}
		if (line.StartsWith("sea shoal here", StringComparison.Ordinal))
		{
			return "it event calm shoal              - a shoal of fish now";
		}
		string[][] seaWords = SeaWords;
		foreach (string[] array in seaWords)
		{
			if (line.StartsWith(array[0], StringComparison.Ordinal))
			{
				return array[1] + line.Substring(array[0].Length);
			}
		}
		return line;
	}

	internal static string Id(string id)
	{
		if (id != null)
		{
			return TestDungNames.Replace(id, (Match m) => (!Named.TryGetValue(m.Value, out var value)) ? ("ITD_" + m.Value.Substring(3)) : value);
		}
		return null;
	}

	internal static IEnumerable<KeyValuePair<string, string[]>> Templates()
	{
		Assembly assembly = Assembly.GetExecutingAssembly();
		string[] manifestResourceNames = assembly.GetManifestResourceNames();
		foreach (string text in manifestResourceNames)
		{
			if (!text.StartsWith("ImmersiveTrader.Dungeons.templates.", StringComparison.Ordinal) || !text.EndsWith(".blueprint", StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			string key = text.Substring("ImmersiveTrader.Dungeons.templates.".Length, text.Length - "ImmersiveTrader.Dungeons.templates.".Length - ".blueprint".Length);
			List<string> list = new List<string>();
			using (Stream stream = Packed.Open(assembly, text))
			{
				using StreamReader streamReader = new StreamReader(stream);
				string id;
				while ((id = streamReader.ReadLine()) != null)
				{
					list.Add(Id(id));
				}
			}
			yield return new KeyValuePair<string, string[]>(key, list.ToArray());
		}
	}

	internal static string T(string english)
	{
		return Tr.T(english);
	}

	internal static string F(string english, params object[] args)
	{
		return Tr.F(english, args);
	}

	internal static string N(string english)
	{
		return Tr.N(english);
	}

	internal static void RunFailed(Player player, string template)
	{
		string text = ImmersiveTrader.Dungeons.Module.DungeonIdOf(template);
		if (text != null)
		{
			TraderDungeonApi.ResetCooldown(player, text);
		}
	}

	internal static string[] Sidecar(string template)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.templates." + template + ".gates");
		if (stream == null)
		{
			return null;
		}
		List<string> list = new List<string>();
		using (StreamReader streamReader = new StreamReader(stream))
		{
			string item;
			while ((item = streamReader.ReadLine()) != null)
			{
				list.Add(item);
			}
		}
		return list.ToArray();
	}
}
