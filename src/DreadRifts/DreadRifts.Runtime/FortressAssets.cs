using System;
using System.Linq;
using DreadRifts.Core;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class FortressAssets
{
	internal const string ItemName = "DreadRifts_FortressBlueprint";
	internal const string RootName = "DreadRifts_Fortress";
	internal const string IdKey = "dr_fortress_id";
	internal const string OwnerKey = "dr_fortress_owner";
	internal const string RunKey = "dr_fortress_run";
	internal const string RevisionKey = "dr_fortress_revision";
	private static GameObject template;
	internal static float Radius { get; private set; }
	internal static Transform[] Doors(GameObject copy, int index)
	{
		return (from node in copy.GetComponentsInChildren<Transform>(includeInactive: true)
			where node.name.StartsWith("Ashlands_Fortress_Gate_Door", StringComparison.Ordinal) && ((!(copy.transform.InverseTransformPoint(node.position).z < 0f)) ? 1 : 0) == index
			select node).ToArray();
	}

	internal static Vector3 GateControlPosition(int index, int side)
	{
		EnsureTemplate();
		GameObject gameObject = template.transform.GetChild(0).gameObject;
		Transform[] array = Doors(gameObject, index);
		Expedition.Require(array.Length != 0, "⟦dr_fortress_unavailable⟧");
		Vector3 zero = Vector3.zero;
		Transform[] array2 = array;
		foreach (Transform transform in array2)
		{
			zero += gameObject.transform.InverseTransformPoint(transform.position);
		}
		zero /= (float)array.Length;
		return new Vector3(zero.x + 2.5f, 1.2f, zero.z + (float)side * 1.8f);
	}

	internal static string GateStateKey(int index)
	{
		return "dr_fortress_gate_open_" + index;
	}

	internal static bool GateIsOpen(ZDO zdo, int index)
	{
		return zdo.GetBool(GateStateKey(index), zdo.GetBool("dr_fortress_open"));
	}

	internal static void Register()
	{
		PrefabManager instance = PrefabManager.Instance;
		GameObject gameObject = instance.CreateClonedPrefab("DreadRifts_FortressBlueprint", "DvergrKey");
		ItemDrop.ItemData.SharedData shared = gameObject.GetComponent<ItemDrop>().m_itemData.m_shared;
		shared.m_maxStackSize = 1;
		shared.m_teleportable = true;
		ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false, new ItemConfig
		{
			Name = "⟦dr_fortress_blueprint⟧",
			Description = "⟦dr_fortress_description⟧",
			Enabled = false
		}));
		GameObject gameObject2 = instance.CreateClonedPrefab("DreadRifts_Fortress", "piece_chest_wood");
		gameObject2.SetActive(value: false);
		Transform[] array = gameObject2.transform.Cast<Transform>().ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(array[i].gameObject);
		}
		foreach (Component item in gameObject2.GetComponents<Component>().Reverse())
		{
			if ((bool)item && !(item is Transform) && !(item is ZNetView))
			{
				UnityEngine.Object.DestroyImmediate(item);
			}
		}
		gameObject2.GetComponent<ZNetView>().m_persistent = true;
		gameObject2.AddComponent<FortressRuntime>();
		instance.AddPrefab(new CustomPrefab(gameObject2, fixReference: false));
		gameObject2.SetActive(value: true);
		FortressCargoRuntime.Register();
	}

	internal static bool IsBlueprint(ItemDrop.ItemData item)
	{
		if ((bool)item?.m_dropPrefab)
		{
			return item.m_dropPrefab.name == "DreadRifts_FortressBlueprint";
		}
		return false;
	}

	internal static string Data(ItemDrop.ItemData item, string key)
	{
		if (item == null || !item.m_customData.TryGetValue(key, out var value))
		{
			return "";
		}
		return value;
	}

	internal static ItemPayload Blueprint(long owner, string run, string id)
	{
		EnsureTemplate();
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab("DreadRifts_FortressBlueprint");
		Expedition.Require(itemPrefab, "⟦dr_fortress_unavailable⟧");
		ItemDrop.ItemData itemData = itemPrefab.GetComponent<ItemDrop>().m_itemData.Clone();
		itemData.m_dropPrefab = itemPrefab;
		itemData.m_stack = 1;
		itemData.m_customData["dr_fortress_id"] = id;
		itemData.m_customData["dr_fortress_run"] = run;
		itemData.m_customData["dr_fortress_owner"] = owner.ToString();
		return NativeItems.Encode(itemData);
	}

	internal static GameObject Copy(Transform parent)
	{
		EnsureTemplate();
		GameObject gameObject = UnityEngine.Object.Instantiate(template.transform.GetChild(0).gameObject, parent);
		gameObject.name = "CharredFortress";
		gameObject.SetActive(value: true);
		return gameObject;
	}

	internal static void EnsureTemplate()
	{
		if ((bool)template)
		{
			return;
		}
		ZoneSystem.ZoneLocation location = ZoneManager.Instance.GetZoneLocation("CharredFortress");
		Expedition.Require(location != null, "⟦dr_fortress_unavailable⟧");
		location.m_prefab.Load();
		GameObject gameObject = null;
		try
		{
			gameObject = new GameObject("DreadRifts fortress template");
			gameObject.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(gameObject);
			GameObject gameObject2 = UnityEngine.Object.Instantiate(location.m_prefab.Asset, gameObject.transform);
			gameObject2.transform.localPosition = Vector3.zero;
			gameObject2.transform.localRotation = Quaternion.identity;
			Prune(gameObject2);
			gameObject2.SetActive(value: true);
			foreach (MonoBehaviour item in gameObject2.GetComponentsInChildren<MonoBehaviour>(includeInactive: true).Reverse())
			{
				if ((bool)item)
				{
					UnityEngine.Object.DestroyImmediate(item);
				}
			}
			ParticleSystem[] componentsInChildren = gameObject2.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem in componentsInChildren)
			{
				if ((bool)particleSystem)
				{
					UnityEngine.Object.DestroyImmediate(particleSystem.gameObject);
				}
			}
			Rigidbody[] componentsInChildren2 = gameObject2.GetComponentsInChildren<Rigidbody>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
			}
			Animator[] componentsInChildren3 = gameObject2.GetComponentsInChildren<Animator>(includeInactive: true);
			for (int i = 0; i < componentsInChildren3.Length; i++)
			{
				UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
			}
			Collider[] componentsInChildren4 = gameObject2.GetComponentsInChildren<Collider>(includeInactive: true);
			for (int i = 0; i < componentsInChildren4.Length; i++)
			{
				componentsInChildren4[i].gameObject.layer = LayerMask.NameToLayer("piece");
			}
			Radius = 0f;
			MeshFilter[] componentsInChildren5 = gameObject2.GetComponentsInChildren<MeshFilter>(includeInactive: true);
			foreach (MeshFilter meshFilter in componentsInChildren5)
			{
				if ((bool)meshFilter.sharedMesh)
				{
					Bounds bounds = meshFilter.sharedMesh.bounds;
					for (int j = 0; j < 8; j++)
					{
						Vector3 vector = gameObject.transform.InverseTransformPoint(meshFilter.transform.TransformPoint(bounds.center + Vector3.Scale(bounds.extents, new Vector3(((j & 1) != 0) ? 1 : (-1), ((j & 2) != 0) ? 1 : (-1), ((j & 4) != 0) ? 1 : (-1)))));
						Radius = Mathf.Max(Radius, new Vector2(vector.x, vector.z).magnitude);
					}
				}
			}
			Expedition.Require(Radius > 8f && Radius < 70f && gameObject2.GetComponentsInChildren<MeshFilter>(includeInactive: true).Length > 10, "⟦dr_fortress_unavailable⟧");
			Radius = Mathf.Ceil(Radius + 1f);
			gameObject.AddComponent<ArenaAssetLease>().Release = () =>
			{
				location.m_prefab.Release();
			};
			template = gameObject;
		}
		catch
		{
			if ((bool)gameObject)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
			location.m_prefab.Release();
			throw;
		}
	}

	private static void Prune(GameObject copy)
	{
		foreach (Transform item in copy.GetComponentsInChildren<Transform>(includeInactive: true).Reverse())
		{
			if ((bool)item && !(item == copy.transform))
			{
				string text = item.name.ToLowerInvariant();
				if ((bool)item.GetComponent<Character>() || (bool)item.GetComponent<CreatureSpawner>() || (bool)item.GetComponent<SpawnArea>() || (bool)item.GetComponent<Aoe>() || (bool)item.GetComponent<Container>() || (bool)item.GetComponent<Pickable>() || text.Contains("charredfortress_lod") || text.Contains("spawner"))
				{
					UnityEngine.Object.DestroyImmediate(item.gameObject);
				}
			}
		}
		string[] array = new string[8] { "fort/room (8)", "fort/room (9)", "fort/Vegvisir_Fader", "fort/Charred_altar_bellfragment", "gravestones", "gravestones_outside", "moltencore", "Music_Ashlands_Fortress" };
		foreach (string n in array)
		{
			Transform transform = copy.transform.Find(n);
			if ((bool)transform)
			{
				UnityEngine.Object.DestroyImmediate(transform.gameObject);
			}
		}
		Transform transform2 = copy.transform.Find("fort/gate");
		if ((bool)transform2)
		{
			Transform[] array2 = transform2.Cast<Transform>().ToArray();
			foreach (Transform transform3 in array2)
			{
				Vector3 vector = copy.transform.InverseTransformPoint(transform3.position);
				if (new Vector2(vector.x, vector.z).magnitude < 9f)
				{
					UnityEngine.Object.DestroyImmediate(transform3.gameObject);
				}
			}
		}
		foreach (ZNetView item2 in copy.GetComponentsInChildren<ZNetView>(includeInactive: true).Reverse())
		{
			if ((bool)item2 && !(item2.gameObject == copy))
			{
				Vector3 vector2 = copy.transform.InverseTransformPoint(item2.transform.position);
				if (new Vector2(vector2.x, vector2.z).magnitude < 7f && vector2.y > 0.1f)
				{
					UnityEngine.Object.DestroyImmediate(item2.gameObject);
				}
			}
		}
		WearNTear[] componentsInChildren = copy.GetComponentsInChildren<WearNTear>(includeInactive: true);
		foreach (WearNTear wearNTear in componentsInChildren)
		{
			if ((bool)wearNTear.m_new)
			{
				wearNTear.m_new.SetActive(value: true);
			}
			if ((bool)wearNTear.m_worn && wearNTear.m_worn != wearNTear.m_new)
			{
				UnityEngine.Object.DestroyImmediate(wearNTear.m_worn);
			}
			if ((bool)wearNTear.m_broken && wearNTear.m_broken != wearNTear.m_new)
			{
				UnityEngine.Object.DestroyImmediate(wearNTear.m_broken);
			}
		}
	}
}
