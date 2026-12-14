// Adapted from More Vanilla Build Prefabs 1.7.3 by Searica.
using System.Collections.Generic;
using System.IO;
using Jotunn.Managers;
using BuildingPieces.Extensions;
using UnityEngine;

namespace BuildingPieces.PrefabManagement
{
	internal static class TextureManager
	{
		internal static class TextureNames
		{
			public const string SkinMap = "_SkinBumpMap";

			public const string BumpMap = "_BumpMap";

			public const string Main = "_MainTex";
		}

		private static readonly HashSet<string> DvergrWoodPieces = new HashSet<string> { "dvergrprops_wood_floor", "dvergrprops_wood_stair" };

		private const string armorStandTextureName = "Planks5c_low";

		private static Texture armorStandTexture;

		private static Material armorStandMaterial;

		private const string bmPortalTextureName = "texture_portal_MainTex.png";

		private const string bmPortalBumpMapName = "texture_portal_n_BumpMap.png";

		private static Texture2D bmPortalTexture;

		private static Texture2D bmPortalBumpMap;

		private const string cleanWoodTextureName = "spiralstair_d";

		private static Texture cleanWoodTexture;

		internal static void ApplyNewDvergrTexture(string name, GameObject gameObject)
		{
			if (DvergrWoodPieces.Contains(name))
			{
				Renderer[] componentsInChildren = gameObject.transform.Find("New").GetComponentsInChildren<Renderer>(includeInactive: true);
				for (int i = 0; i < componentsInChildren.Length; i++)
				{
					componentsInChildren[i].material.mainTexture = GetNewDvergrTexture();
				}
			}
		}

		internal static void ApplyPortalTexturePatch(string prefabName, GameObject prefab)
		{
			if (!(prefabName != "portal") && !GUIManager.IsHeadless())
			{
				MeshRenderer component = prefab.transform.Find("New/model").GetComponent<MeshRenderer>();
				if ((bool)component)
				{
					component.material.mainTexture = GetBlackMarblePortalTexture();
					component.material.SetTexture("_BumpMap", GetBlackMarblePortalBumpMap());
				}
			}
		}

		internal static Material GetCustomArmorStandMaterial()
		{
			try
			{
				if (armorStandMaterial == null)
				{
					Transform transform = PrefabManager.Instance.GetPrefab("Player").transform.Find("Visual").Find("body");
					if ((bool)transform && transform.TryGetComponent<SkinnedMeshRenderer>(out var component))
					{
						Material sharedMaterial = component.sharedMaterial;
						armorStandMaterial = new Material(sharedMaterial)
						{
							name = "CustomArmorStand",
							mainTexture = GetArmorStandTexture(),
							shader = sharedMaterial.shader
						};
					}
				}
			}
			catch
			{
				Log.LogWarning("Failed to create custom armor stand material");
			}
			return armorStandMaterial;
		}

		internal static Texture GetArmorStandTexture()
		{
			if (armorStandTexture == null)
			{
				armorStandTexture = PrefabManager.Cache.GetPrefab<Texture>("Planks5c_low");
				if (armorStandTexture == null)
				{
					Log.LogWarning("Failed to find Planks5c_low");
				}
			}
			return armorStandTexture;
		}

		internal static Texture GetNewDvergrTexture()
		{
			if (cleanWoodTexture == null)
			{
				cleanWoodTexture = PrefabManager.Cache.GetPrefab<Texture>("spiralstair_d");
				if (cleanWoodTexture == null)
				{
					Log.LogWarning("Failed to find spiralstair_d");
				}
			}
			return cleanWoodTexture;
		}

		internal static Texture2D GetBlackMarblePortalTexture()
		{
			if (bmPortalTexture == null)
			{
				bmPortalTexture = LoadTextureFromResources("texture_portal_MainTex.png");
			}
			return bmPortalTexture;
		}

		internal static Texture2D GetBlackMarblePortalBumpMap()
		{
			if (bmPortalBumpMap == null)
			{
				bmPortalBumpMap = LoadTextureFromResources("texture_portal_n_BumpMap.png");
			}
			return bmPortalBumpMap;
		}


		internal static Texture2D LoadTextureFromResources(string fileName)
		{
			using var asset = typeof(TextureManager).Assembly.GetManifestResourceStream("AllInOne.MorePrefabs." + fileName);
			if (asset == null) throw new FileNotFoundException(fileName);
			using var bytes = new MemoryStream();
			asset.CopyTo(bytes);
			var texture = new Texture2D(2, 2);
			return AllInOne.UiImages.LoadImage(texture, bytes.ToArray()) ? texture : null;
		}
	}
}
