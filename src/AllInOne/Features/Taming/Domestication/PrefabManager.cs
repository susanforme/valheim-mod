// Adapted from Meldurson, LetMeTameYou 0.1.1.
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Domestication;

internal static class PrefabManager
{
	private static AssetBundle assets;
	private static GameObject stick;
	private static Recipe currentRecipe;
	private static readonly Dictionary<string,Shader> ShaderDict = new();
	internal static AssetBundle getAssetBundle() => assets;

	internal static void Initialize()
	{
		if (assets && stick) return;
		using var stream = typeof(PrefabManager).Assembly.GetManifestResourceStream("AllInOne.Domestication.lmty_assets");
		using var buffer = new System.IO.MemoryStream();
		stream.CopyTo(buffer);
		assets = AssetBundle.LoadFromMemory(buffer.ToArray());
		stick = assets.LoadAsset<GameObject>("assets/lmty/lmty_tamingtool.prefab");
		if (!stick) throw new System.InvalidOperationException(Loc.T("PrefabManager.Taming_wand_prefab_missing"));
		stick.name = "LMTY_TamingTool";
		stick.GetComponent<ItemDrop>().m_itemData.m_shared.m_name = "$aio_taming_wand";
		stick.GetComponent<ItemDrop>().m_itemData.m_shared.m_description = "$aio_taming_wand_desc";
	}

	// The prefab remains registered when crafting is disabled so existing items survive.
	internal static void RegisterStick()
	{
		Utils.addToZNS(stick);
		Utils.addItemToODB(stick, ObjectDB.instance);
		if (!Settings.Dedicated) FixShaders(stick);
	}

	internal static void ItemReg()
	{
		ClearRecipe();
		if (!TameModule.useTamingTool.Value) return;
		currentRecipe = ResetRecipe(TameModule.TamingTool_Recipe.Value, TameModule.TamingTool_Station.Value, stick.name);
		if (!currentRecipe) DBG.blogWarning(Loc.T("PrefabManager.Invalid_wand_recipe_or_station_Crafting_disabled"));
	}

	internal static void ClearRecipe()
	{
		if (!currentRecipe) return;
		currentRecipe.m_enabled = false;
		if (ObjectDB.instance) ObjectDB.instance.m_recipes.Remove(currentRecipe);
		Object.Destroy(currentRecipe);
		currentRecipe = null;
	}

	internal static void Shutdown()
	{
		if (assets) assets.Unload(false);
		ShaderDict.Clear();
	}

	private static Recipe ResetRecipe(string recipeConfig, string craftingStation, string item)
	{
		var station = craftingStation.Split(':');
		if (station.Length != 2 || !int.TryParse(station[1], out int level) || level < 1) return null;
		var prefab = ZNetScene.instance.GetPrefab(station[0].Trim());
		if (!prefab || !prefab.TryGetComponent<CraftingStation>(out var table)) return null;
		var costs = new List<Piece.Requirement>();
		foreach (string ingredient in recipeConfig.Split(','))
		{
			string[] part = ingredient.Split(':');
			if (part.Length is < 2 or > 3 || !int.TryParse(part[1], out int amount) || amount < 1) return null;
			var resource = ObjectDB.instance.GetItemPrefab(part[0].Trim());
			if (!resource || !resource.TryGetComponent<ItemDrop>(out var drop)) return null;
			var upgrade = Mathf.RoundToInt(amount * .75f);
			if (part.Length == 3 && (!int.TryParse(part[2], out upgrade) || upgrade < 0)) return null;
			costs.Add(new Piece.Requirement { m_resItem = drop, m_amount = amount, m_amountPerLevel = upgrade });
		}
		var recipe = ScriptableObject.CreateInstance<Recipe>();
		recipe.name = "Recipe_" + item;
		recipe.m_item = stick.GetComponent<ItemDrop>();
		recipe.m_minStationLevel = level;
		recipe.m_repairStation = recipe.m_craftingStation = table;
		recipe.m_enabled = true;
		recipe.m_resources = costs.ToArray();
		ObjectDB.instance.m_recipes.Add(recipe);
		return recipe;
	}

	public static void FixShaders(GameObject go)
	{
		Renderer[] componentsInChildren = go.GetComponentsInChildren<Renderer>();
		Renderer[] array = componentsInChildren;
		foreach (Renderer renderer in array)
		{
			Material[] materials = renderer.materials;
			foreach (Material material in materials)
			{
				string text = material.shader.name;
				if (text.StartsWith("Mock_"))
				{
					text = text.Substring(5);
				}

				if (text == "Standard")
				{
					continue;
				}
				Shader fixedShader = getFixedShader(text);
				if (fixedShader != null)
				{
					material.shader = fixedShader;
				}
			}
		}
	}

	private static GameObject FindShaderObject(string name)
	{
		ZNetScene zNetScene = ZNetScene.instance;
		if (zNetScene == null)
		{
			zNetScene = TameManager.zns;
		}
		if (zNetScene.m_namedPrefabs.Count > 0)
		{
			return zNetScene.GetPrefab(name);
		}

		return zNetScene.m_prefabs.Find((GameObject x) => x.name.Contains(name));
	}

	private static Shader getFixedShader(string shaderName)
	{
		if (ShaderDict.TryGetValue(shaderName, out var value))
		{
			return value;
		}
		Shader shader = null;
		try
		{
			switch (shaderName)
			{
			case "Custom/Vegetation":
			{
				GameObject gameObject = FindShaderObject("AshlandsBranch1");
				if (gameObject != null)
				{
					shader = gameObject.transform.GetChild(0).GetComponent<Renderer>().material.shader;
				}
				break;
			}
			case "Custom/Player":
			{
				GameObject gameObject = FindShaderObject("ArmorAshlandsMediumChest");
				if (gameObject != null)
				{
					shader = gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_armorMaterial.shader;
				}
				break;
			}
			case "Standard":
				return null;
			default:
			{
				if (ShaderDict.TryGetValue("Standard", out var value2))
				{
					return value2;
				}
				GameObject gameObject = FindShaderObject("AmberPearl");
				if (gameObject != null)
				{
					shader = gameObject.GetComponentInChildren<Renderer>().material.shader;
					shaderName = "Standard";
					ShaderDict.Add(shaderName, shader);
				}
				return shader;
			}
			}
		}
		catch
		{
			DBG.blogWarning(Loc.T("PrefabManager.Shader_repair_failed") + shaderName);
			if (ShaderDict.TryGetValue("Standard", out var value3))
			{
				return value3;
			}
			GameObject gameObject = FindShaderObject("AmberPearl");
			if (gameObject != null)
			{
				shader = gameObject.GetComponentInChildren<Renderer>().material.shader;
				shaderName = "Standard";
				ShaderDict.Add(shaderName, shader);
				return shader;
			}
			DBG.blogWarning(Loc.T("PrefabManager.Fallback_shader_failed_to_load") + shaderName);
		}
		if ((shader != null) & !ShaderDict.ContainsKey(shaderName))
		{
			ShaderDict.Add(shaderName, shader);
		}
		return shader;
	}
}
