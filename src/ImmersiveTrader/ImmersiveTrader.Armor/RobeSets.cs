using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using HarmonyLib;
using HypnoCode.ItemKit;
using Jotunn.Entities;
using Jotunn.Managers;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class RobeSets
{
	private static readonly List<JObject> Profiles = new List<JObject>();

	private static readonly List<AssetBundle> Bundles = new List<AssetBundle>();

	private static readonly HashSet<string> Loaded = new HashSet<string>();

	private static Harmony harmony;

	private static string Folder => Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location), "TestDungAssets");

	internal static void Start()
	{
		if (harmony == null)
		{
			harmony = new Harmony("p0kahontazz.immersivetrader.robes");
			PrefabManager.OnVanillaPrefabsAvailable += Register;
		}
	}

	internal static void Stop()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		harmony?.UnpatchSelf();
		harmony = null;
	}

	private static string Hash(string file)
	{
		using FileStream inputStream = File.OpenRead(file);
		using SHA256 sHA = SHA256.Create();
		return BitConverter.ToString(sHA.ComputeHash(inputStream)).Replace("-", "");
	}

	private static void Register()
	{
		foreach (string item in ExternalAssets.Names(".armor.json"))
		{
			try
			{
				JObject jObject = JObject.Parse(ExternalAssets.Text(item));
				string text = (string?)jObject["family"];
				if (Loaded.Contains(text))
				{
					continue;
				}
				if ((int)jObject["schema"] != 1 || string.IsNullOrWhiteSpace(text))
				{
					throw new InvalidDataException("Unknown robe profile");
				}
				string? text2 = (string?)jObject["bundle"];
				if (text2 != Path.GetFileName(text2))
				{
					throw new InvalidDataException("Bundle must be in TestDungAssets");
				}
				AssetBundle assetBundle = ExternalAssets.File(text2, (string?)((JArray)jObject["pieces"])[0]["id"] + "_visual");
				Validate(assetBundle, jObject);
				Bundles.Add(assetBundle);
				Profiles.Add(jObject);
				AddWords(Localization.instance, Localization.instance?.GetSelectedLanguage());
				foreach (JObject item2 in (JArray)jObject["pieces"])
				{
					MakeItem(assetBundle, item2);
				}
				Loaded.Add(text);
				Plugin.Log.LogInfo(text + ": 3/3 items registered (external AssetBundle)");
			}
			catch (Exception ex)
			{
				Plugin.Log.LogError("External robe profile " + Path.GetFileName(item) + ": " + ex);
			}
		}
	}

	private static void Validate(AssetBundle bundle, JObject profile)
	{
		SkinnedMeshRenderer skinnedMeshRenderer = PrefabManager.Instance.GetPrefab("Player")?.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).FirstOrDefault((SkinnedMeshRenderer s) => s.name == "body");
		string[] second = ((JArray)profile["bones"]).Values<string>().ToArray();
		if (skinnedMeshRenderer == null || skinnedMeshRenderer.bones.Length != 53 || !skinnedMeshRenderer.bones.Select((Transform t) => t.name).SequenceEqual(second))
		{
			throw new InvalidDataException("Player skeleton differs from robe profile");
		}
		JObject[] array = ((JArray)profile["pieces"]).Cast<JObject>().ToArray();
		if (array.Length != 3 || array.Select((JObject p) => (string?)p["id"]).Distinct().Count() != 3)
		{
			throw new InvalidDataException("Robe profile requires three unique items");
		}
		int atlasSize = ((int?)profile["atlasSize"]) ?? 2048;
		if (atlasSize != 1024 && atlasSize != 2048)
		{
			throw new InvalidDataException("Unsupported atlas size: " + atlasSize);
		}
		if (atlasSize == 1024 && bundle.LoadAllAssets<Texture2D>().Any((Texture2D t) => t.width > atlasSize || t.height > atlasSize))
		{
			throw new InvalidDataException("Texture exceeds robe profile limit");
		}
		JObject[] array2 = array;
		foreach (JObject jObject in array2)
		{
			string text = (string?)jObject["id"];
			if (PrefabManager.Instance.GetPrefab(ArmorIds.Prefab(text)) != null)
			{
				throw new InvalidDataException("Item ID already exists or is outside TestDung: " + text);
			}
			if (PrefabManager.Instance.GetPrefab((string?)jObject["base"]) == null)
			{
				throw new InvalidDataException("Missing vanilla base");
			}
			GameObject gameObject = bundle.LoadAsset<GameObject>(text + "_visual");
			if (gameObject == null || gameObject.transform.Find("log") == null || gameObject.transform.Find("attach_skin") == null || bundle.LoadAsset<Sprite>(text + "_icon") == null)
			{
				throw new InvalidDataException("Missing robe visual/icon: " + text);
			}
			SkinnedMeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			if (componentsInChildren.Length != 2 || !(from s in componentsInChildren
				select s.name into s
				orderby s
				select s).SequenceEqual(new string[2] { "female", "male" }))
			{
				throw new InvalidDataException("Missing body variant: " + text);
			}
			SkinnedMeshRenderer[] array3 = componentsInChildren;
			foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in array3)
			{
				if (skinnedMeshRenderer2.bones.Length != 53 || skinnedMeshRenderer2.sharedMesh.bindposes.Length != 53 || !skinnedMeshRenderer2.bones.Select((Transform t) => t.name).SequenceEqual(second))
				{
					throw new InvalidDataException("Wrong robe bone order: " + text);
				}
			}
			Texture mainTexture = gameObject.transform.Find("log").GetComponent<MeshRenderer>().sharedMaterial.mainTexture;
			if (mainTexture == null || mainTexture.width != atlasSize || mainTexture.height != atlasSize)
			{
				throw new InvalidDataException("Incorrect atlas dimensions: " + text);
			}
		}
		ArmorLowBudget.Validate(bundle, profile, (int)profile["triangleBudget"]);
	}

	private static void MakeItem(AssetBundle bundle, JObject piece)
	{
		string id = (string?)piece["id"];
		GameObject prefab = PrefabManager.Instance.GetPrefab((string?)piece["base"]);
		GameObject gameObject = bundle.LoadAsset<GameObject>(id + "_visual");
		GameObject gameObject2 = PrefabManager.Instance.CreateClonedPrefab(ArmorIds.Prefab(id), prefab);
		ItemDrop component = gameObject2.GetComponent<ItemDrop>();
		component.m_itemData = prefab.GetComponent<ItemDrop>().m_itemData.Clone();
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
		sharedData.m_name = "$item_" + id.ToLowerInvariant();
		sharedData.m_description = sharedData.m_name + "_description";
		sharedData.m_icons = new Sprite[1] { bundle.LoadAsset<Sprite>(id + "_icon") };
		SetPerks.Apply(sharedData, id);
		for (int num = gameObject2.transform.childCount - 1; num >= 0; num--)
		{
			Transform child = gameObject2.transform.GetChild(num);
			if (child.name == "log" || child.name.StartsWith("attach", StringComparison.Ordinal))
			{
				UnityEngine.Object.DestroyImmediate(child.gameObject);
			}
		}
		GameObject gameObject3 = UnityEngine.Object.Instantiate(gameObject, gameObject2.transform);
		Transform[] array = gameObject3.transform.Cast<Transform>().ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			array[i].SetParent(gameObject2.transform, worldPositionStays: false);
		}
		UnityEngine.Object.DestroyImmediate(gameObject3);
		_ = gameObject.transform.Find("log").GetComponent<MeshRenderer>().sharedMaterial;
		Material template = (from r in prefab.GetComponentsInChildren<Renderer>(includeInactive: true)
			select r.sharedMaterial).FirstOrDefault((Material m) => m != null && m.shader != null && m.shader.name == "Custom/Creature");
		Shader shader = ((template != null) ? template.shader : Shader.Find("Custom/Creature"));
		if (shader == null)
		{
			throw new InvalidDataException("Valheim armor shader unavailable");
		}
		Dictionary<Material, Material> materialCache = new Dictionary<Material, Material>();
		Func<Material, Material> selector = (Material surface) =>
		{
			if (materialCache.TryGetValue(surface, out Material value2))
			{
				return value2;
			}
			Material material2 = ((template != null) ? new Material(template) : new Material(shader));
			material2.name = id + "_" + surface.name;
			material2.SetTexture("_MainTex", surface.mainTexture);
			string[] array3 = new string[3] { "_BumpMap", "_MetallicGlossMap", "_EmissionMap" };
			foreach (string name in array3)
			{
				if (material2.HasProperty(name))
				{
					material2.SetTexture(name, null);
				}
			}
			array3 = new string[4] { "_Metallic", "_UseGlossmap", "_Glossiness", "_Cull" };
			foreach (string name2 in array3)
			{
				if (material2.HasProperty(name2))
				{
					material2.SetFloat(name2, 0f);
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
			material2.EnableKeyword("_TWOSIDEDNORMALS_ON");
			materialCache.Add(surface, material2);
			return material2;
		};
		string[] array2 = new string[2] { "log", "attach_skin" };
		foreach (string n in array2)
		{
			Renderer[] componentsInChildren = gameObject2.transform.Find(n).GetComponentsInChildren<Renderer>(includeInactive: true);
			foreach (Renderer renderer in componentsInChildren)
			{
				if (renderer is MeshRenderer || renderer is SkinnedMeshRenderer)
				{
					renderer.sharedMaterials = renderer.sharedMaterials.Select(selector).ToArray();
				}
			}
		}
		gameObject2.transform.Find("attach_skin").gameObject.AddComponent<RobeBodyVariant>();
		string text = (string?)piece["slot"];
		sharedData.m_armorMaterial = null;
		if (text == "Chest" || text == "Legs")
		{
			Texture2D texture2D = bundle.LoadAsset<Texture2D>(id + "_under");
			Texture2D value = bundle.LoadAsset<Texture2D>(id + "_under_n");
			Material armorMaterial = prefab.GetComponent<ItemDrop>().m_itemData.m_shared.m_armorMaterial;
			if (texture2D == null || armorMaterial == null)
			{
				throw new InvalidDataException("Missing masked body material: " + id);
			}
			Material material = new Material(armorMaterial)
			{
				name = id + "_body"
			};
			string text2 = ((text == "Chest") ? "_Chest" : "_Legs");
			material.SetTexture(text2 + "Tex", texture2D);
			material.SetTexture(text2 + "BumpMap", value);
			if (material.HasProperty(text2 + "Metal"))
			{
				material.SetTexture(text2 + "Metal", null);
			}
			sharedData.m_armorMaterial = material;
		}
		component.m_itemData.m_shared = sharedData;
		component.m_itemData.m_dropPrefab = gameObject2;
		component.m_itemData.m_quality = 1;
		component.m_itemData.m_stack = 1;
		component.m_itemData.m_durability = sharedData.m_maxDurability;
		ArmorPresentation.Apply(gameObject2, gameObject2.transform.Find("log"), ArmorPresentation.GroundStyle.Robe);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject2, fixReference: false)))
		{
			throw new InvalidOperationException("Item registration rejected: " + id);
		}
	}

	internal static void AddWords(Localization loc, string language)
	{
		foreach (var profile in Profiles) ArmorWords.AddProfile(loc, language, profile);
	}
}
