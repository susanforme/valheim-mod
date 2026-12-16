using UnityEngine;

namespace ImmersiveTrader;

internal static class ShellWorldModel
{
	private static Shader? shader;

	internal static void Attach(GameObject prefab, ShellItems.Tier tier)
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
			Plugin.Log.LogWarning("Shell world model: shader unavailable; keeping base model.");
			Restore(prefab);
			return;
		}
		(Color, Color, float) tuple = tier switch
		{
			ShellItems.Tier.Reef => (new Color(0.8f, 0.68f, 0.5f), new Color(0.72f, 0.44f, 0.42f), 0.25f),
			ShellItems.Tier.Deep => (new Color(0.24f, 0.23f, 0.36f), new Color(0.3f, 0.27f, 0.42f), 0.55f),
			_ => (new Color(0.94f, 0.85f, 0.82f), new Color(0.88f, 0.72f, 0.7f), 0.5f),
		};
		Color item = tuple.Item1;
		Color item2 = tuple.Item2;
		float item3 = tuple.Item3;
		Material material = Mat("ImmersiveTrader_ShellBody_" + tier, item, item3);
		Material material2 = Mat("ImmersiveTrader_ShellOpening_" + tier, item2, item3 + 0.1f);
		GameObject gameObject = new GameObject("ImmersiveTrader_ShellWorld");
		gameObject.transform.SetParent(prefab.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.045f, 0f);
		gameObject.transform.localScale = Vector3.one * 1.15f;
		Part(gameObject, PrimitiveType.Sphere, "ShellBody", new Vector3(0f, 0.05f, 0f), new Vector3(0f, 20f, 0f), new Vector3(0.28f, 0.14f, 0.2f), material);
		Part(gameObject, PrimitiveType.Sphere, "ShellLip", new Vector3(0.12f, 0.04f, 0.02f), new Vector3(0f, 20f, 10f), new Vector3(0.2f, 0.1f, 0.16f), material);
		Part(gameObject, PrimitiveType.Sphere, "ShellSpire1", new Vector3(-0.14f, 0.07f, -0.05f), Vector3.zero, new Vector3(0.11f, 0.09f, 0.1f), material);
		Part(gameObject, PrimitiveType.Sphere, "ShellSpire2", new Vector3(-0.19f, 0.1f, -0.08f), Vector3.zero, new Vector3(0.075f, 0.065f, 0.065f), material);
		Part(gameObject, PrimitiveType.Sphere, "ShellSpire3", new Vector3(-0.225f, 0.125f, -0.105f), Vector3.zero, new Vector3(0.045f, 0.04f, 0.04f), material);
		Part(gameObject, PrimitiveType.Sphere, "ShellOpening", new Vector3(0.03f, 0.025f, 0.085f), new Vector3(80f, 0f, 0f), new Vector3(0.17f, 0.02f, 0.1f), material2);
		switch (tier)
		{
		case ShellItems.Tier.Reef:
		{
			Material material5 = Mat("ImmersiveTrader_ShellAlgae", new Color(0.3f, 0.48f, 0.2f), 0.1f);
			Part(gameObject, PrimitiveType.Sphere, "ShellAlgae1", new Vector3(0.08f, 0.11f, 0.05f), Vector3.zero, new Vector3(0.045f, 0.03f, 0.04f), material5);
			Part(gameObject, PrimitiveType.Sphere, "ShellAlgae2", new Vector3(-0.02f, 0.1f, -0.08f), Vector3.zero, new Vector3(0.035f, 0.025f, 0.03f), material5);
			Material material6 = Mat("ImmersiveTrader_ShellBarnacle", new Color(0.72f, 0.7f, 0.6f), 0.1f);
			Part(gameObject, PrimitiveType.Sphere, "ShellBarnacle", new Vector3(0.15f, 0.08f, -0.02f), Vector3.zero, new Vector3(0.03f, 0.025f, 0.03f), material6);
			break;
		}
		case ShellItems.Tier.Deep:
		{
			Color color = new Color(0.55f, 0.92f, 1f);
			Material material4 = Mat("ImmersiveTrader_ShellGlow", color, 0.6f);
			Emit(material4, color * 1.8f);
			Part(gameObject, PrimitiveType.Sphere, "ShellGlow1", new Vector3(0.1f, 0.09f, 0.04f), Vector3.zero, new Vector3(0.018f, 0.018f, 0.018f), material4);
			Part(gameObject, PrimitiveType.Sphere, "ShellGlow2", new Vector3(-0.03f, 0.1f, -0.06f), Vector3.zero, new Vector3(0.015f, 0.015f, 0.015f), material4);
			Part(gameObject, PrimitiveType.Sphere, "ShellGlow3", new Vector3(0.16f, 0.06f, -0.01f), Vector3.zero, new Vector3(0.015f, 0.015f, 0.015f), material4);
			GameObject gameObject2 = new GameObject("ShellGlowLight");
			gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
			gameObject2.transform.localPosition = new Vector3(0.08f, 0.15f, 0f);
			Light light = gameObject2.AddComponent<Light>();
			light.type = LightType.Point;
			light.color = color;
			light.range = 2.4f;
			light.intensity = 1.4f;
			light.shadows = LightShadows.None;
			light.renderMode = LightRenderMode.ForcePixel;
			break;
		}
		default:
		{
			Material material3 = Mat("ImmersiveTrader_ShellPearl", new Color(0.97f, 0.96f, 0.94f), 0.85f);
			Emit(material3, new Color(0.6f, 0.6f, 0.58f));
			Part(gameObject, PrimitiveType.Sphere, "ShellPearl", new Vector3(0.03f, 0.045f, 0.1f), Vector3.zero, new Vector3(0.05f, 0.05f, 0.05f), material3);
			break;
		}
		}
		WorldItemPhysics.Setup(prefab, new Vector3(0.55f, 0.3f, 0.45f), 0.05f, "ImmersiveTrader_ShellWorld", 0f);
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
			Object.DestroyImmediate(component2);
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
