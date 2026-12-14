using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class HdTextures
{
	internal const string ClutterFolder = "assets/gameobject/hd/";

	internal const string RockFolder = "assets/gameobject/hd/rocks/";

	private static readonly Dictionary<(string Material, string Property), string> Overrides = new Dictionary<(string, string), string> {
	{
		("rockformation1", "_BumpMap"),
		"rocks_3_4_normal"
	} };

	private static readonly Dictionary<Material, Material> HdByVanilla = new Dictionary<Material, Material>();

	private static readonly Dictionary<Material, Material> VanillaByHd = new Dictionary<Material, Material>();

	internal static Material Get(Material vanilla, string folder)
	{
		if (vanilla == null || LandscapeTools.dirtyhoe == null || VanillaByHd.ContainsKey(vanilla))
		{
			return vanilla;
		}
		if (HdByVanilla.TryGetValue(vanilla, out var value))
		{
			if (!(value != null))
			{
				return vanilla;
			}
			return value;
		}
		Material material = null;
		string[] texturePropertyNames = vanilla.GetTexturePropertyNames();
		foreach (string text in texturePropertyNames)
		{
			Texture texture = vanilla.GetTexture(text);
			if (texture == null)
			{
				continue;
			}
			string value2;
			string text2 = (Overrides.TryGetValue((vanilla.name, text), out value2) ? value2 : texture.name.ToLowerInvariant());
			Texture2D texture2D = LandscapeTools.dirtyhoe.LoadAsset<Texture2D>(folder + text2 + ".png");
			if (!(texture2D == null))
			{
				if (material == null)
				{
					material = new Material(vanilla)
					{
						name = vanilla.name + " (HD)"
					};
				}
				material.SetTexture(text, texture2D);
			}
		}
		HdByVanilla[vanilla] = material;
		if (material != null)
		{
			VanillaByHd[material] = vanilla;
		}
		if (!(material != null))
		{
			return vanilla;
		}
		return material;
	}

	internal static Material Vanilla(Material material)
	{
		if (!(material != null) || !VanillaByHd.TryGetValue(material, out var value))
		{
			return material;
		}
		return value;
	}

	internal static void Apply(GameObject root, bool hd, string folder)
	{
		Renderer[] componentsInChildren = root.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			bool flag = false;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				Material material = Vanilla(sharedMaterials[j]);
				Material material2 = (hd ? Get(material, folder) : material);
				if (material2 != sharedMaterials[j])
				{
					sharedMaterials[j] = material2;
					flag = true;
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials;
			}
		}
	}
}
