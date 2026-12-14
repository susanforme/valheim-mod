// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class TerrainRadius
{
	private sealed class Base
	{
		internal float Level;

		internal float Raise;

		internal float Smooth;

		internal float Paint;
	}

	private static readonly Dictionary<TerrainOp.Settings, Base> Originals = new Dictionary<TerrainOp.Settings, Base>();

	private static float Scale
	{
		get
		{
			if (AllInOnePlugin.TerrainToolRadius == null)
			{
				return 1f;
			}
			return Mathf.Clamp(AllInOnePlugin.TerrainToolRadius.Value, 50f, 300f) / 100f;
		}
	}

	internal static void Apply()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || instance.m_items == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>();
		HashSet<TerrainOp> hashSet2 = new HashSet<TerrainOp>();
		foreach (GameObject item in instance.m_items)
		{
			if (item == null)
			{
				continue;
			}
			ItemDrop component = item.GetComponent<ItemDrop>();
			PieceTable pieceTable = ((component != null) ? component.m_itemData.m_shared.m_buildPieces : null);
			if (pieceTable == null || pieceTable.m_pieces == null)
			{
				continue;
			}
			foreach (GameObject piece in pieceTable.m_pieces)
			{
				TerrainOp terrainOp = ((piece != null) ? piece.GetComponent<TerrainOp>() : null);
				if (!(terrainOp == null))
				{
					hashSet2.Add(terrainOp);
					hashSet.Add(Utils.GetPrefabName(piece.name));
				}
			}
		}
		if (instance.m_terrainOps != null)
		{
			foreach (TerrainOp terrainOp2 in instance.m_terrainOps)
			{
				if (terrainOp2 != null && hashSet.Contains(Utils.GetPrefabName(terrainOp2.gameObject.name)))
				{
					hashSet2.Add(terrainOp2);
				}
			}
		}
		float scale = Scale;
		foreach (TerrainOp item2 in hashSet2)
		{
			Set(item2.m_settings, scale);
		}
	}

	private static void Set(TerrainOp.Settings s, float scale)
	{
		if (s != null)
		{
			if (!Originals.TryGetValue(s, out var value))
			{
				value = new Base
				{
					Level = s.m_levelRadius,
					Raise = s.m_raiseRadius,
					Smooth = s.m_smoothRadius,
					Paint = s.m_paintRadius
				};
				Originals[s] = value;
			}
			s.m_levelRadius = value.Level * scale;
			s.m_raiseRadius = value.Raise * scale;
			s.m_smoothRadius = value.Smooth * scale;
			s.m_paintRadius = value.Paint * scale;
		}
	}
}

[HarmonyPatch(typeof(ObjectDB), "Awake")]
internal static class Patch_ObjectDB_Awake_TerrainRadius
{
	private static void Postfix()
	{
		TerrainRadius.Apply();
	}
}

[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
internal static class Patch_ObjectDB_CopyOtherDB_TerrainRadius
{
	private static void Postfix()
	{
		TerrainRadius.Apply();
	}
}
