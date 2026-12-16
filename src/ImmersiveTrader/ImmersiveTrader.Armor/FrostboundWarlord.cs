using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using HypnoCode.ItemKit;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class FrostboundWarlord
{
	private static AssetBundle assets;

	private static JObject data;

	private static bool registered;

	private static readonly Dictionary<string, string> Bases = new Dictionary<string, string>
	{
		{ "Helmet", "HelmetBronze" },
		{ "Chest", "ArmorBronzeChest" },
		{ "Legs", "ArmorBronzeLegs" }
	};

	private static Harmony garmentHarmony;

	internal static void Warn(string message)
	{
		Plugin.Log.LogWarning("Frostbound Warlord: " + message);
	}

	internal static void Start()
	{
		PrefabManager.OnVanillaPrefabsAvailable += Register;
	}

	internal static void Stop()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		garmentHarmony?.UnpatchSelf();
	}

	private static byte[] Resource(string name) =>
		ValheimCommon.EmbeddedFiles.ReadBytes(typeof(ExternalAssets).Assembly, "ImmersiveTrader.Armor.assets." + name, "Missing embedded Frostbound Warlord resource: " + name);

	private static void Register()
	{
		if (registered)
		{
			return;
		}
		try
		{
			data = JObject.Parse(Encoding.UTF8.GetString(Resource("frostbound_warlord.runtime.json")));
			foreach (JObject item in (JArray)data["pieces"])
			{
				string text = (string?)item["id"];
				if (PrefabManager.Instance.GetPrefab(ArmorIds.Prefab(text)) != null)
				{
					throw new InvalidOperationException(text + " is already registered. Disable the legacy Gear.dll before using the TestDung replacement.");
				}
			}
			assets = ExternalAssets.File("frostbound_warlord.bundle", "TDG_FrostboundWarlordHelmet_visual");
			if (assets == null)
			{
				throw new InvalidDataException("Cannot load the Frostbound Warlord Unity asset bundle");
			}
			ValidateAssets();
			StatusEffect effect = null;
			JObject jObject = data["setBonus"] as JObject;
			if (jObject != null)
			{
				JObject jObject2 = (JObject)jObject["effect"];
				SE_Stats sE_Stats = ScriptableObject.CreateInstance<SE_Stats>();
				sE_Stats.name = (string?)jObject2["id"];
				sE_Stats.m_name = EffectKey(sE_Stats.name);
				sE_Stats.m_tooltip = sE_Stats.m_name + "_tooltip";
				sE_Stats.m_icon = assets.LoadAsset<Sprite>("TDG_FrostboundWarlordHelmet_icon");
				FrostboundWarlordJson.Apply(sE_Stats, (JObject)jObject2["fields"], sE_Stats.name);
				if (!ItemManager.Instance.AddStatusEffect(new CustomStatusEffect(sE_Stats, fixReference: false)))
				{
					throw new InvalidOperationException("Set effect registration was rejected");
				}
				effect = sE_Stats;
			}
			int num = 0;
			foreach (JObject item2 in (JArray)data["pieces"])
			{
				try
				{
					MakeItem(item2, jObject, effect);
					num++;
				}
				catch (Exception ex)
				{
					Plugin.Log.LogError("Frostbound Warlord item " + item2["id"]?.ToString() + ": " + ex);
				}
			}
			registered = num == 3;
			PrefabManager.OnVanillaPrefabsAvailable -= Register;
			AddWords(Localization.instance, (Localization.instance != null) ? Localization.instance.GetSelectedLanguage() : "English");
			if (registered)
			{
				Plugin.Log.LogInfo("Frostbound Warlord: 3/3 replacement items registered by TestDung (Unity bundle, compressed BC7 textures).");
			}
			else
			{
				Plugin.Log.LogError("Frostbound Warlord: incomplete registration (" + num + "/3); see the item errors above.");
			}
		}
		catch (Exception ex2)
		{
			Plugin.Log.LogError("Frostbound Warlord initialization: " + ex2);
		}
	}

	private static void ValidateAssets()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Player");
		SkinnedMeshRenderer skinnedMeshRenderer = ((prefab == null) ? null : prefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).FirstOrDefault((SkinnedMeshRenderer r) => r.gameObject.name == "body"));
		if (skinnedMeshRenderer == null || skinnedMeshRenderer.bones.Length != 53)
		{
			throw new InvalidDataException("The current Valheim player skeleton is incompatible with Frostbound Warlord");
		}
		foreach (JObject item in (JArray)data["pieces"])
		{
			string text = (string?)item["id"];
			GameObject gameObject = assets.LoadAsset<GameObject>(text + "_visual");
			if (gameObject == null || gameObject.transform.Find("log") == null)
			{
				throw new InvalidDataException("Missing bundled visual: " + text);
			}
			Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer obj in componentsInChildren)
			{
				int num2 = obj.sharedMaterials.Length;
				bool num3;
				if (!text.EndsWith("Helmet", StringComparison.Ordinal))
				{
					if (!text.EndsWith("Legs", StringComparison.Ordinal))
					{
						if (num2 == 1)
						{
							goto IL_0158;
						}
						num3 = num2 == 2;
					}
					else
					{
						num3 = num2 == 2;
					}
				}
				else
				{
					num3 = num2 == 1;
				}
				if (!num3)
				{
					throw new InvalidDataException("Frostbound Warlord garment material is missing: " + text);
				}
				goto IL_0158;
				IL_0158:
				Material[] sharedMaterials = obj.sharedMaterials;
				foreach (Material material in sharedMaterials)
				{
					Texture texture = ((material == null) ? null : material.mainTexture);
					if (texture == null || texture.width < 256 || texture.width != texture.height)
					{
						throw new InvalidDataException("Frostbound Warlord source texture must be square and at least 256 px: " + text);
					}
				}
			}
			SkinnedMeshRenderer[] componentsInChildren2 = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in componentsInChildren2)
			{
				if (skinnedMeshRenderer2.sharedMesh == null || skinnedMeshRenderer2.sharedMesh.bindposes.Length != 55 || skinnedMeshRenderer2.bones.Length != 55)
				{
					throw new InvalidDataException("Frostbound Warlord bind-pose count differs: " + text);
				}
				for (int num5 = 0; num5 < skinnedMeshRenderer.bones.Length; num5++)
				{
					if (skinnedMeshRenderer2.bones[num5] == null || skinnedMeshRenderer.bones[num5] == null || skinnedMeshRenderer2.bones[num5].name != skinnedMeshRenderer.bones[num5].name)
					{
						throw new InvalidDataException("Frostbound Warlord skeleton order differs: " + text + " at bone " + num5);
					}
				}
				for (int num6 = 0; num6 < 2; num6++)
				{
					if (skinnedMeshRenderer2.bones[53 + num6] == null || skinnedMeshRenderer2.bones[53 + num6].name != FrostboundArticulationMath.Names[num6])
					{
						throw new InvalidDataException("Frostbound armor joint differs: " + text + " at " + num6);
					}
				}
			}
		}
	}

	private static void MakeItem(JObject game, JObject bonus, StatusEffect effect)
	{
		string text = (string?)game["id"];
		string text2 = (string?)game["shared"]["m_itemType"];
		if (PrefabManager.Instance.GetPrefab(ArmorIds.Prefab(text)) != null)
		{
			throw new InvalidOperationException(text + " is already registered. Disable the legacy Gear.dll before using the TestDung replacement.");
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab(Bases[text2]);
		if (prefab == null)
		{
			throw new InvalidOperationException("Missing base item " + Bases[text2]);
		}
		GameObject gameObject = assets.LoadAsset<GameObject>(text + "_visual");
		Sprite sprite = assets.LoadAsset<Sprite>(text + "_icon");
		if (gameObject == null || sprite == null)
		{
			throw new InvalidDataException("Missing model or icon for " + text);
		}
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab(ArmorIds.Prefab(text), prefab);
		ItemDrop component = gameObject2.GetComponent<ItemDrop>();
		component.m_itemData = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
		FrostboundWarlordJson.Apply(sharedData, (JObject)game["shared"], text);
		sharedData.m_name = ItemKey(text);
		sharedData.m_description = ItemKey(text) + "_description";
		sharedData.m_icons = new Sprite[1] { sprite };
		sharedData.m_setName = "";
		sharedData.m_setSize = 0;
		sharedData.m_setStatusEffect = null;
		sharedData.m_equipStatusEffect = null;
		if (effect != null)
		{
			sharedData.m_setName = (string?)bonus["name"];
			sharedData.m_setSize = (int)bonus["size"];
			sharedData.m_setStatusEffect = effect;
		}
		for (int num = gameObject2.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = gameObject2.transform.GetChild(num);
			if (child.name == "log" || child.name.StartsWith("attach", StringComparison.Ordinal))
			{
				UnityEngine.Object.DestroyImmediate(child.gameObject);
			}
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform);
		foreach (Transform item in gameObject3.transform.Cast<Transform>().ToList())
		{
			item.SetParent(gameObject2.transform, worldPositionStays: false);
		}
		UnityEngine.Object.DestroyImmediate(gameObject3);
		Renderer[] array = (from r in gameObject2.GetComponentsInChildren<Renderer>(includeInactive: true)
			where r is MeshRenderer || r is SkinnedMeshRenderer
			select r).ToArray();
		Material sharedMaterial = gameObject.transform.Find("log").GetComponent<MeshRenderer>().sharedMaterial;
		Material material = MakeMaterial(game, sharedMaterial, prefab);
		Renderer[] array2 = array;
		foreach (Renderer renderer in array2)
		{
			Material[] sharedMaterials = renderer.sharedMaterials;
			if (sharedMaterials.Length == 2)
			{
				Material material2 = MakeMaterial(game, sharedMaterials[1], prefab);
				renderer.sharedMaterials = new Material[2] { material, material2 };
			}
			else
			{
				renderer.sharedMaterial = material;
			}
		}
		if (text2 == "Chest" || text2 == "Legs")
		{
			Texture2D texture2D = assets.LoadAsset<Texture2D>(text + "_under");
			Texture2D value = assets.LoadAsset<Texture2D>(text + "_under_n");
			Material armorMaterial = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_armorMaterial;
			sharedData.m_armorMaterial = null;
			if (texture2D != null && armorMaterial != null)
			{
				Material material3 = new Material(armorMaterial)
				{
					name = text + "_under"
				};
				string text3 = ((text2 == "Legs") ? "_Legs" : "_Chest");
				material3.SetTexture(text3 + "Tex", texture2D);
				material3.SetTexture(text3 + "BumpMap", value);
				material3.SetTexture(text3 + "Metal", null);
				sharedData.m_armorMaterial = material3;
			}
		}
		Transform[] componentsInChildren = gameObject2.GetComponentsInChildren<Transform>(includeInactive: true);
		for (int num2 = 0; num2 < componentsInChildren.Length; num2++)
		{
			componentsInChildren[num2].gameObject.layer = gameObject2.layer;
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject2;
		component.m_itemData.m_quality = 1;
		component.m_itemData.m_stack = 1;
		component.m_itemData.m_durability = sharedData.m_maxDurability;
		ArmorPresentation.Apply(gameObject2, gameObject2.transform.Find("log"), ArmorPresentation.GroundStyle.Plate);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject2, fixReference: false)))
		{
			throw new InvalidOperationException("Jotunn rejected " + text);
		}
	}

	private static Material MakeMaterial(JObject game, Material source, GameObject original)
	{
		Material material = (from r in original.GetComponentsInChildren<Renderer>(includeInactive: true)
			select r.sharedMaterial).FirstOrDefault((Material m) => m != null && m.shader != null && m.shader.name == "Custom/Creature");
		Shader shader = ((material != null) ? material.shader : Shader.Find("Custom/Creature"));
		if (shader == null)
		{
			throw new InvalidOperationException("Valheim's armor shader is unavailable");
		}
		Material material2 = ((material != null) ? new Material(material) : new Material(shader));
		material2.name = (string?)game["id"] + "_material";
		Texture2D texture2D = ((source != null) ? (source.mainTexture as Texture2D) : null);
		if (texture2D == null || texture2D.width < 256 || texture2D.width != texture2D.height)
		{
			throw new InvalidDataException("Missing or invalid albedo: " + game["id"]);
		}
		Texture2D texture2D2 = source.GetTexture("_BumpMap") as Texture2D;
		Texture2D texture2D3 = source.GetTexture("_MetallicGlossMap") as Texture2D;
		if (texture2D2 == null || texture2D3 == null || texture2D2.width < 256 || texture2D2.width != texture2D2.height || texture2D3.width < 64 || texture2D3.width != texture2D3.height)
		{
			throw new InvalidDataException("Frostbound Warlord requires the original full-resolution PBR normal and metallic/smoothness maps");
		}
		material2.SetTexture("_MainTex", texture2D);
		material2.SetTextureScale("_MainTex", Vector2.one);
		material2.SetTextureOffset("_MainTex", Vector2.zero);
		string[] array = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
		foreach (string name in array)
		{
			if (material2.HasProperty(name))
			{
				material2.SetTexture(name, source.HasProperty(name) ? source.GetTexture(name) : null);
			}
		}
		if (material2.HasProperty("_Color"))
		{
			material2.SetColor("_Color", Color.white);
		}
		if (material2.HasProperty("_EmissionColor"))
		{
			material2.SetColor("_EmissionColor", Color.black);
		}
		bool flag = source.HasProperty("_MetallicGlossMap") && source.GetTexture("_MetallicGlossMap") != null;
		SetFloat(material2, "_Metallic", flag ? 1 : 0);
		SetFloat(material2, "_UseGlossmap", flag ? 1 : 0);
		SetFloat(material2, "_Glossiness", 0.22f);
		if (game["material"] is JObject jObject)
		{
			foreach (JProperty item in jObject.Properties())
			{
				SetFloat(material2, item.Name, (float)item.Value);
			}
		}
		if (material2.HasProperty("_MetalColor"))
		{
			material2.SetColor("_MetalColor", Color.white);
		}
		SetFloat(material2, "_BumpScale", 1f);
		SetFloat(material2, "_MetalGloss", 1f);
		if (flag)
		{
			material2.EnableKeyword("_METALLICGLOSSMAP");
		}
		if (material2.HasProperty("_BumpMap") && material2.GetTexture("_BumpMap") != null)
		{
			material2.EnableKeyword("_NORMALMAP");
		}
		material2.EnableKeyword("_TWOSIDEDNORMALS_ON");
		material2.EnableKeyword("_ADDRAIN_ON");
		if (material2.GetTexture("_MainTex") != texture2D)
		{
			throw new InvalidDataException("Armor albedo binding failed: " + game["id"]);
		}
		Plugin.Log.LogInfo("Frostbound Warlord PBR maps: normal " + texture2D2.width + "x" + texture2D2.height + ", metallic/smoothness " + texture2D3.width + "x" + texture2D3.height);
		Plugin.Log.LogInfo("Frostbound Warlord material: " + game["id"]?.ToString() + " -> " + texture2D.name + " (" + texture2D.width + "x" + texture2D.height + "), " + material2.shader.name);
		return material2;
	}

	private static void SetFloat(Material mat, string key, float value)
	{
		if (mat.HasProperty(key))
		{
			mat.SetFloat(key, value);
		}
	}

	private static void AddRecipe(string id, JObject recipe)
	{
		if (recipe == null)
		{
			return;
		}
		List<RequirementConfig> list = new List<RequirementConfig>();
		foreach (KeyValuePair<string, JToken> item in (JObject)recipe["ingredients"])
		{
			list.Add(new RequirementConfig(item.Key, (int)item.Value, ((int?)recipe["upgrade"]?[item.Key]) ?? (((int)item.Value + 1) / 2)));
		}
		RecipeConfig recipeConfig = new RecipeConfig
		{
			Name = "Recipe_" + id,
			Item = id,
			Amount = 1,
			CraftingStation = (string?)recipe["station"],
			MinStationLevel = (int)recipe["minStation"],
			Requirements = list.ToArray()
		};
		if (!ItemManager.Instance.AddRecipe(new CustomRecipe(recipeConfig)))
		{
			Warn("Recipe rejected: " + id);
		}
	}

	private static string ItemKey(string id)
	{
		return "$item_" + id.ToLowerInvariant();
	}

	private static string EffectKey(string id)
	{
		return "$se_" + id.ToLowerInvariant();
	}

	internal static void AddWords(Localization loc, string language) => ArmorWords.AddProfile(loc, language, data);
}
