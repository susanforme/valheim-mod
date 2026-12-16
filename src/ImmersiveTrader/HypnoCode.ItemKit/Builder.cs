using System;
using System.Collections.Generic;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.ItemKit;

internal static class Builder
{
	private static readonly Dictionary<string, string> DefaultBase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "helmet", "HelmetRoot" },
		{ "chest", "ArmorRootChest" },
		{ "legs", "ArmorRootLegs" }
	};

	private static readonly string[] Cleared = new string[8] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap", "_SkinBumpMap", "_ChestTex", "_ChestBumpMap", "_LegsTex", "_LegsBumpMap" };

	internal static bool Build(ItemDef def, ItemFile file)
	{
		try
		{
			string text = (def.Kind ?? "clone").ToLowerInvariant();
			string text2;
			if (string.IsNullOrEmpty(def.Base))
			{
				text2 = (DefaultBase.ContainsKey(text) ? DefaultBase[text] : null);
			}
			else
			{
				text2 = def.Base;
			}
			if (text2 == null)
			{
				return Fail(def, "a clone needs a Base item");
			}
			GameObject prefab = PrefabManager.Instance.GetPrefab(text2);
			ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
			if (itemDrop == null)
			{
				return Fail(def, "the base item " + text2 + " is not in the game");
			}
			Skinned.Data data = null;
			Skinned.Data data2 = null;
			Skinned.Data data3 = null;
			Mesh mesh = null;
			switch (text)
			{
			case "chest":
			case "legs":
				if (def.Model == null || string.IsNullOrEmpty(def.Model.File))
				{
					return Fail(def, "no model");
				}
				if (!Skinned.Body())
				{
					return Fail(def, "the Player prefab has no body renderer to take the bones from");
				}
				data = Skinned.Read(def.Model.File + ".arm");
				if (data == null)
				{
					return Fail(def, "the model " + def.Model.File + ".arm is not in the mod");
				}
				if (!string.IsNullOrEmpty(def.Model.DisplayFile))
				{
					data3 = Skinned.Read(def.Model.DisplayFile + ".arm");
					if (data3 == null)
					{
						Kit.Warn(def.Id + ": the model " + def.Model.DisplayFile + ".arm (the garment shown on the ground) is not in the mod: the worn garment is used.");
					}
				}
				if (!string.IsNullOrEmpty(def.Model.FemaleFile))
				{
					data2 = Skinned.Read(def.Model.FemaleFile + ".arm");
					if (data2 == null)
					{
						Kit.Warn(def.Id + ": the model " + def.Model.FemaleFile + ".arm (the woman's body) is not in the mod: the man's garment is used for both.");
					}
				}
				break;
			case "helmet":
				if (def.Model == null || string.IsNullOrEmpty(def.Model.File))
				{
					return Fail(def, "no model");
				}
				mesh = Rigid.Read(def.Model.File + ".mesh.gz");
				if (mesh == null)
				{
					return Fail(def, "the model " + def.Model.File + ".mesh.gz is not in the mod");
				}
				break;
			default:
				if (text != "clone")
				{
					return Fail(def, "unknown kind " + def.Kind + " (helmet, chest, legs, clone)");
				}
				break;
			}
			GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(def.Id, prefab);
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			component.m_itemData = itemDrop.m_itemData.Clone();
			ItemDrop.ItemData.SharedData sharedData = Stats.Copy(itemDrop.m_itemData.m_shared);
			sharedData.m_name = Kit.Translate(string.IsNullOrEmpty(def.Name) ? def.Id : def.Name);
			sharedData.m_description = Kit.Translate(def.Description ?? "");
			Stats.Apply(sharedData, def.Stats);
			Sprite sprite = Textures.Icon(def.Icon);
			if (sprite != null)
			{
				sharedData.m_icons = new Sprite[1] { sprite };
			}
			if (text == "chest" || text == "legs")
			{
				sharedData.m_armorMaterial = null;
			}
			if (def.Equip != null)
			{
				sharedData.m_equipStatusEffect = Effects.Get("SE_" + def.Id, def.Equip, sprite);
			}
			if (!string.IsNullOrEmpty(def.Set))
			{
				Kit.JoinSet(sharedData, def.Set, file);
			}
			component.m_itemData.m_shared = sharedData;
			component.m_itemData.m_dropPrefab = gameObject;
			switch (text)
			{
			case "helmet":
				if (!Helmet(gameObject, def, mesh))
				{
					return false;
				}
				break;
			case "chest":
			case "legs":
				if (!Garment(gameObject, def, data, data2, data3, text2))
				{
					return false;
				}
				break;
			}
			foreach (string extra in def.Extras)
			{
				if (Kit.Extras.TryGetValue(extra, out var value))
				{
					value(gameObject, def);
				}
				else
				{
					Kit.Warn(def.Id + ": no extra called " + extra);
				}
			}
			if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
			{
				return Fail(def, "Jotunn rejected it");
			}
			if (def.Recipe != null && def.Recipe.Enabled && def.Recipe.Items.Count > 0)
			{
				AddRecipe(def);
			}
			Kit.Info(def.Id + " (" + text + ") is registered" + ((data != null) ? (": " + data.Pos.Length + " vertices, " + data.Tris.Length / 3 + " triangles on the " + Skinned.BoneCount + " bones of the body") : ((mesh != null) ? (": " + mesh.vertexCount + " vertices") : "")) + ".");
			return true;
		}
		catch (Exception ex)
		{
			Kit.Log.LogError(Kit.Name + " " + def.Id + " failed: " + ex);
			return false;
		}
	}

	private static bool Fail(ItemDef def, string why)
	{
		Kit.Warn(def.Id + " is not made: " + why + ".");
		return false;
	}

	private static bool Helmet(GameObject obj, ItemDef def, Mesh mesh)
	{
		Transform transform = obj.transform.Find("attach");
		MeshFilter meshFilter = ((transform != null) ? transform.GetComponentInChildren<MeshFilter>(includeInactive: true) : null);
		MeshRenderer meshRenderer = ((meshFilter != null) ? meshFilter.GetComponent<MeshRenderer>() : null);
		if (transform == null || meshFilter == null || meshRenderer == null)
		{
			Kit.Warn(def.Id + ": the base item has no attach model to replace, it keeps its look.");
			return true;
		}
		Transform transform2 = meshFilter.transform;
		while (transform2 != null && transform2 != obj.transform)
		{
			transform2.localPosition = Vector3.zero;
			transform2.localRotation = Quaternion.identity;
			transform2.localScale = Vector3.one;
			transform2 = transform2.parent;
		}
		meshFilter.sharedMesh = mesh;
		meshRenderer.sharedMaterials = Materials(def, mesh.subMeshCount, meshRenderer.sharedMaterial);
		MeshCollider componentInChildren = transform.GetComponentInChildren<MeshCollider>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.transform.localPosition = Vector3.zero;
			componentInChildren.transform.localRotation = Quaternion.identity;
			componentInChildren.transform.localScale = Vector3.one;
			componentInChildren.sharedMesh = mesh;
			componentInChildren.convex = true;
		}
		return true;
	}

	private static bool Garment(GameObject obj, ItemDef def, Skinned.Data data, Skinned.Data dataF, Skinned.Data dataShow, string baseName)
	{
		Transform transform = obj.transform.Find("attach_skin");
		if (transform == null)
		{
			return Fail(def, baseName + " has no attach_skin");
		}
		Material material = FirstSkinMaterial(transform);
		if (material == null)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab("ArmorLeatherChest");
			material = ((prefab != null) ? FirstSkinMaterial(prefab.transform) : null);
		}
		if (material == null)
		{
			return Fail(def, "no armour material to copy");
		}
		for (int num = transform.childCount - 1; num >= 0; num--)
		{
			UnityEngine.Object.DestroyImmediate(transform.GetChild(num).gameObject);
		}
		Material[] array = Materials(def, 1, material);
		AddRenderer(transform, (dataF != null) ? "male" : ("armor_" + def.Id), data, def.Model.File, array[0]);
		if (dataF != null)
		{
			AddRenderer(transform, "female", dataF, def.Model.FemaleFile, array[0]);
		}
		transform.gameObject.SetActive(value: false);
		Transform transform2 = obj.transform.Find("log");
		MeshFilter meshFilter = ((transform2 != null) ? transform2.GetComponent<MeshFilter>() : null);
		MeshRenderer meshRenderer = ((transform2 != null) ? transform2.GetComponent<MeshRenderer>() : null);
		if (meshFilter != null && meshRenderer != null)
		{
			Mesh mesh = (meshFilter.sharedMesh = Skinned.MakeMesh((dataShow != null) ? dataShow : data, skinned: false, def.Model.File + " ground"));
			meshRenderer.sharedMaterial = array[0];
			ModelDef model = def.Model;
			if (model.TileSize > 0f)
			{
				Bounds bounds = mesh.bounds;
				float num2 = ((model.GroundScale > 0f) ? model.GroundScale : (0.92f * model.TileSize / Mathf.Max(bounds.size.x, bounds.size.y)));
				transform2.localRotation = Quaternion.Euler(-90f, 0f, 0f);
				transform2.localScale = Vector3.one * num2;
				transform2.localPosition = new Vector3((0f - bounds.center.x) * num2, model.TileHeight - bounds.min.z * num2, bounds.center.y * num2);
				GameObject gameObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
				Mesh sharedMesh = gameObject.GetComponent<MeshFilter>().sharedMesh;
				UnityEngine.Object.DestroyImmediate(gameObject);
				GameObject gameObject2 = new GameObject("tile");
				gameObject2.layer = transform2.gameObject.layer;
				gameObject2.transform.SetParent(obj.transform, worldPositionStays: false);
				gameObject2.transform.localPosition = new Vector3(0f, model.TileHeight / 2f, 0f);
				gameObject2.transform.localScale = new Vector3(model.TileSize, model.TileHeight, model.TileSize);
				gameObject2.AddComponent<MeshFilter>().sharedMesh = sharedMesh;
				Color colour = ((model.TileColor != null && model.TileColor.Length >= 3) ? new Color(model.TileColor[0], model.TileColor[1], model.TileColor[2], 1f) : new Color(0.2f, 0.13f, 0.07f, 1f));
				gameObject2.AddComponent<MeshRenderer>().sharedMaterial = TileMaterial(array[0], colour);
				BoxCollider component = transform2.GetComponent<BoxCollider>();
				if (component != null)
				{
					UnityEngine.Object.DestroyImmediate(component);
				}
				BoxCollider boxCollider = obj.AddComponent<BoxCollider>();
				float num3 = model.TileHeight + bounds.size.z * num2;
				boxCollider.center = new Vector3(0f, num3 / 2f, 0f);
				boxCollider.size = new Vector3(model.TileSize, num3, model.TileSize);
			}
			else
			{
				transform2.localPosition = new Vector3(0f, model.GroundHeight, 0f);
				transform2.localRotation = Quaternion.Euler(model.GroundTurn, 0f, 0f);
				transform2.localScale = Vector3.one * model.GroundScale;
				BoxCollider component2 = transform2.GetComponent<BoxCollider>();
				if (component2 != null)
				{
					component2.center = mesh.bounds.center;
					component2.size = mesh.bounds.size;
				}
			}
		}
		return true;
	}

	private static Material TileMaterial(Material template, Color colour)
	{
		Material material = new Material(template)
		{
			name = Kit.Name + " tile"
		};
		Texture2D texture2D = new Texture2D(4, 4, TextureFormat.RGBA32, mipChain: false)
		{
			name = Kit.Name + " tile colour",
			wrapMode = TextureWrapMode.Clamp
		};
		Color[] array = new Color[16];
		for (int i = 0; i < 16; i++)
		{
			array[i] = colour;
		}
		texture2D.SetPixels(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: false);
		string[] cleared = Cleared;
		foreach (string name in cleared)
		{
			if (material.HasProperty(name))
			{
				material.SetTexture(name, null);
			}
		}
		cleared = new string[2] { "_MainTex", "_BaseMap" };
		foreach (string name2 in cleared)
		{
			if (material.HasProperty(name2))
			{
				material.SetTexture(name2, texture2D);
			}
		}
		cleared = new string[2] { "_Color", "_BaseColor" };
		foreach (string name3 in cleared)
		{
			if (material.HasProperty(name3))
			{
				material.SetColor(name3, Color.white);
			}
		}
		if (material.HasProperty("_Glossiness"))
		{
			material.SetFloat("_Glossiness", 0.1f);
		}
		return material;
	}

	private static void AddRenderer(Transform skin, string name, Skinned.Data data, string file, Material material)
	{
		GameObject gameObject = new GameObject(name);
		gameObject.layer = skin.gameObject.layer;
		gameObject.transform.SetParent(skin, worldPositionStays: false);
		SkinnedMeshRenderer skinnedMeshRenderer = gameObject.AddComponent<SkinnedMeshRenderer>();
		skinnedMeshRenderer.sharedMesh = Skinned.MakeMesh(data, skinned: true, file);
		skinnedMeshRenderer.sharedMaterial = material;
		skinnedMeshRenderer.updateWhenOffscreen = true;
		skinnedMeshRenderer.quality = SkinQuality.Bone4;
		skinnedMeshRenderer.shadowCastingMode = ShadowCastingMode.On;
		skinnedMeshRenderer.receiveShadows = true;
	}

	private static Material FirstSkinMaterial(Transform root)
	{
		SkinnedMeshRenderer[] componentsInChildren = root.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		foreach (SkinnedMeshRenderer skinnedMeshRenderer in componentsInChildren)
		{
			if (skinnedMeshRenderer.sharedMaterial != null)
			{
				return skinnedMeshRenderer.sharedMaterial;
			}
		}
		return null;
	}

	private static Material[] Materials(ItemDef def, int count, Material sourceMaterial)
	{
		Material[] array = new Material[Mathf.Max(1, count)];
		for (int i = 0; i < array.Length; i++)
		{
			if (def.Materials.Count == 0)
			{
				array[i] = sourceMaterial;
				continue;
			}
			MaterialDef m = def.Materials[Mathf.Min(i, def.Materials.Count - 1)];
			array[i] = MakeMaterial(m, sourceMaterial, def.Id + " " + i);
		}
		return array;
	}

	private static Material MakeMaterial(MaterialDef m, Material sourceMaterial, string label)
	{
		Material material = ((string.Equals(m.Template, "source", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(m.Template)) ? sourceMaterial : (FindMaterial(m.Template, m.Pick) ?? sourceMaterial));
		if (material == null)
		{
			return sourceMaterial;
		}
		Material material2 = new Material(material)
		{
			name = Kit.Name + " " + label
		};
		Texture2D texture2D = Textures.Get(m.Color, linear: false, m.Filter);
		Texture2D texture2D2 = Textures.Get(m.Normal, linear: true, m.Filter);
		string[] cleared = Cleared;
		foreach (string name in cleared)
		{
			if (material2.HasProperty(name))
			{
				material2.SetTexture(name, null);
			}
		}
		cleared = new string[2] { "_MainTex", "_BaseMap" };
		foreach (string name2 in cleared)
		{
			if (material2.HasProperty(name2) && texture2D != null)
			{
				material2.SetTexture(name2, texture2D);
				material2.SetTextureScale(name2, Vector2.one);
				material2.SetTextureOffset(name2, Vector2.zero);
			}
		}
		if (texture2D2 != null && material2.HasProperty("_BumpMap"))
		{
			material2.SetTexture("_BumpMap", texture2D2);
		}
		cleared = new string[2] { "_Color", "_BaseColor" };
		foreach (string name3 in cleared)
		{
			if (material2.HasProperty(name3))
			{
				material2.SetColor(name3, Color.white);
			}
		}
		foreach (KeyValuePair<string, float> @float in m.Floats)
		{
			if (material2.HasProperty(@float.Key))
			{
				material2.SetFloat(@float.Key, @float.Value);
			}
		}
		foreach (string keyword in m.Keywords)
		{
			material2.EnableKeyword(keyword);
		}
		foreach (KeyValuePair<string, float[]> color in m.Colors)
		{
			if (material2.HasProperty(color.Key) && color.Value != null && color.Value.Length >= 3)
			{
				material2.SetColor(color.Key, new Color(color.Value[0], color.Value[1], color.Value[2], (color.Value.Length > 3) ? color.Value[3] : 1f));
			}
		}
		return material2;
	}

	private static Material FindMaterial(string prefabName, string pick)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(prefabName);
		if (prefab == null)
		{
			Kit.Warn("no prefab " + prefabName + " to take a material from");
			return null;
		}
		SkinnedMeshRenderer[] componentsInChildren = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				if (material != null && (string.IsNullOrEmpty(pick) || material.name.StartsWith(pick, StringComparison.Ordinal)))
				{
					return material;
				}
			}
		}
		Renderer[] componentsInChildren2 = prefab.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren2[i].sharedMaterials;
			foreach (Material material2 in sharedMaterials)
			{
				if (material2 != null && (string.IsNullOrEmpty(pick) || material2.name.StartsWith(pick, StringComparison.Ordinal)))
				{
					return material2;
				}
			}
		}
		return null;
	}

	private static void AddRecipe(ItemDef def)
	{
		List<RequirementConfig> list = new List<RequirementConfig>();
		foreach (RequirementDef item in def.Recipe.Items)
		{
			list.Add(new RequirementConfig(item.Item, item.Amount, item.PerLevel, item.Recover));
		}
		RecipeConfig recipeConfig = new RecipeConfig
		{
			Name = "Recipe_" + def.Id,
			Item = def.Id,
			Amount = def.Recipe.Amount,
			CraftingStation = def.Recipe.Station,
			MinStationLevel = def.Recipe.Level,
			Requirements = list.ToArray()
		};
		if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
		{
			Kit.Warn(def.Id + ": the recipe was rejected.");
		}
	}
}
