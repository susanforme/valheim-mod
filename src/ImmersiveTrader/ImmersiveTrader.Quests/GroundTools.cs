using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using HarmonyLib;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class GroundTools
{
	internal const string Help = "it camps ground [size 5-60]   (levels a square of ground around you, 25 m by default, paints it dirt and removes trees, rocks and bushes in it) | it camps ground fill [radius 2-30]   (stand on the rim of a hole: raises the ground inside the radius up to your height, never lowers it)";

	private static readonly MethodInfo DoOp = AccessTools.Method(typeof(TerrainComp), "DoOperation");

	private static readonly FieldInfo CompView = AccessTools.Field(typeof(TerrainComp), "m_nview");

	internal static bool Command(string[] args, Terminal context)
	{
		if (args.Length == 0 || args[0] != "ground")
		{
			return false;
		}
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || ZNetScene.instance == null)
		{
			context.AddString("Enter a world first.");
			return true;
		}
		if (args.Length > 1 && args[1] == "fill")
		{
			float result = 8f;
			if (args.Length > 2 && (!float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out result) || result < 2f || result > 30f))
			{
				context.AddString("it camps ground [size 5-60]   (levels a square of ground around you, 25 m by default, paints it dirt and removes trees, rocks and bushes in it) | it camps ground fill [radius 2-30]   (stand on the rim of a hole: raises the ground inside the radius up to your height, never lowers it)");
				return true;
			}
			Vector3 position = localPlayer.transform.position;
			if (!ZoneSystem.instance.GetGroundHeight(position, out var height))
			{
				height = position.y;
			}
			position.y = height;
			TerrainOp.Settings settings = Template("mud_road");
			settings.m_level = false;
			settings.m_smooth = false;
			settings.m_paintCleared = false;
			settings.m_paintHeightCheck = false;
			settings.m_raise = true;
			settings.m_raiseRadius = result;
			settings.m_raiseDelta = 0f;
			settings.m_raisePower = 0f;
			settings.m_square = false;
			Apply(position, result + 2f, settings);
			context.AddString("Ground inside " + result.ToString("F0") + " m raised up to " + height.ToString("F1") + " m (nothing was lowered). 'it camps refresh' next to the camp puts the board, the Lox and the wagon back on the new ground.");
			return true;
		}
		float result2 = 25f;
		if (args.Length > 1 && (!float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out result2) || result2 < 5f || result2 > 60f))
		{
			context.AddString("it camps ground [size 5-60]   (levels a square of ground around you, 25 m by default, paints it dirt and removes trees, rocks and bushes in it) | it camps ground fill [radius 2-30]   (stand on the rim of a hole: raises the ground inside the radius up to your height, never lowers it)");
			return true;
		}
		float half = result2 / 2f;
		Vector3 position2 = localPlayer.transform.position;
		if (!ZoneSystem.instance.GetGroundHeight(position2, out var height2))
		{
			height2 = position2.y;
		}
		position2.y = height2;
		int num = RemoveObjects(position2, half);
		Level(position2, half);
		context.AddString("Ground " + result2.ToString("F0") + " x " + result2.ToString("F0") + " m levelled at " + height2.ToString("F1") + " m, painted as dirt; removed " + num + " tree/rock/bush objects.");
		return true;
	}

	internal static int ClearAndLevel(Vector3 center, float size)
	{
		if (ZNetScene.instance == null || ZoneSystem.instance == null)
		{
			return 0;
		}
		float half = Mathf.Clamp(size, 5f, 60f) / 2f;
		if (!ZoneSystem.instance.GetGroundHeight(center, out var height))
		{
			height = center.y;
		}
		center.y = height;
		int result = RemoveObjects(center, half);
		Level(center, half);
		return result;
	}

	private static TerrainOp.Settings Template(string prefabName)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab(prefabName);
		TerrainOp terrainOp = (prefab ? prefab.GetComponent<TerrainOp>() : null);
		TerrainOp.Settings settings = (TerrainOp.Settings)Activator.CreateInstance(typeof(TerrainOp.Settings));
		if (terrainOp != null)
		{
			FieldInfo[] fields = typeof(TerrainOp.Settings).GetFields(BindingFlags.Instance | BindingFlags.Public);
			foreach (FieldInfo fieldInfo in fields)
			{
				fieldInfo.SetValue(settings, fieldInfo.GetValue(terrainOp.m_settings));
			}
		}
		return settings;
	}

	private static void Level(Vector3 center, float half)
	{
		TerrainOp.Settings settings = Template("mud_road");
		settings.m_level = true;
		settings.m_levelOffset = 0f;
		settings.m_levelRadius = half;
		settings.m_square = true;
		settings.m_raise = false;
		settings.m_smooth = true;
		settings.m_smoothRadius = half + 3f;
		settings.m_smoothPower = 3f;
		settings.m_paintCleared = true;
		settings.m_paintHeightCheck = false;
		settings.m_paintType = TerrainModifier.PaintType.Dirt;
		settings.m_paintRadius = 0f;
		GroundReseat.Mark(center, half * 1.5f + 3f);
		Apply(center, half + 4f, settings);
		float num = 3.2f;
		float num2 = 2.4f;
		int num3 = Mathf.CeilToInt(half * 2f / num);
		for (int i = 0; i <= num3; i++)
		{
			for (int j = 0; j <= num3; j++)
			{
				Vector3 at = new Vector3(center.x - half + Mathf.Min((float)i * num, half * 2f), center.y, center.z - half + Mathf.Min((float)j * num, half * 2f));
				TerrainOp.Settings settings2 = Template("mud_road");
				settings2.m_level = false;
				settings2.m_raise = false;
				settings2.m_smooth = false;
				settings2.m_paintCleared = true;
				settings2.m_paintHeightCheck = false;
				settings2.m_paintType = TerrainModifier.PaintType.Dirt;
				settings2.m_paintRadius = num2;
				Apply(at, num2 + 1f, settings2);
			}
		}
	}

	internal static void RaiseTo(Vector3 at, float radius, float level)
	{
		if (!(ZNetScene.instance == null))
		{
			at.y = level;
			TerrainOp.Settings settings = Template("mud_road");
			settings.m_level = false;
			settings.m_smooth = false;
			settings.m_paintCleared = false;
			settings.m_paintHeightCheck = false;
			settings.m_raise = true;
			settings.m_raiseRadius = radius;
			settings.m_raiseDelta = 0f;
			settings.m_raisePower = 0f;
			settings.m_square = false;
			GroundReseat.Mark(at, radius);
			Apply(at, radius + 2f, settings);
		}
	}

	private static void Apply(Vector3 at, float radius, TerrainOp.Settings settings)
	{
		List<Heightmap> list = new List<Heightmap>();
		Heightmap.FindHeightmap(at, radius, list);
		foreach (Heightmap item in list)
		{
			TerrainComp andCreateTerrainCompiler = item.GetAndCreateTerrainCompiler();
			ZNetView zNetView = ((CompView != null) ? (CompView.GetValue(andCreateTerrainCompiler) as ZNetView) : null);
			if (zNetView != null && zNetView.IsValid() && !zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
			}
			DoOp.Invoke(andCreateTerrainCompiler, new object[3]
			{
				at,
				Vector3.one,
				settings
			});
		}
	}

	private static List<ZNetView> Instances()
	{
		IDictionary dictionary = AccessTools.Field(typeof(ZNetScene), "m_instances").GetValue(ZNetScene.instance) as IDictionary;
		List<ZNetView> list = new List<ZNetView>();
		if (dictionary != null)
		{
			foreach (object value in dictionary.Values)
			{
				if (value is ZNetView item)
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	private static int RemoveObjects(Vector3 center, float half)
	{
		int num = 0;
		foreach (ZNetView item in Instances())
		{
			if ((bool)item && item.IsValid())
			{
				GameObject gameObject = item.gameObject;
				Vector3 position = gameObject.transform.position;
				if (!(Mathf.Abs(position.x - center.x) > half + 0.5f) && !(Mathf.Abs(position.z - center.z) > half + 0.5f) && NativeObjects.IsNaturalInstance(gameObject, loosePickables: true))
				{
					item.ClaimOwnership();
					ZNetScene.instance.Destroy(gameObject);
					num++;
				}
			}
		}
		return num;
	}
}
