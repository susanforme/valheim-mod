using UnityEngine;

namespace ImmersiveTrader;

internal static class ContractWorldModel
{
	private static Shader? shader;

	private static Material? paper;

	private static Material? paperEnd;

	private static Material? ribbon;

	private static Material? wax;

	private static Material? waxRim;

	internal static void Attach(GameObject prefab, Sprite? parchment)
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
			Plugin.Log.LogWarning("Contract scroll shader unavailable; keeping base model.");
			componentsInChildren = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].enabled = true;
			}
			return;
		}
		if ((object)paper == null)
		{
			paper = Mat("ImmersiveTrader_ContractPaper", new Color(0.86f, 0.75f, 0.53f), 0.1f);
		}
		if ((object)paperEnd == null)
		{
			paperEnd = Mat("ImmersiveTrader_ContractPaperEnd", new Color(0.6f, 0.47f, 0.29f), 0.05f);
		}
		if ((object)ribbon == null)
		{
			ribbon = Mat("ImmersiveTrader_ContractRibbon", new Color(0.52f, 0.07f, 0.06f), 0.35f);
		}
		if ((object)wax == null)
		{
			wax = Mat("ImmersiveTrader_ContractWax", new Color(0.62f, 0.06f, 0.04f), 0.6f);
		}
		if ((object)waxRim == null)
		{
			waxRim = Mat("ImmersiveTrader_ContractWaxRim", new Color(0.4f, 0.03f, 0.02f), 0.5f);
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_ContractScrollWorld");
		gameObject.transform.SetParent(prefab.transform, worldPositionStays: false);
		gameObject.transform.localPosition = new Vector3(0f, 0.055f, 0f);
		Part(gameObject, PrimitiveType.Cylinder, "ContractRoll", Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.11f, 0.23f, 0.11f), paper);
		float[] array = new float[2] { -0.23f, 0.23f };
		foreach (float x in array)
		{
			Part(gameObject, PrimitiveType.Cylinder, "ContractRollEnd", new Vector3(x, 0f, 0f), new Vector3(0f, 0f, 90f), new Vector3(0.0935f, 0.004f, 0.0935f), paperEnd);
		}
		Part(gameObject, PrimitiveType.Cube, "ContractFlap", new Vector3(0f, -0.051f, 0.1f), new Vector3(-6f, 0f, 0f), new Vector3(0.4416f, 0.004f, 0.1f), paper);
		Part(gameObject, PrimitiveType.Cylinder, "ContractRibbon", Vector3.zero, new Vector3(0f, 0f, 90f), new Vector3(0.11659999f, 0.022f, 0.11659999f), ribbon);
		Part(gameObject, PrimitiveType.Cube, "ContractRibbonTailA", new Vector3(-0.025f, -0.049f, -0.105000004f), new Vector3(0f, 18f, 0f), new Vector3(0.028f, 0.004f, 0.11f), ribbon);
		Part(gameObject, PrimitiveType.Cube, "ContractRibbonTailB", new Vector3(0.028f, -0.049f, -0.1f), new Vector3(0f, -14f, 0f), new Vector3(0.028f, 0.004f, 0.1f), ribbon);
		Part(gameObject, PrimitiveType.Cylinder, "ContractSealRim", new Vector3(0f, 0.061f, 0f), Vector3.zero, new Vector3(0.062f, 0.006f, 0.062f), waxRim);
		Part(gameObject, PrimitiveType.Cylinder, "ContractSeal", new Vector3(0f, 0.066f, 0f), Vector3.zero, new Vector3(0.048f, 0.005f, 0.048f), wax);
		Part(gameObject, PrimitiveType.Sphere, "ContractSealDrop", new Vector3(0.028f, 0.059f, 0.022f), Vector3.zero, new Vector3(0.018f, 0.008f, 0.018f), wax);
		WorldItemPhysics.Setup(prefab, new Vector3(0.48000002f, 0.13f, 0.31f), 0f, "ImmersiveTrader_ContractScrollWorld", -0.055f);
	}

	private static Material Mat(string name, Color color, float smoothness)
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
			material.SetFloat("_Metallic", 0f);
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
}
