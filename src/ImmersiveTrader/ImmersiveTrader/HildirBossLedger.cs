using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class HildirBossLedger
{
	private static readonly Dictionary<string, int> Killed = new Dictionary<string, int>(StringComparer.Ordinal);

	private static bool _loaded;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-hildir-bosses.txt");

	internal static void Reload()
	{
		Killed.Clear();
		_loaded = false;
	}

	private static void Load()
	{
		if (_loaded)
		{
			return;
		}
		string[] array = StateFile.ReadLines(FilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length == 3 && int.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				Killed[array2[0] + "|" + array2[1]] = result;
			}
		}
		_loaded = true;
	}

	private static void Save()
	{
		StateFile.Rewrite(FilePath, Killed.Select((KeyValuePair<string, int> k) =>
		{
			int num = k.Key.IndexOf('|');
			return k.Key.Substring(0, num) + "\t" + k.Key.Substring(num + 1) + "\t" + k.Value.ToString(CultureInfo.InvariantCulture);
		}));
	}

	private static int Count(string boss)
	{
		if (!WorldScopeRules.Find(WorldScope.ReadIds(), (string id) => new KeyValuePair<bool, int>(Killed.TryGetValue(id + "|" + boss, out var value2), value2), out var value))
		{
			return 0;
		}
		return value;
	}

	internal static void RegisterKill(string prefab)
	{
		string text = prefab.Replace("(Clone)", string.Empty).Trim();
		if (ContractTargets.BossDungeons.ContainsKey(text))
		{
			Load();
			string key = WorldScope.Id() + "|" + text;
			Killed[key] = Count(text) + 1;
			try
			{
				Save();
			}
			catch (Exception ex)
			{
				Plugin.Log.LogWarning("Hildir boss ledger not saved: " + ex.Message);
			}
			Plugin.Log.LogInfo($"Hildir boss killed: {text} ({Killed[key]}/{Dungeons(ContractTargets.BossDungeons[text])} in this world).");
		}
	}

	internal static bool Available(string target)
	{
		// A joining player's local ledger cannot rule out a contract in the host's world.
		// RefusalReason.Contract checks the server's ledger before issuing it.
		if (!MultiplayerNetwork.IsServerAuthority || !ContractTargets.IsComposite(target))
		{
			return true;
		}
		Load();
		foreach (string item in ContractTargets.Bosses(target))
		{
			if (Count(item) >= Dungeons(ContractTargets.BossDungeons[item]))
			{
				return false;
			}
		}
		return true;
	}

	private static int Dungeons(string location)
	{
		if (ZoneSystem.instance == null)
		{
			return 0;
		}
		return Enumerable.Count(ZoneSystem.instance.m_locationInstances.Values, (ZoneSystem.LocationInstance i) => (i.m_location?.m_prefabName ?? string.Empty).StartsWith(location, StringComparison.OrdinalIgnoreCase));
	}
}
