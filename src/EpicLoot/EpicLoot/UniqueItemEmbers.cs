using System;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public class UniqueItemEmbers : UniqueCellEffect
{
	private const int MoteCount = 14;

	private const float Margin = 5f;

	private const float MinLife = 2.2f;

	private const float MaxLife = 3.8f;

	private const float MinSize = 1.3f;

	private const float MaxSize = 2.8f;

	private const float Sway = 3f;

	private const float Rise = 0.55f;

	private const float Brightness = 0.35f;

	private const float Alpha = 0.9f;

	protected override void OnPopulateMesh(VertexHelper vh)
	{
		vh.Clear();
		Rect pixelAdjustedRect = GetPixelAdjustedRect();
		float num = pixelAdjustedRect.width * 0.5f;
		float num2 = pixelAdjustedRect.height * 0.5f;
		Vector2 center = pixelAdjustedRect.center;
		float unscaledTime = Time.unscaledTime;
		Color color = Color.Lerp(Tint, Color.white, 0.35f);
		Color color2 = color;
		color2.a = 0f;
		for (int i = 0; i < 14; i++)
		{
			float num3 = Mathf.Lerp(2.2f, 3.8f, Rand(i, 1));
			float num4 = unscaledTime + Rand(i, 2) * num3;
			int num5 = Mathf.FloorToInt(num4 / num3);
			float num6 = num4 / num3 - (float)num5;
			float x = Mathf.Lerp(0f - num + 5f, num - 5f, Rand(i, 3 + num5 * 7)) + 3f * Mathf.Sin(num6 * 2f * UnityEngine.Mathf.PI * (0.6f + Rand(i, 4)) + Rand(i, 5) * 6f);
			float num7 = pixelAdjustedRect.height * 0.55f;
			float y = 0f - num2 + 5f + Rand(i, 6 + num5 * 7) * (pixelAdjustedRect.height - 10f - num7) + num6 * num7;
			float num8 = Mathf.Sin(num6 * UnityEngine.Mathf.PI);
			float num9 = Mathf.Lerp(1.3f, 2.8f, Rand(i, 7)) * (1f - 0.3f * num6);
			color.a = Tint.a * 0.9f * num8;
			Vector2 vector = center + new Vector2(x, y);
			int currentVertCount = vh.currentVertCount;
			vh.AddVert(vector, color, Vector2.zero);
			vh.AddVert(vector + new Vector2(0f, num9), color2, Vector2.zero);
			vh.AddVert(vector + new Vector2(num9, 0f), color2, Vector2.zero);
			vh.AddVert(vector + new Vector2(0f, 0f - num9), color2, Vector2.zero);
			vh.AddVert(vector + new Vector2(0f - num9, 0f), color2, Vector2.zero);
			vh.AddTriangle(currentVertCount, currentVertCount + 1, currentVertCount + 2);
			vh.AddTriangle(currentVertCount, currentVertCount + 2, currentVertCount + 3);
			vh.AddTriangle(currentVertCount, currentVertCount + 3, currentVertCount + 4);
			vh.AddTriangle(currentVertCount, currentVertCount + 4, currentVertCount + 1);
		}
	}

	private static float Rand(int mote, int salt)
	{
		int num = (mote * 73856093) ^ (salt * 19349663) ^ -1640531527;
		int num2 = (num ^ (num >>> 13)) * 1540483477;
		return (float)(uint)((num2 ^ (num2 >>> 15)) & 0xFFFFFF) / 16777216f;
	}
}
