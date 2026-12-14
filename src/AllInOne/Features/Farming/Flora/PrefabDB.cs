// Adapted from PlantEverything 1.21.4 by Advize. See Modules.md for provenance.
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AllInOne.Flora;

internal class PrefabDB
{
	internal string key;

	internal Heightmap.Biome biome;

	protected Dictionary<string, int> resources;

	internal int resourceCost;

	internal int resourceReturn;

	internal bool extraDrops;

	internal bool tolerateCold;

	internal bool tolerateHeat;

	internal bool icon;

	internal bool enabled = true;

	internal GameObject Prefab => StaticMembers.prefabRefs[key];

	internal KeyValuePair<string, int> Resource
	{
		get
		{
			if (Resources.Count <= 0)
			{
				return new KeyValuePair<string, int>(Prefab.GetComponent<Pickable>().m_itemPrefab.name, resourceCost);
			}
			return Resources.First();
		}
		set
		{
			if (resources == null)
			{
				resources = new Dictionary<string, int>();
			}
			resources.Add(value.Key, value.Value);
		}
	}

	internal Dictionary<string, int> Resources
	{
		get
		{
			return resources ?? new Dictionary<string, int>();
		}
		set
		{
			resources = value;
		}
	}
}
