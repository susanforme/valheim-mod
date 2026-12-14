// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System.Collections.Generic;
using BuildingPieces.PrefabManagement;
using UnityEngine;

namespace BuildingPieces.PieceManagement
{
	internal static class PieceNameManager
	{
		private static readonly Dictionary<string, string> DescCache = new();
		internal static string GetPieceDescription(PrefabConfig PrefabConfig)
		{
			if (DescCache.ContainsKey(PrefabConfig.Name))
			{
				return DescCache[PrefabConfig.Name];
			}
			if (PrefabConfig.PieceDesc != null)
			{
				DescCache[PrefabConfig.Name] = PrefabConfig.PieceDesc;
				return PrefabConfig.PieceDesc;
			}
			PrefabConfig.PieceDesc = FindPieceDescription(PrefabConfig.Prefab);
			DescCache[PrefabConfig.Name] = PrefabConfig.PieceDesc;
			return PrefabConfig.PieceDesc;
		}

		private static string FindPieceDescription(GameObject prefab)
		{
			if (!prefab)
			{
				return string.Empty;
			}
			HoverText component = prefab.GetComponent<HoverText>();
			if ((bool)component && !string.IsNullOrEmpty(component.m_text))
			{
				DescCache[prefab.name] = component.m_text;
				return component.m_text;
			}
			ItemDrop component2 = prefab.GetComponent<ItemDrop>();
			if ((bool)component2 && !string.IsNullOrEmpty(component2.m_itemData?.m_shared?.m_name))
			{
				DescCache[prefab.name] = component2.m_itemData.m_shared.m_name;
				return component2.m_itemData.m_shared.m_name;
			}
			Character component3 = prefab.GetComponent<Character>();
			if ((bool)component3 && !string.IsNullOrEmpty(component3.m_name))
			{
				DescCache[prefab.name] = component3.m_name;
				return component3.m_name;
			}
			RuneStone component4 = prefab.GetComponent<RuneStone>();
			if ((bool)component4 && !string.IsNullOrEmpty(component4.m_name))
			{
				DescCache[prefab.name] = component4.m_name;
				return component4.m_name;
			}
			ItemStand component5 = prefab.GetComponent<ItemStand>();
			if ((bool)component5 && !string.IsNullOrEmpty(component5.m_name))
			{
				DescCache[prefab.name] = component5.m_name;
				return component5.m_name;
			}
			MineRock component6 = prefab.GetComponent<MineRock>();
			if ((bool)component6 && !string.IsNullOrEmpty(component6.m_name))
			{
				DescCache[prefab.name] = component6.m_name;
				return component6.m_name;
			}
			Pickable component7 = prefab.GetComponent<Pickable>();
			if ((bool)component7)
			{
				return FindPieceDescription(component7.m_itemPrefab);
			}
			CreatureSpawner component8 = prefab.GetComponent<CreatureSpawner>();
			if ((bool)component8 && (bool)component8.m_creaturePrefab)
			{
				return FindPieceDescription(component8.m_creaturePrefab);
			}
			SpawnArea component9 = prefab.GetComponent<SpawnArea>();
			if ((bool)component9 && component9.m_prefabs.Count > 0)
			{
				return FindPieceDescription(component9.m_prefabs[0].m_prefab);
			}
			return string.Empty;
		}
	}
}
