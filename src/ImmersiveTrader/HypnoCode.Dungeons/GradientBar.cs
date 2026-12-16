using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace HypnoCode.Dungeons;

public sealed class GradientBar : BaseMeshEffect
{
	internal Color[] Colours;

	internal GuiBar Bar;

	internal float Pulse = 1f;

	private const int Slices = 24;

	private static readonly FieldInfo widthField = AccessTools.Field(typeof(GuiBar), "m_width");

	private readonly List<UIVertex> stream = new List<UIVertex>();

	private void LateUpdate()
	{
		if (graphic != null)
		{
			graphic.SetVerticesDirty();
		}
	}

	public override void ModifyMesh(VertexHelper vh)
	{
		if (!IsActive() || Colours == null || Colours.Length < 2 || vh.currentVertCount < 4)
		{
			return;
		}
		vh.GetUIVertexStream(stream);
		if (stream.Count < 6)
		{
			return;
		}
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		float a = 0f;
		float b = 1f;
		float y = 0f;
		float y2 = 1f;
		foreach (UIVertex item in stream)
		{
			if (item.position.x < num)
			{
				num = item.position.x;
				a = item.uv0.x;
			}
			if (item.position.x > num2)
			{
				num2 = item.position.x;
				b = item.uv0.x;
			}
			if (item.position.y < num3)
			{
				num3 = item.position.y;
				y = item.uv0.y;
			}
			if (item.position.y > num4)
			{
				num4 = item.position.y;
				y2 = item.uv0.y;
			}
		}
		if (!(num2 - num < 0.01f))
		{
			RectTransform rectTransform = (RectTransform)transform;
			float num5 = ((Bar != null && widthField != null) ? ((float)widthField.GetValue(Bar)) : rectTransform.rect.width);
			if (num5 < 1f)
			{
				num5 = rectTransform.rect.width;
			}
			float num6 = ((rectTransform.pivot.x < 0.5f) ? rectTransform.rect.xMin : (rectTransform.rect.xMax - num5));
			UIVertex v = stream[0];
			vh.Clear();
			for (int i = 0; i <= 24; i++)
			{
				float t = (float)i / 24f;
				float num7 = Mathf.Lerp(num, num2, t);
				v.color = Difficulty.Along(Colours, (num7 - num6) / num5, Pulse);
				v.position = new Vector3(num7, num3, v.position.z);
				v.uv0 = new Vector4(Mathf.Lerp(a, b, t), y, 0f, 0f);
				vh.AddVert(v);
				v.position = new Vector3(num7, num4, v.position.z);
				v.uv0 = new Vector4(Mathf.Lerp(a, b, t), y2, 0f, 0f);
				vh.AddVert(v);
			}
			for (int j = 0; j < 24; j++)
			{
				int num8 = j * 2;
				vh.AddTriangle(num8, num8 + 1, num8 + 3);
				vh.AddTriangle(num8, num8 + 3, num8 + 2);
			}
		}
	}
}
