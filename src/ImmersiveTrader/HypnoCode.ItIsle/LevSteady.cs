using UnityEngine;

namespace HypnoCode.ItIsle;

internal static class LevSteady
{
	private static readonly int Ripple = Shader.PropertyToID("_RippleDistance");

	private static readonly int Noise = Shader.PropertyToID("_ValueNoise");

	private static readonly int Held = Shader.PropertyToID("_TriplanarLocalPos");

	internal static void Apply(GameObject go)
	{
		if (go == null || MaterialMan.instance == null || go.GetComponent<LevSteadyMark>() != null)
		{
			return;
		}
		go.AddComponent<LevSteadyMark>();
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (material != null && material.shader != null && material.shader.name.Contains("Vegetation"))
				{
					return;
				}
			}
		}
		MaterialMan.instance.SetValue(go, Ripple, 0f);
		MaterialMan.instance.SetValue(go, Noise, 0f);
		MaterialMan.instance.SetValue(go, Held, 1f);
	}
}
