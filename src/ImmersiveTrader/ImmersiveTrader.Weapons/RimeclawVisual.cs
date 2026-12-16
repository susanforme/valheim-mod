using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Weapons;

internal static class RimeclawVisual
{
	internal static Sprite Apply(GameObject prefab)
	{
		Transform transform = prefab.transform.Find("attach_skin");
		if (!transform || !transform.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true))
		{
			throw new InvalidOperationException("The original Bjorn gloves are missing.");
		}
		Texture2D value = LoadTexture("RimeclawPaws.bjorn.png", "Rimeclaw Bjorn fur and ice", mipmaps: true);
		Dictionary<Material, Material> dictionary = new Dictionary<Material, Material>();
		Transform transform2 = prefab.transform.Find("attach");
		List<Renderer> list = new List<Renderer>(transform.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true));
		if ((bool)transform2)
		{
			list.AddRange(transform2.GetComponentsInChildren<MeshRenderer>(includeInactive: true));
		}
		foreach (Renderer item in list)
		{
			Material[] sharedMaterials = item.sharedMaterials;
			for (int i = 0; i < sharedMaterials.Length; i++)
			{
				Material material = sharedMaterials[i];
				if (!material || !material.HasProperty("_MainTex"))
				{
					continue;
				}
				if (!dictionary.TryGetValue(material, out var value2))
				{
					value2 = new Material(material)
					{
						name = "Rimeclaw " + material.name
					};
					value2.SetTexture("_MainTex", value);
					if (value2.HasProperty("_Color"))
					{
						value2.SetColor("_Color", Color.white);
					}
					dictionary.Add(material, value2);
				}
				sharedMaterials[i] = value2;
			}
			item.sharedMaterials = sharedMaterials;
		}
		if (dictionary.Count == 0 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
		{
			throw new InvalidOperationException("Bjorn's glove material was not found.");
		}
		Texture2D texture2D = LoadTexture("RimeclawPaws.icon.png", "Rimeclaw Paws inventory", mipmaps: false);
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Texture2D LoadTexture(string file, string name, bool mipmaps)
	{
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps)
		{
			name = name,
			wrapMode = TextureWrapMode.Clamp,
			filterMode = ((!mipmaps) ? FilterMode.Bilinear : FilterMode.Trilinear)
		};
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Armor.assets." + file) ?? throw new FileNotFoundException("Missing Rimeclaw asset", file);
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		if (!texture2D.LoadImage(memoryStream.ToArray(), markNonReadable: false))
		{
			throw new InvalidDataException("Rimeclaw texture could not be decoded: " + file);
		}
		return texture2D;
	}
}
