// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class TerrainCopier
{
	private static AccessTools.FieldRef<TerrainComp, Heightmap> _hmapRef;

	private static AccessTools.FieldRef<TerrainComp, float[]> _levelDeltaRef;

	private static AccessTools.FieldRef<TerrainComp, float[]> _smoothDeltaRef;

	private static AccessTools.FieldRef<TerrainComp, bool[]> _modifiedRef;

	private static AccessTools.FieldRef<TerrainComp, int> _widthRef;

	internal const float Step = 1f;

	private static AccessTools.FieldRef<TerrainComp, ZNetView> _nviewRef;

	private static MethodInfo _saveMethod;

	private const float BlendBand = 2f;

	private static void EnsureRefs()
	{
		if (_hmapRef == null)
		{
			_hmapRef = AccessTools.FieldRefAccess<TerrainComp, Heightmap>("m_hmap");
			_levelDeltaRef = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_levelDelta");
			_smoothDeltaRef = AccessTools.FieldRefAccess<TerrainComp, float[]>("m_smoothDelta");
			_modifiedRef = AccessTools.FieldRefAccess<TerrainComp, bool[]>("m_modifiedHeight");
			_widthRef = AccessTools.FieldRefAccess<TerrainComp, int>("m_width");
		}
	}

	internal static float[] Sample(Vector3 anchor, float yaw, float radius, out int size)
	{
		int num = Mathf.CeilToInt(radius / 1f);
		size = num * 2 + 1;
		float[] array = new float[size * size];
		Quaternion quaternion = Quaternion.Euler(0f, yaw, 0f);
		for (int i = -num; i <= num; i++)
		{
			for (int j = -num; j <= num; j++)
			{
				if (!Heightmap.GetHeight(anchor + quaternion * new Vector3((float)j * 1f, 0f, (float)i * 1f), out var height))
				{
					height = anchor.y;
				}
				array[(i + num) * size + (j + num)] = height - anchor.y;
			}
		}
		return array;
	}

	internal static int Apply(Vector3 anchor, float yaw, float[] data, int size, float permittedRadius)
	{
		if (data == null || size <= 0)
		{
			return 0;
		}
		EnsureRefs();
		if (_nviewRef == null)
		{
			_nviewRef = AccessTools.FieldRefAccess<TerrainComp, ZNetView>("m_nview");
			_saveMethod = AccessTools.Method(typeof(TerrainComp), "Save", new Type[1] { typeof(bool) });
		}
		if (_hmapRef == null || _levelDeltaRef == null)
		{
			return 0;
		}
		int num = (size - 1) / 2;
		// Samples fill a square, but only the circle approved by the server is writable.
		float radius = Mathf.Min(num * Step, permittedRadius);
		Quaternion inv = Quaternion.Inverse(Quaternion.Euler(0f, yaw, 0f));
		List<Heightmap> list = new List<Heightmap>();
		Heightmap.FindHeightmap(anchor, radius, list);
		int num2 = 0;
		foreach (Heightmap item in list)
		{
			if (item == null || item.IsDistantLod || item.m_terrainCompilerPrefab == null)
			{
				continue;
			}
			TerrainComp andCreateTerrainCompiler = item.GetAndCreateTerrainCompiler();
			if (andCreateTerrainCompiler == null)
			{
				continue;
			}
			ZNetView zNetView = _nviewRef(andCreateTerrainCompiler);
			if (zNetView == null || !zNetView.IsValid())
			{
				continue;
			}
			if (!zNetView.IsOwner())
			{
				zNetView.ClaimOwnership();
				if (!zNetView.IsOwner()) continue;
			}
			int num3 = ApplyTo(andCreateTerrainCompiler, item, anchor, inv, radius, num, data, size);
			if (num3 > 0)
			{
				num2 += num3;
				if (_saveMethod != null)
				{
					_saveMethod.Invoke(andCreateTerrainCompiler, new object[1] { false });
				}
				item.Poke();
			}
		}
		if (num2 > 0 && ClutterSystem.instance != null)
		{
			ClutterSystem.instance.ResetGrass(anchor, radius);
		}
		return num2;
	}

	private static int ApplyTo(TerrainComp tc, Heightmap hmap, Vector3 anchor, Quaternion inv, float radius, int half, float[] data, int size)
	{
		float[] array = _levelDeltaRef(tc);
		float[] array2 = _smoothDeltaRef(tc);
		bool[] array3 = _modifiedRef(tc);
		int num = _widthRef(tc);
		if (array == null || array3 == null)
		{
			return 0;
		}
		int num2 = num + 1;
		int num3 = num / 2;
		float scale = hmap.m_scale;
		Vector3 position = hmap.transform.position;
		int num4 = 0;
		for (int i = 0; i < num2; i++)
		{
			for (int j = 0; j < num2; j++)
			{
				Vector3 vector = position + new Vector3((float)(j - num3) * scale, 0f, (float)(i - num3) * scale);
				Vector3 vector2 = inv * (vector - anchor);
				vector2.y = 0f;
				if (!WorldRange.Near(vector2.x, 0f, vector2.z, radius))
				{
					continue;
				}
				float magnitude = vector2.magnitude;
				float num5 = anchor.y + Sample(data, size, half, vector2.x / 1f, vector2.z / 1f);
				float height = hmap.GetHeight(j, i);
				float num6 = Mathf.Min(2f, radius * 0.25f);
				if (num6 > 0f && magnitude > radius - num6)
				{
					float t = (radius - magnitude) / num6;
					num5 = Mathf.Lerp(height, num5, t);
				}
				float num7 = num5 - height;
				if (!WorldRange.Finite(num7) || Mathf.Abs(num7) < 0.01f || Location.IsInsideNoBuildLocation(vector))
				{
					continue;
				}
				int num8 = i * num2 + j;
				if (num8 < array.Length)
				{
					float num9 = ((array2 != null && num8 < array2.Length) ? array2[num8] : 0f);
					array[num8] = Mathf.Clamp(array[num8] + num7 + num9, -8f, 8f);
					if (array2 != null && num8 < array2.Length)
					{
						array2[num8] = 0f;
					}
					array3[num8] = true;
					num4++;
				}
			}
		}
		return num4;
	}

	private static float Sample(float[] data, int size, int half, float gx, float gz)
	{
		float num = Mathf.Clamp(gx + (float)half, 0f, size - 1);
		float num2 = Mathf.Clamp(gz + (float)half, 0f, size - 1);
		int num3 = Mathf.FloorToInt(num);
		int num4 = Mathf.FloorToInt(num2);
		int num5 = Mathf.Min(num3 + 1, size - 1);
		int num6 = Mathf.Min(num4 + 1, size - 1);
		float t = num - (float)num3;
		float t2 = num2 - (float)num4;
		float a = Mathf.Lerp(data[num4 * size + num3], data[num4 * size + num5], t);
		float b = Mathf.Lerp(data[num6 * size + num3], data[num6 * size + num5], t);
		return Mathf.Lerp(a, b, t2);
	}
}
