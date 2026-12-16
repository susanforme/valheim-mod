using System;
using System.Linq;
using HypnoCode.ItemKit;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class VioletRaven
{
	private static AssetBundle bundle;

	private static bool started;

	private static bool registered;

	internal static void Start()
	{
		if (!started)
		{
			started = true;
			PrefabManager.OnVanillaPrefabsAvailable += Register;
		}
	}

	internal static void Stop()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		started = false;
	}

	private static void Register()
	{
		if (registered)
		{
			return;
		}
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		try
		{
			bundle = ExternalAssets.File("violetravenarmor", "VioletRavenHatVisual");
			if (bundle == null)
			{
				throw new InvalidOperationException("Required violetravenarmor AssetBundle is absent or invalid; no items registered.");
			}
			string[] array = new string[3] { "VioletRavenHat", "VioletRavenChest", "VioletRavenLegs" };
			string[] array2 = new string[3] { "HelmetMage", "ArmorMageChest", "ArmorMageLegs" };
			string[] array3 = new string[3] { "Violet Raven hat", "Violet Raven robe", "Violet Raven boots" };
			GameObject[] array4 = array.Select((string id) => bundle.LoadAsset<GameObject>(id + "Visual")).ToArray();
			Mesh[] array5 = array.Select((string id) => bundle.LoadAsset<Mesh>(id + "Drop")).ToArray();
			if (array5.Any((Mesh m) => m == null))
			{
				throw new InvalidOperationException("Ground display meshes are missing.");
			}
			if (array4.Any((GameObject v) => v == null))
			{
				throw new InvalidOperationException("One or more Violet Raven visual prefabs are missing.");
			}
			Texture2D texture2D = bundle.LoadAsset<Texture2D>("Raven_ChestTex");
			Texture2D texture2D2 = bundle.LoadAsset<Texture2D>("Raven_LegsTex");
			Texture2D texture2D3 = bundle.LoadAsset<Texture2D>("Raven_LegsBump");
			if (texture2D == null || texture2D2 == null || texture2D3 == null)
			{
				throw new InvalidOperationException("Body coverage textures are missing.");
			}
			GameObject prefab = PrefabManager.Instance.GetPrefab("HelmetPointyHat");
			if (prefab == null)
			{
				throw new InvalidOperationException("HelmetPointyHat reference unavailable.");
			}
			ItemDrop.ItemData.SharedData shared = prefab.GetComponent<ItemDrop>().m_itemData.m_shared;
			Sprite[] array6 = array.Select((string id) => bundle.LoadAsset<Sprite>(id + "Icon")).ToArray();
			if (array6.Any((Sprite icon) => icon == null))
			{
				throw new InvalidOperationException("Raven inventory sprites are missing.");
			}
			for (int num = 0; num < array.Length; num++)
			{
				CustomItem customItem = new CustomItem(ArmorIds.Prefab(array[num]), array2[num]);
				GameObject itemPrefab = customItem.ItemPrefab;
				ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
				component.m_itemData = component.m_itemData.Clone();
				ItemDrop.ItemData.SharedData sharedData = Stats.Copy(component.m_itemData.m_shared);
				component.m_itemData.m_shared = sharedData;
				component.m_itemData.m_dropPrefab = itemPrefab;
				sharedData.m_icons = new Sprite[1] { array6[num] };
				SetPerks.Apply(sharedData, array[num]);
				if (num == 0)
				{
					sharedData.m_helmetHideHair = shared.m_helmetHideHair;
					sharedData.m_helmetHideBeard = shared.m_helmetHideBeard;
					Plugin.Log.LogInfo("VioletRavenHat hair=" + sharedData.m_helmetHideHair.ToString() + " beard=" + sharedData.m_helmetHideBeard);
				}
				Plugin.Log.LogInfo(array[num] + ": armor=" + sharedData.m_armor + " eitrRegen=" + sharedData.m_eitrRegenModifier + " movement=" + sharedData.m_movementModifier);
				SkinnedMeshRenderer skinnedMeshRenderer = itemPrefab.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true).FirstOrDefault();
				Shader shader = ((skinnedMeshRenderer != null && skinnedMeshRenderer.sharedMaterial != null) ? skinnedMeshRenderer.sharedMaterial.shader : Shader.Find("Custom/Creature"));
				if (shader == null)
				{
					throw new InvalidOperationException("Valheim garment shader unavailable.");
				}
				Transform[] array7 = itemPrefab.transform.Cast<Transform>().ToArray();
				foreach (Transform transform in array7)
				{
					if (transform.name.StartsWith("attach_", StringComparison.Ordinal))
					{
						UnityEngine.Object.DestroyImmediate(transform.gameObject);
					}
				}
				GameObject gameObject = UnityEngine.Object.Instantiate(array4[num], itemPrefab.transform, worldPositionStays: false);
				gameObject.name = "attach_skin";
				gameObject.SetActive(value: false);
				if (num == 1)
				{
					gameObject.AddComponent<NomadCapeCollisionProfile>();
				}
				SkinnedMeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
				foreach (SkinnedMeshRenderer skinnedMeshRenderer2 in componentsInChildren)
				{
					if (skinnedMeshRenderer2.sharedMesh == null || skinnedMeshRenderer2.sharedMesh.bindposes.Length != 53)
					{
						throw new InvalidOperationException("Invalid player binding in " + array[num]);
					}
					Material[] materials = skinnedMeshRenderer2.materials;
					foreach (Material material in materials)
					{
						material.shader = shader;
						if (material.HasProperty("_Cull"))
						{
							material.SetFloat("_Cull", 0f);
						}
						material.EnableKeyword("_TWOSIDEDNORMALS_ON");
						Plugin.Log.LogInfo(array[num] + ": garment " + material.shader.name + " Cull=" + (material.HasProperty("_Cull") ? material.GetFloat("_Cull").ToString() : "absent"));
					}
				}
				MeshRenderer[] componentsInChildren2 = itemPrefab.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
				for (int num2 = 0; num2 < componentsInChildren2.Length; num2++)
				{
					UnityEngine.Object.DestroyImmediate(componentsInChildren2[num2]);
				}
				GameObject gameObject2 = new GameObject("VioletRavenGroundDisplay");
				gameObject2.transform.SetParent(itemPrefab.transform, worldPositionStays: false);
				gameObject2.AddComponent<MeshFilter>().sharedMesh = array5[num];
				gameObject2.AddComponent<MeshRenderer>().sharedMaterials = gameObject.GetComponentInChildren<SkinnedMeshRenderer>(includeInactive: true).sharedMaterials;
				if (num > 0)
				{
					sharedData.m_armorMaterial = new Material(sharedData.m_armorMaterial);
					string text = ((num == 1) ? "_Chest" : "_Legs");
					sharedData.m_armorMaterial.SetTexture(text + "Tex", (num == 1) ? texture2D : texture2D2);
					sharedData.m_armorMaterial.SetTexture(text + "BumpMap", (num == 2) ? texture2D3 : null);
					sharedData.m_armorMaterial.SetTexture(text + "Metal", null);
				}
				sharedData.m_name = array3[num];
				sharedData.m_description = "Mistlands mage set for TestDung. Eitr-weave base statistics.";
				ArmorPresentation.Apply(itemPrefab, gameObject2.transform, ArmorPresentation.GroundStyle.Mage);
				if (!ItemManager.Instance.AddItem(customItem))
				{
					throw new InvalidOperationException("Item registration rejected: " + array[num]);
				}
				Plugin.Log.LogInfo("Registered " + array[num]);
			}
			registered = true;
			Plugin.Log.LogInfo("Violet Raven: 3/3 items registered inside TestDung (external AssetBundle)");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogError("Violet Raven registration failed: " + ex);
		}
	}
}
