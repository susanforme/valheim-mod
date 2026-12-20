using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Common;
using EpicLoot.LegendarySystem;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot;

[HarmonyPatch]
public static class VisEquipment_Patch
{
	public enum ItemSettingSlot
	{
		None,
		Helmet,
		LeftHand,
		RightHand,
		Armor
	}

	public static ItemSettingSlot AttachingItemSlot = ItemSettingSlot.None;

	private static readonly ConditionalWeakTable<Player, Dictionary<string, GameObject>> AttachedPlayerFx = new ConditionalWeakTable<Player, Dictionary<string, GameObject>>();

	[HarmonyPatch(typeof(VisEquipment), "SetLeftHandEquipped")]
	[HarmonyPrefix]
	public static void SetLeftHandEquiped_Prefix()
	{
		AttachingItemSlot = ItemSettingSlot.LeftHand;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetLeftHandEquipped")]
	[HarmonyPostfix]
	public static void SetLeftHandEquiped_Postfix()
	{
		AttachingItemSlot = ItemSettingSlot.None;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
	[HarmonyPrefix]
	public static void SetRightHandEquiped_Prefix()
	{
		AttachingItemSlot = ItemSettingSlot.RightHand;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetRightHandEquipped")]
	[HarmonyPostfix]
	public static void SetRightHandEquiped_Postfix()
	{
		AttachingItemSlot = ItemSettingSlot.None;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetHelmetEquipped")]
	[HarmonyPrefix]
	public static void SetHelmetEquiped_Prefix()
	{
		AttachingItemSlot = ItemSettingSlot.Helmet;
	}

	[HarmonyPatch(typeof(VisEquipment), "SetHelmetEquipped")]
	[HarmonyPostfix]
	public static void SetHelmetEquiped_Postfix()
	{
		AttachingItemSlot = ItemSettingSlot.None;
	}

	[HarmonyPatch(typeof(VisEquipment), "AttachItem")]
	[HarmonyPostfix]
	public static void AttachItem_Postfix(VisEquipment __instance, GameObject __result, int itemHash)
	{
		if (CanCreateEffect(__instance, itemHash, AttachingItemSlot, out var _, out var equippedItem, out var itemID))
		{
			SetTextureOverrides(__instance, new List<GameObject> { __result }, itemID, equippedItem);
			SetItemFx(__result, equippedItem);
		}
	}

	[HarmonyPatch(typeof(VisEquipment), "AttachArmor")]
	[HarmonyPostfix]
	public static void AttachArmor_Postfix(VisEquipment __instance, List<GameObject> __result, int itemHash)
	{
		if (CanCreateEffect(__instance, itemHash, ItemSettingSlot.Armor, out var _, out var equippedItem, out var itemID))
		{
			SetTextureOverrides(__instance, __result, itemID, equippedItem);
		}
	}

	private static void SetItemFx(GameObject __result, ItemDrop.ItemData equippedItem)
	{
		string equipFxName = GetEquipFxName(equippedItem, out var mode);
		if (mode == FxAttachMode.Player || string.IsNullOrEmpty(equipFxName))
		{
			return;
		}
		GameObject gameObject = EpicLoot.LoadAsset<GameObject>(equipFxName);
		if (!(gameObject == null) && !(__result == null))
		{
			Transform transform = __result.transform;
			Transform transform2 = transform.Find("equiped");
			if (transform2 != null && mode == FxAttachMode.EquipRoot)
			{
				transform = transform2;
			}
			AttachFx(transform, equipFxName, gameObject);
		}
	}

	private static GameObject AttachFx(Transform attachObject, string equipFx, GameObject asset)
	{
		Transform transform = attachObject.Find(equipFx);
		if (transform != null)
		{
			return transform.gameObject;
		}
		bool forceDisableInit = ZNetView.m_forceDisableInit;
		ZNetView.m_forceDisableInit = true;
		GameObject gameObject;
		try
		{
			gameObject = UnityEngine.Object.Instantiate(asset, attachObject, worldPositionStays: false);
		}
		finally
		{
			ZNetView.m_forceDisableInit = forceDisableInit;
		}
		gameObject.name = equipFx;
		if (AudioMan.instance != null)
		{
			AudioMixerMocks.Resolve(gameObject, "Ambient");
		}
		return gameObject;
	}

	private static void SetTextureOverrides(VisEquipment __instance, List<GameObject> __result, string itemID, ItemDrop.ItemData equippedItem)
	{
		GetTexOverrides(itemID, equippedItem, out var mainTexture, out var chestTex, out var legsTex);
		if (!string.IsNullOrEmpty(mainTexture))
		{
			foreach (GameObject item in __result)
			{
				SetMainTextureOnRenderers(item.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true), mainTexture);
				SetMainTextureOnRenderers(item.GetComponentsInChildren<MeshRenderer>(includeInactive: true), mainTexture);
			}
		}
		if (!string.IsNullOrEmpty(chestTex))
		{
			Texture texture = EpicLoot.LoadAsset<Texture>(chestTex);
			if (texture != null)
			{
				__instance.m_bodyModel.material.SetTexture("_ChestTex", texture);
			}
			else
			{
				EpicLoot.LogError("Missing Texture Override Asset: ChestTex=" + chestTex);
			}
		}
		if (!string.IsNullOrEmpty(legsTex))
		{
			Texture texture2 = EpicLoot.LoadAsset<Texture>(legsTex);
			if (texture2 != null)
			{
				__instance.m_bodyModel.material.SetTexture("_LegsTex", texture2);
			}
			else
			{
				EpicLoot.LogError("Missing Texture Override Asset: LegsTex=" + legsTex);
			}
		}
	}

	private static void SetMainTextureOnRenderers(IEnumerable<Renderer> renderers, string mainTexture)
	{
		Texture texture = EpicLoot.LoadAsset<Texture>(mainTexture);
		if (texture != null)
		{
			foreach (Renderer renderer in renderers)
			{
				renderer.material.mainTexture = texture;
			}
			return;
		}
		EpicLoot.LogError("Missing Texture Override Asset: MainTexture=" + mainTexture);
	}

	private static void GetTexOverrides(string itemID, ItemDrop.ItemData equippedItem, out string mainTexture, out string chestTex, out string legsTex)
	{
		mainTexture = null;
		chestTex = null;
		legsTex = null;
		if (equippedItem.IsMagic(out var magicItem) && magicItem.IsUniqueLegendary())
		{
			TextureReplacement textureReplacement = magicItem.GetLegendaryInfo()?.TextureReplacements?.Find((TextureReplacement x) => x.ItemID == itemID);
			if (textureReplacement != null)
			{
				mainTexture = textureReplacement.MainTexture;
				chestTex = textureReplacement.ChestTex;
				legsTex = textureReplacement.LegsTex;
			}
		}
	}

	public static void RefreshPlayerFx(Player player)
	{
		if (player == null)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			string equipFxName = GetEquipFxName(item, out var mode);
			if (mode == FxAttachMode.Player && !string.IsNullOrEmpty(equipFxName))
			{
				hashSet.Add(equipFxName);
			}
		}
		Dictionary<string, GameObject> orCreateValue = AttachedPlayerFx.GetOrCreateValue(player);
		List<string> list = null;
		foreach (KeyValuePair<string, GameObject> item2 in orCreateValue)
		{
			if (!(item2.Value != null) || !hashSet.Contains(item2.Key))
			{
				if (item2.Value != null)
				{
					DestroyFx(item2.Value);
				}
				(list ?? (list = new List<string>())).Add(item2.Key);
			}
		}
		if (list != null)
		{
			foreach (string item3 in list)
			{
				orCreateValue.Remove(item3);
			}
		}
		foreach (string item4 in hashSet)
		{
			if (orCreateValue.ContainsKey(item4))
			{
				continue;
			}
			GameObject gameObject = EpicLoot.LoadAsset<GameObject>(item4);
			if (gameObject == null)
			{
				EpicLoot.LogError("Missing equip fx asset: " + item4);
				continue;
			}
			GameObject gameObject2 = AttachFx(player.transform, item4, gameObject);
			if (gameObject2 != null)
			{
				orCreateValue[item4] = gameObject2;
			}
		}
	}

	private static void DestroyFx(GameObject effect)
	{
		if (ZNetScene.instance != null)
		{
			ZNetScene.instance.Destroy(effect);
		}
		else
		{
			UnityEngine.Object.Destroy(effect);
		}
	}

	public static bool CanCreateEffect(VisEquipment __instance, int itemHash, ItemSettingSlot slot, out Player player, out ItemDrop.ItemData equippedItem, out string itemID)
	{
		equippedItem = null;
		itemID = null;
		player = __instance.GetComponent<Player>();
		if (player == null)
		{
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(itemHash);
		if (itemPrefab == null)
		{
			return false;
		}
		itemID = itemPrefab.name;
		if (itemPrefab.GetComponent<ItemDrop>() == null)
		{
			return false;
		}
		switch (slot)
		{
		case ItemSettingSlot.None:
			equippedItem = null;
			break;
		case ItemSettingSlot.Helmet:
			equippedItem = ((Humanoid)player).m_helmetItem;
			break;
		case ItemSettingSlot.LeftHand:
			equippedItem = ((Humanoid)player).m_leftItem;
			break;
		case ItemSettingSlot.RightHand:
			equippedItem = ((Humanoid)player).m_rightItem;
			break;
		case ItemSettingSlot.Armor:
			equippedItem = FindWornItemByPrefab(player, itemID);
			break;
		default:
			throw new ArgumentOutOfRangeException();
		}
		return equippedItem != null;
	}

	private static ItemDrop.ItemData FindWornItemByPrefab(Player player, string itemID)
	{
		if (string.IsNullOrEmpty(itemID) || itemID == "EL_DummyPrefab")
		{
			return null;
		}
		if (MatchesPrefab(((Humanoid)player).m_chestItem, itemID))
		{
			return ((Humanoid)player).m_chestItem;
		}
		if (MatchesPrefab(((Humanoid)player).m_legItem, itemID))
		{
			return ((Humanoid)player).m_legItem;
		}
		if (MatchesPrefab(((Humanoid)player).m_helmetItem, itemID))
		{
			return ((Humanoid)player).m_helmetItem;
		}
		if (MatchesPrefab(((Humanoid)player).m_shoulderItem, itemID))
		{
			return ((Humanoid)player).m_shoulderItem;
		}
		if (MatchesPrefab(((Humanoid)player).m_utilityItem, itemID))
		{
			return ((Humanoid)player).m_utilityItem;
		}
		if (MatchesPrefab(((Humanoid)player).m_trinketItem, itemID))
		{
			return ((Humanoid)player).m_trinketItem;
		}
		return null;
	}

	private static bool MatchesPrefab(ItemDrop.ItemData item, string itemID)
	{
		if (item != null && item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name == itemID;
		}
		return false;
	}

	public static string GetEquipFxName(ItemDrop.ItemData equippedItem, out FxAttachMode mode)
	{
		if (equippedItem.IsMagic(out var magicItem))
		{
			if (magicItem.IsUniqueLegendary())
			{
				if (!string.IsNullOrEmpty(magicItem.GetLegendaryInfo()?.EquipFx))
				{
					mode = FxAttachMode.EquipRoot;
					return magicItem.GetLegendaryInfo().EquipFx;
				}
			}
			else
			{
				string firstEquipEffect = magicItem.GetFirstEquipEffect(out mode);
				if (!string.IsNullOrEmpty(firstEquipEffect))
				{
					return firstEquipEffect;
				}
			}
		}
		mode = FxAttachMode.None;
		return null;
	}

	[HarmonyPatch(typeof(Humanoid), "EquipItem")]
	[HarmonyPostfix]
	public static void EquipItem_Postfix(Humanoid __instance, bool __result, ItemDrop.ItemData item)
	{
		if (!__result || __instance == null || __instance.m_visEquipment == null || item == null)
		{
			return;
		}
		if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Tool)
		{
			__instance.m_visEquipment.m_currentRightItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.OneHandedWeapon)
		{
			if (__instance.m_rightItem != null && __instance.m_rightItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && __instance.m_leftItem == null)
			{
				__instance.m_visEquipment.m_currentLeftItemHash = -1;
			}
			__instance.m_visEquipment.m_currentRightItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
		{
			__instance.m_visEquipment.m_currentLeftItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow)
		{
			__instance.m_visEquipment.m_currentLeftItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeapon)
		{
			__instance.m_visEquipment.m_currentRightItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			__instance.m_visEquipment.m_currentLeftItemHash = -1;
			__instance.m_visEquipment.m_currentRightItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Chest)
		{
			__instance.m_visEquipment.m_currentChestItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Legs)
		{
			__instance.m_visEquipment.m_currentLegItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Helmet)
		{
			__instance.m_visEquipment.m_currentHelmetItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shoulder)
		{
			__instance.m_visEquipment.m_currentShoulderItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility)
		{
			__instance.m_visEquipment.m_currentUtilityItemHash = -1;
		}
		else if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket)
		{
			__instance.m_visEquipment.m_currentTrinketItemHash = -1;
		}
	}
}
