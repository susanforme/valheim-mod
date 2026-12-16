using System;
using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public static class NativeObjects
{
	private static readonly HashSet<int> Listed = new HashSet<int>();

	private static readonly Dictionary<int, bool> Verdicts = new Dictionary<int, bool>();

	private static readonly Dictionary<int, bool> VerdictsWithPickables = new Dictionary<int, bool>();

	private static int _listedFrom = -1;

	public static bool IsOwnProp(string name)
	{
		if (!name.StartsWith("ImmersiveTrader", StringComparison.OrdinalIgnoreCase) && !name.StartsWith("IT_", StringComparison.Ordinal) && !name.StartsWith("TD_", StringComparison.Ordinal))
		{
			return name.StartsWith("RNR", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	internal static bool IsNaturalPrefab(ZNetScene scene, int prefabHash, bool loosePickables = false)
	{
		Refresh();
		Dictionary<int, bool> dictionary = (loosePickables ? VerdictsWithPickables : Verdicts);
		if (dictionary.TryGetValue(prefabHash, out var value))
		{
			return value;
		}
		GameObject gameObject = ((scene != null) ? scene.GetPrefab(prefabHash) : null);
		return dictionary[prefabHash] = gameObject != null && Judge(gameObject, prefabHash, loosePickables);
	}

	internal static bool PlayerPlaced(ZDO zdo)
	{
		if (zdo != null)
		{
			return zdo.GetLong(ZDOVars.s_creator, 0L) != 0;
		}
		return false;
	}

	internal static bool IsNaturalInstance(GameObject go, bool loosePickables = false)
	{
		if (go == null)
		{
			return false;
		}
		Piece componentInParent = go.GetComponentInParent<Piece>();
		if (componentInParent != null)
		{
			if (componentInParent.gameObject != go)
			{
				return false;
			}
			ZNetView component = go.GetComponent<ZNetView>();
			if (component == null || !component.IsValid() || PlayerPlaced(component.GetZDO()))
			{
				return false;
			}
		}
		Refresh();
		int stableHashCode = Utils.GetPrefabName(go).GetStableHashCode();
		Dictionary<int, bool> dictionary = (loosePickables ? VerdictsWithPickables : Verdicts);
		if (dictionary.TryGetValue(stableHashCode, out var value))
		{
			return value;
		}
		return dictionary[stableHashCode] = Judge(go, stableHashCode, loosePickables);
	}

	private static bool Judge(GameObject o, int hash, bool loosePickables)
	{
		if (o.GetComponent<Character>() != null || o.GetComponent<Player>() != null || o.GetComponent<ItemDrop>() != null || o.GetComponent<Container>() != null)
		{
			return false;
		}
		bool flag = o.GetComponent<Piece>() != null;
		if (flag && o.GetComponent<WearNTear>() != null)
		{
			return false;
		}
		string prefabName = Utils.GetPrefabName(o);
		if (Listed.Contains(hash))
		{
			return true;
		}
		if (flag && o.GetComponent<Pickable>() == null && o.GetComponent<TreeBase>() == null && o.GetComponent<Destructible>() == null)
		{
			return false;
		}
		if (o.GetComponent<TreeBase>() != null || o.GetComponent<TreeLog>() != null || prefabName.IndexOf("_stub", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			return true;
		}
		if (IsOwnProp(prefabName))
		{
			return false;
		}
		if (o.GetComponent<MineRock>() != null || o.GetComponent<MineRock5>() != null || (o.GetComponent<Destructible>() != null && o.GetComponent<WearNTear>() == null))
		{
			return true;
		}
		if (loosePickables)
		{
			return o.GetComponent<Pickable>() != null;
		}
		return false;
	}

	private static void Refresh()
	{
		List<ZoneSystem.ZoneVegetation> list = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_vegetation : null);
		if (list == null || list.Count == _listedFrom)
		{
			return;
		}
		Listed.Clear();
		Verdicts.Clear();
		VerdictsWithPickables.Clear();
		foreach (ZoneSystem.ZoneVegetation item in list)
		{
			if (item?.m_prefab != null)
			{
				Listed.Add(item.m_prefab.name.GetStableHashCode());
			}
		}
		_listedFrom = list.Count;
	}
}
