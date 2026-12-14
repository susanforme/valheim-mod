using System;
using System.Reflection;
using HarmonyLib;
using Jotunn;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class Radius_Patches
{
	[HarmonyPatch(typeof(TerrainOp.Settings), "Serialize")]
	private static class Serialize_Patch
	{
		private static void Postfix(ZPackage pkg, UnityEngine.Object prefab)
		{
			try
			{
				if (LandscapeTools.Enabled && pkg != null)
				{
					var op = AsTerrainOp(prefab);
					if (!TerrainOP_Registry_Patches.IsOurs(op)) return;
					pkg.Write(NetworkProtocol.HoeRadiusMagic);
					pkg.Write(DeltaOf(op));
					pkg.Write(op.m_settings.m_square);
				}
			}
			catch (Exception e)
			{
				WarnOnce("serialize", e);
			}
		}
	}

	[HarmonyPatch(typeof(TerrainOp.Settings), "Deserialize")]
	private static class Deserialize_Patch
	{
		private static void Postfix(ZPackage pkg, ref TerrainOp.Settings __result)
		{
			try
			{
				if (__result == null || pkg == null || pkg.Size() - pkg.GetPos() != 9)
				{
					return;
				}
				int pos = pkg.GetPos();
				if (pkg.ReadInt() != NetworkProtocol.HoeRadiusMagic)
				{
					pkg.SetPos(pos);
					return;
				}
				float delta = pkg.ReadSingle();
				bool square = pkg.ReadBool();
				float radius = __result.GetRadius() + delta;
				if (!LandscapeTools.Enabled || !(radius >= 0f && radius <= 256f))
				{
					__result = null;
					return;
				}
				__result = WithDelta(__result, delta);
				__result.m_square = square;
			}
			catch (Exception e)
			{
				__result = null;
				WarnOnce("deserialize", e);
			}
		}
	}

	internal const int Magic = NetworkProtocol.HoeRadiusMagic;

	private static readonly MethodInfo _clone = typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic);

	private static bool _warned;

	private static void WarnOnce(string what, Exception e)
	{
		if (!_warned)
		{
			_warned = true;
			AllInOnePlugin.Log.LogWarning("[MyDirtyHoe] radius-over-the-wire " + what + " failed; " + e);
		}
	}

	private static TerrainOp AsTerrainOp(UnityEngine.Object o)
	{
		if (o is TerrainOp result)
		{
			return result;
		}
		if (o is GameObject gameObject)
		{
			return gameObject.GetComponent<TerrainOp>();
		}
		if (o is Component component)
		{
			return component.GetComponent<TerrainOp>();
		}
		return null;
	}

	internal static float DeltaOf(TerrainOp placed)
	{
		if (placed == null || placed.m_settings == null || ObjectDB.instance == null)
		{
			return 0f;
		}
		int stableHashCode = Utils.GetPrefabName(placed.gameObject.name).GetStableHashCode();
		if (!ObjectDB.instance.TryGetTerrainOp(stableHashCode, out var prefab) || prefab == null || prefab.m_settings == null)
		{
			return 0f;
		}
		TerrainOp.Settings settings = placed.m_settings;
		TerrainOp.Settings settings2 = prefab.m_settings;
		if (settings.m_level)
		{
			return settings.m_levelRadius - settings2.m_levelRadius;
		}
		if (settings.m_raise)
		{
			return settings.m_raiseRadius - settings2.m_raiseRadius;
		}
		if (settings.m_smooth)
		{
			return settings.m_smoothRadius - settings2.m_smoothRadius;
		}
		if (settings.m_paintCleared)
		{
			return settings.m_paintRadius - settings2.m_paintRadius;
		}
		return 0f;
	}

	internal static TerrainOp.Settings WithDelta(TerrainOp.Settings src, float delta)
	{
		TerrainOp.Settings settings = (TerrainOp.Settings)_clone.Invoke(src, null);
		if (settings.m_level)
		{
			settings.m_levelRadius = Math.Max(settings.m_levelRadius + delta, 0f);
		}
		if (settings.m_raise)
		{
			settings.m_raiseRadius = Math.Max(settings.m_raiseRadius + delta, 0f);
		}
		if (settings.m_smooth)
		{
			settings.m_smoothRadius = Math.Max(settings.m_smoothRadius + delta, 0f);
		}
		if (settings.m_paintCleared)
		{
			settings.m_paintRadius = Math.Max(settings.m_paintRadius + delta, 0f);
		}
		return settings;
	}
}
