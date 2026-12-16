using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using HypnoCode;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipRepairKit
{
	[HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
	internal static class RightHandPatch
	{
		private static void Postfix(VisEquipment __instance)
		{
			try
			{
				ReconcileHand(__instance);
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "kit.hand", "Ship repair kit: the plank in the other hand: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLeftHandEquipped")]
	internal static class LeftHandPatch
	{
		private static void Postfix(VisEquipment __instance)
		{
			try
			{
				ReconcileHand(__instance);
			}
			catch (Exception ex)
			{
				LogLimit.Warn(Plugin.Log, "kit.hand", "Ship repair kit: the plank in the other hand: " + ex.Message);
			}
		}
	}

	[HarmonyPatch(typeof(WearNTear), "Highlight")]
	internal static class HighlightPatch
	{
		private static bool Prefix(WearNTear __instance)
		{
			if (KitInHand())
			{
				return __instance.GetComponent<Ship>() != null;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(Player), "CheckCanRemovePiece")]
	internal static class NoStationPatch
	{
		private static bool Prefix(ref bool __result)
		{
			if (!KitInHand())
			{
				return true;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Hud), "TogglePieceSelection")]
	internal static class NoPanelPatch
	{
		private static bool Prefix()
		{
			return !KitInHand();
		}
	}

	[HarmonyPatch(typeof(Player), "Repair", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(Piece)
	})]
	internal static class RepairPatch
	{
		private static bool Prefix(Player __instance, ItemDrop.ItemData toolItem, out float __state)
		{
			__state = -1f;
			if (!IsKit(toolItem))
			{
				return true;
			}
			Piece hoveringPiece = __instance.GetHoveringPiece();
			if (hoveringPiece == null || hoveringPiece.GetComponent<Ship>() == null)
			{
				return false;
			}
			WearNTear component = hoveringPiece.GetComponent<WearNTear>();
			if (component != null)
			{
				__state = component.GetHealthPercentage();
			}
			return true;
		}

		private static void Postfix(Player __instance, ItemDrop.ItemData toolItem, float __state)
		{
			if (__state < 0f || !IsKit(toolItem))
			{
				return;
			}
			WearNTear wearNTear = __instance.GetHoveringPiece()?.GetComponent<WearNTear>();
			if (!(wearNTear == null) && !(wearNTear.GetHealthPercentage() <= __state + 0.0001f))
			{
				if (toolItem.m_stack <= 1)
				{
					__instance.UnequipItem(toolItem, triggerEquipEffects: false);
				}
				__instance.GetInventory().RemoveOneItem(toolItem);
			}
		}
	}

	internal const int Reputation = 2;

	internal static readonly (string Prefab, int Amount)[] Cost = new (string, int)[4]
	{
		("FineWood", 20),
		("BronzeNails", 15),
		("Resin", 10),
		("SurtlingCore", 1)
	};

	private const int StackSize = 10;

	internal const float PlankLength = 1.15f;

	internal const float NailsLength = 0.7f;

	internal const float PlankYaw = 38f;

	internal const float NailsRise = 0.4f;

	internal const float HammerSink = 0.15f;

	private static readonly FieldInfo RightItem = AccessTools.Field(typeof(Humanoid), "m_rightItem");

	private static Transform? HandPlankSource;

	private static float HandPlankScale = 1f;

	private static Quaternion HandRotation = Quaternion.identity;

	private const string HandPlankName = "IT_KitPlankInHand";

	private static readonly int KitHash = "IT_ShipRepairKit".GetStableHashCode();

	private static readonly FieldInfo CurrentRightHash = AccessTools.Field(typeof(VisEquipment), "m_currentRightItemHash");

	private static readonly FieldInfo CurrentLeftHash = AccessTools.Field(typeof(VisEquipment), "m_currentLeftItemHash");

	internal static bool IsKit(ItemDrop.ItemData? item)
	{
		if (item?.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name == "IT_ShipRepairKit";
		}
		return false;
	}

	private static bool KitInHand()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && RightItem != null)
		{
			return IsKit(RightItem.GetValue(localPlayer) as ItemDrop.ItemData);
		}
		return false;
	}

	internal static bool Register()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Hammer");
		ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
		if (prefab == null || itemDrop == null)
		{
			Plugin.Log.LogError("Ship repair kit: the hammer to copy is missing.");
			return false;
		}
		GameObject gameObject = PrefabManager.Instance.CreateClonedPrefab("IT_ShipRepairKit", prefab);
		ItemDrop.ItemData.SharedData shared = itemDrop.m_itemData.m_shared;
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(shared));
		}
		gameObject.GetComponent<ItemDrop>().m_itemData = new ItemDrop.ItemData
		{
			m_shared = sharedData,
			m_dropPrefab = gameObject
		};
		sharedData.m_name = Tr.T("Ship repair kit");
		sharedData.m_description = Tr.T("Planks, nails and a hammer tied in one bundle. Hold it like the hammer: it mends ships only, one kit for each repair.");
		sharedData.m_maxStackSize = 10;
		sharedData.m_maxQuality = 1;
		sharedData.m_useDurability = false;
		sharedData.m_value = 0;
		PieceTable pieceTable = MakeTable(shared.m_buildPieces);
		if (pieceTable == null)
		{
			Plugin.Log.LogError("Ship repair kit: the hammer has no repair piece.");
			return false;
		}
		sharedData.m_buildPieces = pieceTable;
		ItemKit.Apply(sharedData, "IT_ShipRepairKit", ItemRole.Loot);
		Sprite sprite = EmbeddedAssets.LoadSprite("ImmersiveTrader.Assets.ShipRepairKit.png", "IT_ShipRepairKit", TextureWrapMode.Clamp, "The ship repair kit's picture is missing.", missingIsError: true, mipmaps: false, FilterMode.Bilinear);
		if (sprite != null)
		{
			sharedData.m_icons = new Sprite[1] { sprite };
		}
		try
		{
			BuildModel(gameObject);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Ship repair kit: the model on the ground could not be put together: " + ex.Message);
		}
		return ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false));
	}

	private static PieceTable? MakeTable(PieceTable? source)
	{
		GameObject gameObject = ((source != null) ? source.m_pieces.FirstOrDefault((GameObject p) => p != null && p.GetComponent<Piece>() != null && p.GetComponent<Piece>().m_repairPiece) : null);
		if (source == null || gameObject == null)
		{
			return null;
		}
		GameObject gameObject2 = new GameObject("IT_ShipRepairKitPieceTable");
		gameObject2.SetActive(value: false);
		UnityEngine.Object.DontDestroyOnLoad(gameObject2);
		PieceTable pieceTable = gameObject2.AddComponent<PieceTable>();
		Piece.PieceCategory pieceCategory = gameObject.GetComponent<Piece>().m_category;
		if (pieceCategory == Piece.PieceCategory.All || pieceCategory == Piece.PieceCategory.Max)
		{
			pieceCategory = Piece.PieceCategory.Misc;
		}
		int num = source.m_categories.IndexOf(pieceCategory);
		pieceTable.m_pieces = new List<GameObject> { gameObject };
		pieceTable.m_categories = new List<Piece.PieceCategory> { pieceCategory };
		pieceTable.m_categoryLabels = new List<string> { (num >= 0 && num < source.m_categoryLabels.Count) ? source.m_categoryLabels[num] : "$piece_category_misc" };
		pieceTable.m_canRemovePieces = false;
		pieceTable.m_canRemoveFeasts = false;
		pieceTable.m_skill = source.m_skill;
		pieceTable.m_hideAdvancedMenu = true;
		return pieceTable;
	}

	private static Bounds BoundsIn(Mesh mesh, Matrix4x4 toRoot)
	{
		Bounds bounds = mesh.bounds;
		Bounds result = new Bounds(toRoot.MultiplyPoint3x4(bounds.center), Vector3.zero);
		for (int i = 0; i < 8; i++)
		{
			result.Encapsulate(toRoot.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, new Vector3(((i & 1) != 0) ? 1 : (-1), ((i & 2) != 0) ? 1 : (-1), ((i & 4) != 0) ? 1 : (-1)))));
		}
		return result;
	}

	private static Vector3 Axis(int i)
	{
		return i switch
		{
			1 => Vector3.up,
			0 => Vector3.right,
			_ => Vector3.forward,
		};
	}

	private static GameObject Part(Transform root, string name, Transform source, float scale, bool lay)
	{
		MeshFilter component = source.GetComponent<MeshFilter>();
		MeshRenderer component2 = source.GetComponent<MeshRenderer>();
		Transform transform = new GameObject(name).transform;
		transform.SetParent(root, worldPositionStays: false);
		GameObject gameObject = new GameObject("mesh");
		gameObject.transform.SetParent(transform, worldPositionStays: false);
		gameObject.AddComponent<MeshFilter>().sharedMesh = component.sharedMesh;
		gameObject.AddComponent<MeshRenderer>().sharedMaterials = component2.sharedMaterials;
		Bounds bounds = component.sharedMesh.bounds;
		Quaternion quaternion = Quaternion.identity;
		if (lay)
		{
			float[] size = new float[3]
			{
				bounds.size.x,
				bounds.size.y,
				bounds.size.z
			};
			int[] array = new int[3] { 0, 1, 2 }.OrderByDescending((int i) => size[i]).ToArray();
			Vector3 rhs = Axis(array[0]);
			Vector3 vector = Axis(array[1]);
			Vector3 vector2 = Axis(array[2]);
			if (Vector3.Dot(Vector3.Cross(vector2, vector), rhs) < 0f)
			{
				vector = -vector;
			}
			quaternion = Quaternion.Inverse(Quaternion.LookRotation(vector, vector2));
		}
		gameObject.transform.localRotation = quaternion;
		gameObject.transform.localScale = Vector3.one * scale;
		gameObject.transform.localPosition = -(quaternion * bounds.center) * scale;
		return transform.gameObject;
	}

	private static void BuildModel(GameObject kit)
	{
		Transform transform = PrefabManager.Instance.GetPrefab("FineWood")?.transform.Find("attach");
		Transform transform2 = PrefabManager.Instance.GetPrefab("BronzeNails")?.transform.Find("model");
		Transform transform3 = kit.transform.Find("attach/hammer");
		if (transform == null || transform2 == null || transform3 == null)
		{
			throw new InvalidOperationException("a model to copy is missing");
		}
		Transform transform4 = kit.transform;
		MeshRenderer component = transform3.GetComponent<MeshRenderer>();
		component.sharedMaterials = component.sharedMaterials.Select(Oak).ToArray();
		Bounds bounds = BoundsIn(transform3.GetComponent<MeshFilter>().sharedMesh, transform4.worldToLocalMatrix * transform3.localToWorldMatrix);
		float num = Mathf.Max(bounds.size.x, bounds.size.z);
		Bounds bounds2 = transform.GetComponent<MeshFilter>().sharedMesh.bounds;
		float num2 = 1.15f * num / Mathf.Max(bounds2.size.x, bounds2.size.y, bounds2.size.z);
		HandPlankSource = transform;
		HandPlankScale = num2;
		Transform transform5 = kit.transform.Find("attach");
		if (transform5 != null)
		{
			Bounds bounds3 = BoundsIn(transform3.GetComponent<MeshFilter>().sharedMesh, transform5.worldToLocalMatrix * transform3.localToWorldMatrix);
			float[] handSize = new float[3]
			{
				bounds3.size.x,
				bounds3.size.y,
				bounds3.size.z
			};
			int[] array = new int[3] { 0, 1, 2 }.OrderByDescending((int i) => handSize[i]).ToArray();
			HandRotation = Quaternion.LookRotation(Vector3.Cross(Axis(array[0]), Axis(array[2])), Axis(array[2]));
		}
		GameObject gameObject = Part(transform4, "IT_KitPlank", transform, num2, lay: true);
		float num3 = Mathf.Min(bounds2.size.x, bounds2.size.y, bounds2.size.z) * num2;
		Bounds bounds4 = transform2.GetComponent<MeshFilter>().sharedMesh.bounds;
		float num4 = 0.7f * num / Mathf.Max(bounds4.size.x, bounds4.size.z);
		GameObject gameObject2 = Part(transform4, "IT_KitNails", transform2, num4, lay: false);
		float num5 = bounds4.size.y * num4;
		float num6 = bounds.min.y + 0.15f * num3;
		float num7 = num6 - num3 + 0.4f * num5;
		gameObject.transform.localPosition = new Vector3(bounds.center.x, num6 - num3 / 2f, bounds.center.z);
		gameObject.transform.localRotation = Quaternion.Euler(0f, 38f, 0f);
		gameObject.transform.localScale = new Vector3(-1f, 1f, 1f);
		gameObject2.transform.localPosition = new Vector3(bounds.center.x, num7 - num5 / 2f, bounds.center.z);
		Bounds bounds5 = bounds;
		foreach (MeshFilter item in new GameObject[2] { gameObject, gameObject2 }.Select((GameObject p) => p.GetComponentInChildren<MeshFilter>()))
		{
			bounds5.Encapsulate(BoundsIn(item.sharedMesh, transform4.worldToLocalMatrix * item.transform.localToWorldMatrix));
		}
		BoxCollider componentInChildren = kit.GetComponentInChildren<BoxCollider>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.transform.localPosition = Vector3.zero;
			componentInChildren.transform.localRotation = Quaternion.identity;
			componentInChildren.transform.localScale = Vector3.one;
			componentInChildren.center = bounds5.center;
			componentInChildren.size = bounds5.size;
		}
	}

	private static Material Oak(Material source)
	{
		Material material = new Material(source)
		{
			name = source.name + "_IT_Oak"
		};
		if (material.HasProperty("_Color"))
		{
			material.color = Color.Lerp(material.color, new Color(0.34f, 0.24f, 0.16f, material.color.a), 0.5f) * new Color(0.75f, 0.7f, 0.65f, 1f);
		}
		return material;
	}

	internal static void ReconcileHand(VisEquipment vis)
	{
		Transform transform = ((vis != null) ? vis.m_leftHand : null);
		if (transform == null || CurrentRightHash == null || CurrentLeftHash == null)
		{
			return;
		}
		bool num = HandPlankSource != null && (int)CurrentRightHash.GetValue(vis) == KitHash && (int)CurrentLeftHash.GetValue(vis) == 0;
		Transform transform2 = transform.Find("IT_KitPlankInHand");
		if (!num)
		{
			if (transform2 != null)
			{
				UnityEngine.Object.Destroy(transform2.gameObject);
			}
		}
		else if (!(transform2 != null))
		{
			GameObject gameObject = Part(transform, "IT_KitPlankInHand", HandPlankSource, HandPlankScale, lay: true);
			gameObject.transform.localRotation = HandRotation;
			gameObject.transform.localPosition = Vector3.zero;
		}
	}
}
