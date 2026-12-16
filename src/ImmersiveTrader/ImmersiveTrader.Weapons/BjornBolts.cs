using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Weapons;

internal sealed class BjornBolts : MonoBehaviour
{
	private readonly List<LineRenderer> lines = new List<LineRenderer>();

	private readonly List<Vector3> dirs = new List<Vector3>();

	private readonly List<float> lengths = new List<float>();

	private Material material;

	private Vector3 origin;

	private float born;

	private float nextShape;

	private const float Life = 0.35f;

	private void Start()
	{
		try
		{
			origin = transform.position + Vector3.up * 0.4f;
			material = new Material(Shader.Find("Sprites/Default"))
			{
				name = "TD storm bolts"
			};
			for (int i = 0; i < 9; i++)
			{
				float y = ((float)i + UnityEngine.Random.value * 0.6f) * 40f;
				Vector3 normalized = (Quaternion.Euler(0f, y, 0f) * Vector3.forward + Vector3.up * UnityEngine.Random.Range(-0.05f, 0.7f)).normalized;
				GameObject gameObject = new GameObject("TD storm bolt");
				gameObject.transform.SetParent(transform, worldPositionStays: false);
				LineRenderer lineRenderer = gameObject.AddComponent<LineRenderer>();
				lineRenderer.useWorldSpace = true;
				lineRenderer.positionCount = 10;
				lineRenderer.numCapVertices = 2;
				lineRenderer.numCornerVertices = 2;
				lineRenderer.alignment = LineAlignment.View;
				lineRenderer.sharedMaterial = material;
				lineRenderer.widthMultiplier = 0.16f;
				Gradient gradient = new Gradient();
				gradient.SetKeys(new GradientColorKey[2]
				{
					new GradientColorKey(new Color(1f, 1f, 1f), 0f),
					new GradientColorKey(new Color(0.45f, 0.7f, 1f), 1f)
				}, new GradientAlphaKey[3]
				{
					new GradientAlphaKey(1f, 0f),
					new GradientAlphaKey(0.9f, 0.6f),
					new GradientAlphaKey(0f, 1f)
				});
				lineRenderer.colorGradient = gradient;
				lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
				lineRenderer.receiveShadows = false;
				lines.Add(lineRenderer);
				dirs.Add(normalized);
				lengths.Add(UnityEngine.Random.Range(3f, 5.5f));
			}
			born = Time.time;
			Shape();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Storm bolts: " + ex.Message);
			enabled = false;
		}
	}

	private void Shape()
	{
		for (int i = 0; i < lines.Count; i++)
		{
			Vector3 vector = dirs[i];
			float num = lengths[i];
			Vector3 vector2 = Vector3.Cross(vector, Vector3.up);
			if (vector2.sqrMagnitude < 0.0001f)
			{
				vector2 = Vector3.right;
			}
			vector2.Normalize();
			Vector3 vector3 = Vector3.Cross(vector, vector2);
			int positionCount = lines[i].positionCount;
			for (int j = 0; j < positionCount; j++)
			{
				float num2 = (float)j / (float)(positionCount - 1);
				Vector3 vector4 = (vector2 * UnityEngine.Random.Range(-1f, 1f) + vector3 * UnityEngine.Random.Range(-1f, 1f)) * (0.32f * Mathf.Sin(MathF.PI * Mathf.Min(1f, num2 * 1.15f)));
				lines[i].SetPosition(j, origin + vector * (num * num2) + vector4);
			}
		}
	}

	private void Update()
	{
		if (lines.Count == 0)
		{
			return;
		}
		float num = Time.time - born;
		if (num > 0.35f)
		{
			foreach (LineRenderer line in lines)
			{
				if (line != null)
				{
					UnityEngine.Object.Destroy(line.gameObject);
				}
			}
			lines.Clear();
			if (material != null)
			{
				UnityEngine.Object.Destroy(material);
			}
			UnityEngine.Object.Destroy(this);
			return;
		}
		if (Time.time >= nextShape)
		{
			Shape();
			nextShape = Time.time + 0.04f;
		}
		float num2 = 1f - num / 0.35f;
		foreach (LineRenderer line2 in lines)
		{
			if (line2 != null)
			{
				line2.widthMultiplier = 0.16f * (0.3f + 0.7f * num2);
			}
		}
	}
}
