using System;
using System.Collections.Generic;
using ImmersiveTrader.Components;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ScrollWorldModel
{
	private static readonly Dictionary<string, Color> PaperColor = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
	{
		["embers"] = new Color(0.58f, 0.17f, 0.15f),
		["frost"] = new Color(0.1f, 0.38f, 0.58f),
		["storm"] = new Color(0.67f, 0.43f, 0.11f),
		["venom"] = new Color(0.19f, 0.4f, 0.16f),
		["spirit"] = new Color(0.4f, 0.15f, 0.5f),
		["lumberjack"] = new Color(0.53f, 0.3f, 0.15f),
		["miner"] = new Color(0.26f, 0.3f, 0.33f),
		["burden"] = new Color(0.59f, 0.36f, 0.19f),
		["vitality"] = new Color(0.55f, 0.15f, 0.19f),
		["endurance"] = new Color(0.28f, 0.45f, 0.15f),
		["focus"] = new Color(0.42f, 0.15f, 0.41f),
		["craftsman"] = new Color(0.16f, 0.3f, 0.43f),
		["wanderer"] = new Color(0.15f, 0.34f, 0.5f),
		["pathfinder"] = new Color(0.27f, 0.45f, 0.15f),
		["hunter"] = new Color(0.62f, 0.18f, 0.18f),
		["rested"] = new Color(0.69f, 0.09f, 0.11f)
	};

	private const float Scale = 1.3f;

	private static Shader? shader;

	private static Material? gold;

	private static Material? wood;

	internal static void Attach(GameObject prefab, string id)
	{
		Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		if ((object)shader == null)
		{
			shader = Shader.Find("Standard") ?? Shader.Find("Sprites/Default");
		}
		if (shader == null)
		{
			Plugin.Log.LogWarning("Scroll world model: shader unavailable; keeping base model.");
			Restore(prefab);
			return;
		}
		Color color = (PaperColor.TryGetValue(id, out var value) ? value : new Color(0.6f, 0.2f, 0.15f));
		Color color2 = GlowColor(color);
		Material material = Mat("ImmersiveTrader_ScrollPaper_" + id, color, 0.15f);
		Emit(material, color2 * 0.45f);
		Material material2 = Mat("ImmersiveTrader_ScrollRoller_" + id, color * 0.72f + new Color(0f, 0f, 0f, 0.28f), 0.25f);
		if ((object)gold == null)
		{
			gold = Mat("ImmersiveTrader_ScrollGold", new Color(0.83f, 0.62f, 0.2f), 0.65f, 0.7f);
		}
		if ((object)wood == null)
		{
			wood = Mat("ImmersiveTrader_ScrollWood", new Color(0.23f, 0.13f, 0.07f), 0.1f);
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_ScrollWorld");
		gameObject.transform.SetParent(prefab.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.045f, 0f);
		gameObject.transform.localScale = Vector3.one * 1.3f;
		Part(gameObject, PrimitiveType.Cube, "ScrollSheet", new Vector3(0f, 0.012f, 0f), Vector3.zero, new Vector3(0.3f, 0.006f, 0.2f), material);
		float[] array = new float[2] { -0.11f, 0.11f };
		foreach (float z in array)
		{
			Part(gameObject, PrimitiveType.Cylinder, "ScrollRoller", new Vector3(0f, 0.035f, z), new Vector3(0f, 0f, 90f), new Vector3(0.07f, 0.17f, 0.07f), material2);
			float[] array2 = new float[2] { -0.105f, 0.105f };
			foreach (float x in array2)
			{
				Part(gameObject, PrimitiveType.Cylinder, "ScrollBand", new Vector3(x, 0.035f, z), new Vector3(0f, 0f, 90f), new Vector3(0.077f, 0.012f, 0.077f), gold);
			}
			array2 = new float[2] { -0.185f, 0.185f };
			foreach (float x2 in array2)
			{
				Part(gameObject, PrimitiveType.Cylinder, "ScrollKnob", new Vector3(x2, 0.035f, z), new Vector3(0f, 0f, 90f), new Vector3(0.05f, 0.018f, 0.05f), wood);
			}
		}
		Material material3 = Mat("ImmersiveTrader_ScrollEmblem_" + id, new Color(0.83f, 0.62f, 0.2f), 0.65f, 0.7f);
		Emit(material3, color2 * 2.5f);
		Part(gameObject, PrimitiveType.Cylinder, "ScrollEmblem", new Vector3(0f, 0.017f, 0f), Vector3.zero, new Vector3(0.075f, 0.002f, 0.075f), material3);
		GameObject gameObject2 = new GameObject("ScrollGlowLight");
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localPosition = new Vector3(0f, 0.25f, 0f);
		Light light = gameObject2.AddComponent<Light>();
		light.type = LightType.Point;
		light.color = color2;
		light.range = 3.2f;
		float b = 0.2126f * color2.r + 0.7152f * color2.g + 0.0722f * color2.b;
		light.intensity = 2.2f * Mathf.Clamp(0.55f / Mathf.Max(0.05f, b), 1f, 2.2f);
		light.shadows = LightShadows.None;
		light.renderMode = LightRenderMode.ForcePixel;
		gameObject2.AddComponent<ScrollGlowPulse>();
		WorldItemPhysics.Setup(prefab, new Vector3(0.42f, 0.09f, 0.3f) * 1.3f, 0.045f, "ImmersiveTrader_ScrollWorld", 0f);
	}

	private static Color GlowColor(Color paper)
	{
		Color.RGBToHSV(paper, out var H, out var S, out var _);
		return Color.HSVToRGB(H, Mathf.Clamp(S, 0.5f, 0.8f), 1f);
	}

	private static void Emit(Material m, Color color)
	{
		if (m.HasProperty("_EmissionColor"))
		{
			m.EnableKeyword("_EMISSION");
			m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
			m.SetColor("_EmissionColor", color);
		}
	}

	private static Material Mat(string name, Color color, float smoothness, float metallic = 0f)
	{
		Material material = new Material(shader)
		{
			name = name,
			color = color
		};
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", smoothness);
		}
		if (material.HasProperty("_Metallic"))
		{
			material.SetFloat("_Metallic", metallic);
		}
		return material;
	}

	private static void Part(GameObject root, PrimitiveType type, string name, Vector3 position, Vector3 euler, Vector3 scale, Material material)
	{
		GameObject gameObject = GameObject.CreatePrimitive(type);
		gameObject.name = name;
		gameObject.transform.SetParent(root.transform, worldPositionStays: false);
		gameObject.transform.localPosition = position;
		gameObject.transform.localRotation = Quaternion.Euler(euler);
		gameObject.transform.localScale = scale;
		Renderer component = gameObject.GetComponent<Renderer>();
		if (component != null)
		{
			component.sharedMaterial = material;
		}
		Collider component2 = gameObject.GetComponent<Collider>();
		if (component2 != null)
		{
			UnityEngine.Object.DestroyImmediate(component2);
		}
	}

	private static void Restore(GameObject prefab)
	{
		Renderer[] componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = true;
		}
	}
}
