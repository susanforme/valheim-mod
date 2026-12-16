using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using HypnoCode.ItemKit;
using HypnoCode.Sea;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class SeaCargo
{
	[HarmonyPatch(typeof(ItemDrop), "Awake")]
	internal static class Awake
	{
		private static void Postfix(ItemDrop __instance)
		{
			try
			{
				string prefabName = Utils.GetPrefabName(__instance.gameObject);
				if (prefabName == "IT_SeaPackage" || prefabName == "IT_SeaBarrel")
				{
					Name(__instance);
				}
			}
			catch (Exception ex)
			{
				ImmersiveTrader.Plugin.Log.LogWarning("Sea contract cargo: " + ex.Message);
			}
		}
	}

	internal const string Package = "IT_SeaPackage";

	internal const string Barrel = "IT_SeaBarrel";

	private static readonly List<ItemDrop> lying = new List<ItemDrop>();

	internal static void Register()
	{
		PrefabManager.OnVanillaPrefabsAvailable -= Register;
		try
		{
			Make("IT_SeaPackage", Tr.T("Sea Package"), "CargoCrate", 0.7f, 0);
			Make("IT_SeaBarrel", Tr.T("Sea Barrel"), "barrell", 0.8f, 1);
		}
		catch (Exception ex)
		{
			ImmersiveTrader.Plugin.Log.LogError("Sea contract cargo could not be made: " + ex);
		}
	}

	private static void Make(string id, string name, string look, float scale, int icon)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Wood");
		GameObject prefab2 = PrefabManager.Instance.GetPrefab(look);
		if (prefab == null || prefab2 == null)
		{
			throw new InvalidOperationException("the game has no Wood or no " + look);
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab(id, prefab);
		ItemDrop.ItemData.SharedData sharedData = Stats.Copy(prefab.GetComponent<ItemDrop>().m_itemData.m_shared);
		ItemDrop component = gameObject.GetComponent<ItemDrop>();
		component.m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		component.m_autoDestroy = false;
		sharedData.m_name = name;
		sharedData.m_description = Tr.T("The cargo of a sea contract. Take it back to the notice board.");
		sharedData.m_itemType = ItemDrop.ItemData.ItemType.Material;
		sharedData.m_maxStackSize = 1;
		sharedData.m_weight = 10f;
		sharedData.m_value = 0;
		ItemKit.Apply(sharedData, id, ItemRole.Quest);
		Sprite sprite = CargoPresentation.ContainerSprite(icon);
		if (sprite != null)
		{
			sharedData.m_icons = new Sprite[1] { sprite };
		}
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			componentsInChildren[i].enabled = false;
		}
		GameObject gameObject2 = new GameObject("cargo");
		gameObject2.layer = gameObject.layer;
		gameObject2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		gameObject2.transform.localScale = Vector3.one * scale;
		LODGroup component2 = prefab2.GetComponent<LODGroup>();
		foreach (MeshRenderer item in (component2 != null) ? component2.GetLODs()[0].renderers.OfType<MeshRenderer>().ToList() : prefab2.GetComponentsInChildren<MeshRenderer>(includeInactive: true).ToList())
		{
			MeshFilter component3 = item.GetComponent<MeshFilter>();
			if (!(component3 == null) && !(component3.sharedMesh == null))
			{
				GameObject gameObject3 = new GameObject(item.name);
				gameObject3.layer = gameObject.layer;
				gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
				gameObject3.transform.localPosition = prefab2.transform.InverseTransformPoint(item.transform.position);
				gameObject3.transform.localRotation = Quaternion.Inverse(prefab2.transform.rotation) * item.transform.rotation;
				gameObject3.transform.localScale = item.transform.lossyScale;
				gameObject3.AddComponent<MeshFilter>().sharedMesh = component3.sharedMesh;
				gameObject3.AddComponent<MeshRenderer>().sharedMaterials = item.sharedMaterials;
			}
		}
		Collider[] componentsInChildren2 = gameObject.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		BoxCollider boxCollider = gameObject.AddComponent<BoxCollider>();
		boxCollider.center = new Vector3(0f, 0.3f, 0f);
		boxCollider.size = new Vector3(0.8f, 0.6f, 0.8f);
		if (!ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false)))
		{
			throw new InvalidOperationException("Registration rejected: " + id);
		}
	}

	internal static void Name(ItemDrop drop)
	{
		ZNetView zNetView = ((drop != null) ? drop.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid() || drop.m_itemData == null)
		{
			return;
		}
		string text = zNetView.GetZDO().GetString(SeaNames.Key("contract"));
		if (text.Length != 0)
		{
			drop.m_itemData.m_customData["it_sea"] = text;
			if (!lying.Contains(drop))
			{
				lying.Add(drop);
			}
		}
	}

	internal static bool Lies(string key)
	{
		lying.RemoveAll((ItemDrop d) => d == null);
		return lying.Any((ItemDrop d) => d.m_itemData.m_customData.TryGetValue("it_sea", out var value) && value == key);
	}
}
