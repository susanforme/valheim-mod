using System;
using System.Collections.Generic;
using System.Linq;

namespace EpicLoot;

public sealed class CreatureBiomeRegistry
{
	private readonly List<string> _names = new List<string>();

	private readonly List<List<string>> _bossKeys = new List<List<string>>();

	public IReadOnlyList<string> Names => _names;

	public CreatureBiomeRegistry(IEnumerable<KeyValuePair<string, IEnumerable<string>>> biomesInOrder)
	{
		foreach (KeyValuePair<string, IEnumerable<string>> item in biomesInOrder)
		{
			if (!string.IsNullOrEmpty(item.Key) && Canonical(item.Key) == null)
			{
				_names.Add(item.Key);
				_bossKeys.Add((item.Value ?? Enumerable.Empty<string>()).Where((string k) => !string.IsNullOrEmpty(k)).ToList());
			}
		}
	}

	public int Order(string biome)
	{
		for (int i = 0; i < _names.Count; i++)
		{
			if (string.Equals(_names[i], biome, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return int.MaxValue;
	}

	public string Canonical(string name)
	{
		return _names.FirstOrDefault((string n) => string.Equals(n, name, StringComparison.OrdinalIgnoreCase));
	}

	public string BiomeOfBossKey(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		for (int i = 0; i < _names.Count; i++)
		{
			if (_bossKeys[i].Any((string k) => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)))
			{
				return _names[i];
			}
		}
		return null;
	}

	public string Earliest(IEnumerable<string> biomes)
	{
		return biomes?.Where((string b) => Order(b) != int.MaxValue).OrderBy(Order).FirstOrDefault();
	}
}
