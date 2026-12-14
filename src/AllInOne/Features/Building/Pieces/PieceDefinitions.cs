// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System.Collections.Generic;
using System.Linq;
using BuildingPieces.Extensions;
using UnityEngine;

namespace BuildingPieces.PrefabManagement
{
	internal static partial class PrefabConfigManager
	{
		private static readonly Dictionary<string, PrefabConfig> PrefabConfigMap;

		public static List<PrefabConfig> GetPrefabConfigs(bool checkIfBound = true)
		{
			if (!checkIfBound)
			{
				return PrefabConfigMap.Values.ToList();
			}
			return PrefabConfigMap.Values.Where((PrefabConfig x) => x.IsBound).ToList();
		}

		internal static bool NeedsOffsetPatch(string prefabName)
		{
			if (TryGetPrefabConfig(prefabName, out var prefabConfig, checkIfBound: true))
			{
				return prefabConfig.Rule.OffsetPatch;
			}
			return false;
		}

		internal static bool NeedsCollisionPatchForGhost(string prefabName)
		{
			if (TryGetPrefabConfig(prefabName, out var prefabConfig, checkIfBound: true))
			{
				return prefabConfig.Rule.PlacementPatch;
			}
			return false;
		}

		public static bool TryGetPrefabConfig(GameObject prefab, out PrefabConfig prefabConfig, bool checkIfBound = false)
		{
			return TryGetPrefabConfig(prefab.GetPrefabName(), out prefabConfig, checkIfBound);
		}

		public static bool TryGetPrefabConfig(string prefabName, out PrefabConfig prefabConfig, bool checkIfBound = false)
		{
			if (PrefabConfigMap.TryGetValue(prefabName, out prefabConfig))
			{
				if (checkIfBound)
				{
					return prefabConfig.IsBound;
				}
				return true;
			}
			return false;
		}

		public static PrefabConfig BindPrefabConfig(GameObject prefab, Piece piece)
		{
			string prefabName = prefab.GetPrefabName();
			if (!PrefabConfigMap.TryGetValue(prefabName, out var value))
			{
				value = new PrefabConfig(prefabName);
				PrefabConfigMap[prefabName] = value;
			}
			if (!value.IsBound)
			{
				value.Bind(prefab, piece);
			}
			return value;
		}
	}
}
