using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EpicLoot;

public abstract class UniqueCellEffect : MaskableGraphic
{
	protected struct Sample
	{
		public Vector2 Point;

		public Vector2 Inward;

		public float P;
	}

	protected const float RimWidth = 2f;

	protected const float RimRadius = 5f;

	private const int SamplesPerEdge = 12;

	private const int SamplesPerCorner = 5;

	protected static readonly List<Sample> Samples = new List<Sample>();

	private Color _tint = Color.white;

	public Color Tint
	{
		get
		{
			return _tint;
		}
		set
		{
			if (!(_tint == value))
			{
				_tint = value;
				SetVerticesDirty();
			}
		}
	}

	public static T Create<T>(Transform parent, string name, float size) where T : UniqueCellEffect
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(T));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		Vector2 anchorMin = (rectTransform.anchorMax = new Vector2(0.5f, 0.5f));
		rectTransform.anchorMin = anchorMin;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.anchoredPosition = Vector2.zero;
		rectTransform.sizeDelta = new Vector2(size, size);
		T component = gameObject.GetComponent<T>();
		component.raycastTarget = false;
		return component;
	}

	private void Update()
	{
		SetVerticesDirty();
	}

	protected static void BuildRoundedRect(float halfWidth, float halfHeight, float radius)
	{
		Samples.Clear();
		radius = Mathf.Min(radius, halfWidth, halfHeight);
		float num = 2f * (halfWidth - radius);
		float num2 = 2f * (halfHeight - radius);
		float num3 = UnityEngine.Mathf.PI / 2f * radius;
		float num4 = 2f * num + 2f * num2 + 4f * num3;
		float num5 = 0f;
		Vector2[] array = new Vector2[4]
		{
			new Vector2(halfWidth - radius, halfHeight - radius),
			new Vector2(halfWidth - radius, 0f - (halfHeight - radius)),
			new Vector2(0f - (halfWidth - radius), 0f - (halfHeight - radius)),
			new Vector2(0f - (halfWidth - radius), halfHeight - radius)
		};
		Vector2[] array2 = new Vector2[4]
		{
			new Vector2(0f - (halfWidth - radius), halfHeight),
			new Vector2(halfWidth, halfHeight - radius),
			new Vector2(halfWidth - radius, 0f - halfHeight),
			new Vector2(0f - halfWidth, 0f - (halfHeight - radius))
		};
		Vector2[] array3 = new Vector2[4]
		{
			Vector2.right,
			Vector2.down,
			Vector2.left,
			Vector2.up
		};
		Vector2[] array4 = new Vector2[4]
		{
			Vector2.down,
			Vector2.left,
			Vector2.up,
			Vector2.right
		};
		float[] array5 = new float[4] { num, num2, num, num2 };
		for (int i = 0; i < 4; i++)
		{
			for (int j = 0; j < 12; j++)
			{
				float num6 = (float)j / 12f;
				Samples.Add(new Sample
				{
					Point = array2[i] + array3[i] * (array5[i] * num6),
					Inward = array4[i],
					P = (num5 + array5[i] * num6) / num4
				});
			}
			num5 += array5[i];
			float num7 = Mathf.Atan2(0f - array4[i].y, 0f - array4[i].x);
			for (int k = 0; k < 5; k++)
			{
				float num8 = (float)k / 5f;
				float f = num7 - UnityEngine.Mathf.PI / 2f * num8;
				Vector2 vector = new Vector2(Mathf.Cos(f), Mathf.Sin(f));
				Samples.Add(new Sample
				{
					Point = array[i] + vector * radius,
					Inward = -vector,
					P = (num5 + num3 * num8) / num4
				});
			}
			num5 += num3;
		}
	}

	protected static void AddRingTriangles(VertexHelper vh, int ringVerts)
	{
		int count = Samples.Count;
		for (int i = 0; i < count; i++)
		{
			int num = i * ringVerts;
			int num2 = (i + 1) % count * ringVerts;
			for (int j = 0; j < ringVerts - 1; j++)
			{
				vh.AddTriangle(num + j, num2 + j, num2 + j + 1);
				vh.AddTriangle(num + j, num2 + j + 1, num + j + 1);
			}
		}
	}
}
