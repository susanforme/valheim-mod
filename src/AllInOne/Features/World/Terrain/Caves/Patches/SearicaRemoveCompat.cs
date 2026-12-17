using System;
using System.Reflection;
using HarmonyLib;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

internal static class SearicaRemoveCompat
{
	private static float _radius = -1f;

	public static bool IsRemoveRequest(TerrainOp.Settings settings)
	{
		if (CaveSettings.RemoveModsClearsCaves.IsOn())
		{
			if (settings != null && !settings.m_level && !settings.m_raise && !settings.m_smooth)
			{
				return !settings.m_paintCleared;
			}
			return false;
		}
		return false;
	}

	private static float SpotRadius()
	{
		if (_radius > 0f)
		{
			return _radius;
		}
		Type type = AccessTools.TypeByName("TerrainTools.Helpers.PreciseTerrainModifier");
		FieldInfo fieldInfo = ((type != null) ? AccessTools.Field(type, "FixedRadius") : null);
		object obj = (((object)fieldInfo != null && fieldInfo.IsStatic) ? fieldInfo.GetValue(null) : null);
		_radius = ((obj != null) ? Mathf.Max(1f, Convert.ToSingle(obj)) : 2f);
		return _radius;
	}

	public static void RestoreSpot(Vector3 position)
	{
		if (!VoxelWorld.IsCarvedZoneAt(position))
		{
			AllInOnePlugin.Log.Debug?.Write(string.Format("Remove-modifications at {0}: no voxel zone here, nothing of HearthBelow's to undo.", position));
			return;
		}
		float num = SpotRadius();
		int num2 = VoxelWorld.RestoreAt(position, num);
		AllInOnePlugin.Log.Debug?.Write(string.Format("Remove-modifications at {0} r={1:0.0}: removed {2} carve(s).", position, num, num2));
		if (num2 == 0)
		{
			Player.m_localPlayer?.Message(MessageHud.MessageType.Center, "$hearthbelow_spot_nothing");
		}
	}
}
