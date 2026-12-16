using System;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class RoughGroundLeveling : MonoBehaviour
{
	public float Radius = 12f;

	public float MaxDelta = 6f;

	private void Awake()
	{
		if (WorldGenerator.instance == null)
		{
			return;
		}
		float num = Roughness(transform.position, Radius);
		if (!(num <= MaxDelta))
		{
			GameObject gameObject = new GameObject("ImmersiveTrader_RoughGroundPad");
			gameObject.SetActive(value: false);
			gameObject.transform.SetParent(transform, worldPositionStays: false);
			TerrainModifier terrainModifier = gameObject.AddComponent<TerrainModifier>();
			terrainModifier.m_sortOrder = -10;
			terrainModifier.m_level = true;
			terrainModifier.m_levelRadius = Radius + 2f;
			terrainModifier.m_square = false;
			CampSlopes componentInParent = GetComponentInParent<CampSlopes>();
			terrainModifier.m_smooth = componentInParent == null;
			terrainModifier.m_smoothRadius = Radius + 2f + Mathf.Max(14f, Radius * 0.6f);
			terrainModifier.m_paintCleared = false;
			gameObject.SetActive(value: true);
			if (componentInParent != null)
			{
				componentInParent.Add(transform.localPosition, terrainModifier.m_levelRadius);
			}
			Plugin.Log.LogDebug($"Rough ground under {name} ({num:0.#} m over {Radius:0} m): levelled.");
		}
	}

	internal static float Roughness(Vector3 centre, float radius)
	{
		WorldGenerator instance = WorldGenerator.instance;
		float num = instance.GetHeight(centre.x, centre.z);
		float num2 = num;
		for (int i = 1; i <= 2; i++)
		{
			for (int j = 0; j < 8; j++)
			{
				double num3 = ((double)j + (double)i * 0.5) * Math.PI / 4.0;
				float num4 = radius * (float)i * 0.5f;
				float height = instance.GetHeight(centre.x + (float)Math.Cos(num3) * num4, centre.z + (float)Math.Sin(num3) * num4);
				num = Mathf.Min(num, height);
				num2 = Mathf.Max(num2, height);
			}
		}
		return num2 - num;
	}
}
