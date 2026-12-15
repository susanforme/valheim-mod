using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class FortressFoundation
{
	[HarmonyPatch(typeof(TerrainComp), "ApplyToHeightmap")]
	private static class ApplyFoundation
	{
		private static void Prefix(TerrainComp __instance, List<float> heights, float[] baseHeights, Heightmap hm)
		{
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (!component || !component.IsValid())
			{
				return;
			}
			float[] array = Read(component.GetZDO(), heights.Count);
			if (array == null)
			{
				return;
			}
			for (int i = 0; i < array.Length; i++)
			{
				if (!float.IsNaN(array[i]))
				{
					heights[i] = array[i] - hm.transform.position.y;
					if (baseHeights != null)
					{
						baseHeights[i] = heights[i];
					}
				}
			}
		}
	}

	private const string DataKey = "dr_fortress_foundation_v1";
	private static readonly FieldInfo level = AccessTools.Field(typeof(TerrainComp), "m_levelDelta");
	private static readonly FieldInfo smooth = AccessTools.Field(typeof(TerrainComp), "m_smoothDelta");
	private static readonly FieldInfo modified = AccessTools.Field(typeof(TerrainComp), "m_modifiedHeight");
	private static readonly FieldInfo paint = AccessTools.Field(typeof(TerrainComp), "m_paintMask");
	private static readonly FieldInfo paintModified = AccessTools.Field(typeof(TerrainComp), "m_modifiedPaint");
	private static readonly MethodInfo save = AccessTools.Method(typeof(TerrainComp), "Save");
	private static float[] Read(ZDO zdo, int count)
	{
		byte[] byteArray = zdo.GetByteArray("dr_fortress_foundation_v1");
		if (byteArray == null || byteArray.Length == 0)
		{
			return null;
		}
		ZPackage zPackage = new ZPackage(byteArray);
		if (zPackage.ReadInt() != count)
		{
			throw new InvalidOperationException("Invalid fortress foundation dimensions");
		}
		float[] array = new float[count];
		for (int i = 0; i < count; i++)
		{
			array[i] = (zPackage.ReadBool() ? zPackage.ReadSingle() : float.NaN);
		}
		return array;
	}

	internal static void Level(TerrainComp compiler, Heightmap map, Vector3 origin, float radius, bool clearLava = false)
	{
		ZDO zDO = compiler.GetComponent<ZNetView>().GetZDO();
		int num = map.m_width + 1;
		int num2 = num * num;
		float[] array = Read(zDO, num2);
		if (array == null)
		{
			array = new float[num2];
			for (int i = 0; i < num2; i++)
			{
				array[i] = float.NaN;
			}
		}
		float[] array2 = (float[])level.GetValue(compiler);
		float[] array3 = (float[])smooth.GetValue(compiler);
		bool[] array4 = (bool[])modified.GetValue(compiler);
		Color[] array5 = (Color[])paint.GetValue(compiler);
		bool[] array6 = (bool[])paintModified.GetValue(compiler);
		Vector3 vector = map.transform.position - new Vector3((float)map.m_width * map.m_scale / 2f, 0f, (float)map.m_width * map.m_scale / 2f);
		for (int j = 0; j < num; j++)
		{
			for (int k = 0; k < num; k++)
			{
				float num3 = vector.x + (float)k * map.m_scale - origin.x;
				float num4 = vector.z + (float)j * map.m_scale - origin.z;
				if (!(num3 * num3 + num4 * num4 > radius * radius))
				{
					int num5 = j * num + k;
					array[num5] = origin.y;
					array2[num5] = (array3[num5] = 0f);
					array4[num5] = true;
					array5[num5] = (clearLava ? new Color(1f, 0f, 0f, 0f) : Heightmap.m_paintMaskDirt);
					array6[num5] = true;
				}
			}
		}
		ZPackage zPackage = new ZPackage();
		zPackage.Write(num2);
		float[] array7 = array;
		foreach (float num6 in array7)
		{
			bool flag = !float.IsNaN(num6);
			zPackage.Write(flag);
			if (flag)
			{
				zPackage.Write(num6);
			}
		}
		zDO.Set("dr_fortress_foundation_v1", zPackage.GetArray());
		save.Invoke(compiler, new object[1] { false });
		map.Poke();
		if ((bool)ClutterSystem.instance)
		{
			ClutterSystem.instance.ResetGrass(origin, radius);
		}
	}
}
