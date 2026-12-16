using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestSnow
{
	private sealed class Read
	{
		internal Color32[] Colours = new Color32[0];

		internal float At;
	}

	private const float Deep = 0.1f;

	private const float Fresh = 2f;

	private static readonly Dictionary<Heightmap, Read> reads = new Dictionary<Heightmap, Read>();

	private static AccessTools.FieldRef<Heightmap, Mesh>? renderMesh;

	private static AccessTools.FieldRef<Heightmap, Texture2D>? paintMask;

	private static bool broken;

	private static bool told;

	internal static float Over(float x, float z)
	{
		if (broken)
		{
			return 0f;
		}
		try
		{
			Heightmap heightmap = Heightmap.FindHeightmap(new Vector3(x, 0f, z));
			if (heightmap == null || heightmap.IsDistantLod || heightmap.m_scale != 1f || heightmap.m_width <= 0)
			{
				return 0f;
			}
			if (renderMesh == null)
			{
				renderMesh = AccessTools.FieldRefAccess<Heightmap, Mesh>("m_renderMesh");
			}
			if (paintMask == null)
			{
				paintMask = AccessTools.FieldRefAccess<Heightmap, Texture2D>("m_paintMask");
			}
			if (!reads.TryGetValue(heightmap, out Read value) || Time.time - value.At > 2f || Time.time < value.At)
			{
				if (reads.Count > 64)
				{
					reads.Clear();
				}
				Mesh mesh = renderMesh(heightmap);
				value = new Read
				{
					Colours = ((mesh != null) ? mesh.colors32 : new Color32[0]),
					At = Time.time
				};
				reads[heightmap] = value;
			}
			int width = heightmap.m_width;
			int num = width + 1;
			if (value.Colours.Length != num * num)
			{
				return 0f;
			}
			Vector3 position = heightmap.transform.position;
			float num2 = Mathf.Clamp(x - (position.x - (float)width * 0.5f), 0f, width);
			float num3 = Mathf.Clamp(z - (position.z - (float)width * 0.5f), 0f, width);
			int num4 = Mathf.Min((int)num2, width - 1);
			int num5 = Mathf.Min((int)num3, width - 1);
			float t = num2 - (float)num4;
			float t2 = num3 - (float)num5;
			Color color = Color.Lerp(Color.Lerp(value.Colours[num5 * num + num4], value.Colours[num5 * num + num4 + 1], t), Color.Lerp(value.Colours[(num5 + 1) * num + num4], value.Colours[(num5 + 1) * num + num4 + 1], t), t2);
			float num6 = Mathf.Max(0f, 1f - Mathf.Max(Mathf.Max(Mathf.Abs(color.r), Mathf.Abs(color.g - 1f)), Mathf.Max(Mathf.Abs(color.b), Mathf.Abs(color.a))));
			if (num6 <= 0f)
			{
				return 0f;
			}
			float num7 = 1f;
			Texture2D texture2D = paintMask(heightmap);
			if (texture2D != null && texture2D.isReadable)
			{
				Color pixelBilinear = texture2D.GetPixelBilinear(num2 / (float)width, num3 / (float)width);
				num7 = 1f - Mathf.Clamp01(pixelBilinear.r + pixelBilinear.g + 10f * pixelBilinear.b);
			}
			float num8 = 0.1f * num6 * num7;
			if (!told && num8 > 0f)
			{
				told = true;
				ImmersiveTrader.Plugin.Log.Check("Quest snow: the game draws the snow " + num8.ToString("F2") + " m over the solid ground at (" + x.ToString("F0") + ", " + z.ToString("F0") + "); the quests' blood, traces and circle are laid on top of it.");
			}
			return num8;
		}
		catch (Exception ex)
		{
			broken = true;
			ImmersiveTrader.Plugin.Log.Check("Quest snow: the height of the drawn snow could not be read (" + ex.GetType().Name + ": " + ex.Message + "); things are laid on the solid ground as before.");
			return 0f;
		}
	}
}
