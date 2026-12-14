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

	// Work only on listed vanilla tools and our round variants. Landscape tools have a
	// separate piece table, cached radii and serialization format.
	internal static void Apply()
	{
		var db = ObjectDB.instance;
		if (!db) return;
		float scale = Settings.Ready ? Scale : 1;
		foreach (var tool in TerrainTools.TerrainCatalog.Tools)
		{
			if (tool.Square) continue;
			if (tool.Operation) Set(tool.Operation.m_settings, scale);
			if (db.m_terrainOps == null) continue;
			foreach (var op in db.m_terrainOps)
				if (op && op.name == tool.Id) Set(op.m_settings, scale);
		}
	}

	internal static void Restore()
	{
		foreach (var kv in Originals)
		{
			kv.Key.m_levelRadius = kv.Value.Level;
			kv.Key.m_raiseRadius = kv.Value.Raise;
			kv.Key.m_smoothRadius = kv.Value.Smooth;
			kv.Key.m_paintRadius = kv.Value.Paint;
		}
		Originals.Clear();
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
