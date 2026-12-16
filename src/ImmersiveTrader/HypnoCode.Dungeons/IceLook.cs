using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class IceLook
{
	private static readonly Dictionary<Material, Material> copies = new Dictionary<Material, Material>();

	private static readonly Color Ice = new Color(0.66f, 0.84f, 1f, 1f);

	internal static void Tint(GameObject go)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			if (renderer is ParticleSystemRenderer)
			{
				continue;
			}
			Material[] sharedMaterials = renderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = sharedMaterials[j];
				if (material == null)
				{
					continue;
				}
				if (!copies.TryGetValue(material, out var value) || value == null)
				{
					value = new Material(material);
					if (value.HasProperty("_Color"))
					{
						value.SetColor("_Color", Color.Lerp(value.GetColor("_Color"), Ice, 0.72f));
					}
					if (value.HasProperty("_Glossiness"))
					{
						value.SetFloat("_Glossiness", Mathf.Max(value.GetFloat("_Glossiness"), 0.7f));
					}
					copies[material] = value;
				}
				sharedMaterials[j] = value;
			}
			renderer.sharedMaterials = sharedMaterials;
		}
	}
}
