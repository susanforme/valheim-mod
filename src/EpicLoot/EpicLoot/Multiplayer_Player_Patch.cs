using System.Runtime.CompilerServices;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot;

public static class Multiplayer_Player_Patch
{
	[HarmonyPatch]
	public static class Humanoid_Patch
	{
		[HarmonyPatch(typeof(Humanoid), "EquipItem")]
		public class AttachExtendedDataToZDO_Humanoid_EquipItem_Patch
		{
			[UsedImplicitly]
			private static void Postfix(ItemDrop.ItemData item, bool __result, Humanoid __instance)
			{
				if (__result && __instance == Player.m_localPlayer && item != null)
				{
					UpdatePlayerZDOForEquipment((Player)__instance, item, equip: true);
				}
			}
		}

		[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
		public class AttachExtendedDataToZDO_Humanoid_UnequipItem_Patch
		{
			[UsedImplicitly]
			private static void Prefix(Humanoid __instance, ItemDrop.ItemData item)
			{
				if (__instance == Player.m_localPlayer && item != null && Player.m_localPlayer.IsItemEquiped(item))
				{
					UpdatePlayerZDOForEquipment((Player)__instance, item, equip: false);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	public static class WatchLegendaryEquipment_Player_Update_Patch
	{
		private static readonly ConditionalWeakTable<Player, float[]> _updateEventTimes = new ConditionalWeakTable<Player, float[]>();

		[UsedImplicitly]
		public static void Postfix(Player __instance)
		{
			if (__instance == null)
			{
				return;
			}
			float[] value = _updateEventTimes.GetValue(__instance, (Player _) => new float[1]);
			value[0] -= Time.deltaTime;
			if ((double)value[0] > 0.0)
			{
				return;
			}
			value[0] = 10f;
			if (__instance == Player.m_localPlayer)
			{
				SetLooks.Publish(__instance);
			}
			if (!(__instance != null) || !(__instance != Player.m_localPlayer) || !(((Character)__instance).m_nview != null))
			{
				return;
			}
			ZDO zDO = ((Character)__instance).m_nview.GetZDO();
			if (zDO != null)
			{
				if (DoCheck(__instance, zDO, "LeftItem", "lf-ell", ref ((Humanoid)__instance).m_leftItem) | DoCheck(__instance, zDO, "RightItem", "ri-ell", ref ((Humanoid)__instance).m_rightItem) | DoCheck(__instance, zDO, "ChestItem", "ch-ell", ref ((Humanoid)__instance).m_chestItem) | DoCheck(__instance, zDO, "LegItem", "lg-ell", ref ((Humanoid)__instance).m_legItem) | DoCheck(__instance, zDO, "HelmetItem", "hl-ell", ref ((Humanoid)__instance).m_helmetItem) | DoCheck(__instance, zDO, "ShoulderItem", "sh-ell", ref ((Humanoid)__instance).m_shoulderItem) | DoCheck(__instance, zDO, "UtilityItem", "ut-ell", ref ((Humanoid)__instance).m_utilityItem) | DoCheck(__instance, zDO, "TrinketItem", "tr-ell", ref ((Humanoid)__instance).m_trinketItem))
				{
					((Humanoid)__instance).SetupVisEquipment(((Humanoid)__instance).m_visEquipment, false);
				}
				SetAura.Refresh(__instance);
			}
		}

		private static bool DoCheck(Player player, ZDO zdo, string equipKey, string legendaryDataKey, ref ItemDrop.ItemData itemData)
		{
			string text = zdo.GetString(legendaryDataKey);
			if (string.IsNullOrEmpty(text))
			{
				bool flag = itemData != null;
				if (flag)
				{
					ForceResetVisEquipment(player, itemData);
				}
				itemData = null;
				return flag;
			}
			ItemDrop.ItemData obj = itemData;
			if (((obj == null) ? null : obj.GetMagicItem()?.LegendaryID) == text)
			{
				return false;
			}
			int hash = zdo.GetInt(equipKey);
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
			ItemDrop.ItemData itemData2 = itemPrefab?.GetComponent<ItemDrop>()?.m_itemData;
			if (itemData2 != null)
			{
				itemData = itemData2.Clone();
				itemData.m_dropPrefab = itemPrefab;
				itemData.m_durability = float.PositiveInfinity;
				MagicItem magicItem = new MagicItem
				{
					Rarity = ItemRarity.Legendary,
					LegendaryID = text
				};
				itemData.SaveMagicItem(magicItem);
				ForceResetVisEquipment(player, itemData);
			}
			return false;
		}

		public static void ForceResetVisEquipment(Humanoid humanoid, ItemDrop.ItemData item)
		{
			if (humanoid == null || humanoid.m_visEquipment == null || item == null)
			{
				return;
			}
			switch (item.m_shared.m_itemType)
			{
			case ItemDrop.ItemData.ItemType.OneHandedWeapon:
				if (humanoid.m_rightItem != null && humanoid.m_rightItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch && humanoid.m_leftItem == null)
				{
					humanoid.m_visEquipment.m_currentLeftItemHash = -1;
				}
				humanoid.m_visEquipment.m_currentRightItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Bow:
			case ItemDrop.ItemData.ItemType.Shield:
				humanoid.m_visEquipment.m_currentLeftItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
			case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
				humanoid.m_visEquipment.m_currentRightItemHash = -1;
				humanoid.m_visEquipment.m_currentLeftItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Chest:
				humanoid.m_visEquipment.m_currentChestItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Legs:
				humanoid.m_visEquipment.m_currentLegItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Helmet:
				humanoid.m_visEquipment.m_currentHelmetItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Shoulder:
				humanoid.m_visEquipment.m_currentShoulderItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Utility:
				humanoid.m_visEquipment.m_currentUtilityItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Tool:
				humanoid.m_visEquipment.m_currentRightItemHash = -1;
				break;
			case ItemDrop.ItemData.ItemType.Trinket:
				humanoid.m_visEquipment.m_currentTrinketItemHash = -1;
				break;
			case (ItemDrop.ItemData.ItemType)8:
			case ItemDrop.ItemData.ItemType.Ammo:
			case ItemDrop.ItemData.ItemType.Customization:
			case ItemDrop.ItemData.ItemType.Hands:
			case ItemDrop.ItemData.ItemType.Trophy:
			case ItemDrop.ItemData.ItemType.Torch:
			case ItemDrop.ItemData.ItemType.Misc:
			case ItemDrop.ItemData.ItemType.Attach_Atgeir:
			case ItemDrop.ItemData.ItemType.Fish:
			case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
				break;
			}
		}
	}

	[HarmonyPatch]
	public static class WatchMultiplayerMagicEffects_Player_Patch
	{
		[HarmonyPatch(typeof(Humanoid), "EquipItem")]
		[HarmonyPostfix]
		public static void EquipItem_Postfix(Humanoid __instance)
		{
			if (__instance is Player player)
			{
				EquipmentEffectCache.Reset(player);
				UpdateRichesAndLuck(player);
				SetLooks.Publish(player);
			}
		}

		[HarmonyPatch(typeof(Humanoid), "UnequipItem")]
		[HarmonyPostfix]
		public static void UnequipItem_Postfix(Humanoid __instance)
		{
			if (__instance is Player player)
			{
				EquipmentEffectCache.Reset(player);
				UpdateRichesAndLuck(player);
				SetLooks.Publish(player);
			}
		}

		public static void UpdateRichesAndLuck(Player player)
		{
			if (!(player == Player.m_localPlayer) || !(((Character)player).m_nview != null))
			{
				return;
			}
			ZDO zDO = ((Character)player).m_nview.GetZDO();
			if (zDO != null)
			{
				float num = zDO.GetFloat("el-luck");
				float num2 = zDO.GetFloat("el-rich");
				float num3 = zDO.GetFloat("el-lky");
				float num4 = zDO.GetFloat("el-hh");
				float num5 = zDO.GetFloat("el-prs");
				float num6 = zDO.GetFloat("el-lsiph");
				float num7 = zDO.GetFloat("el-crot");
				float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.Luck);
				float totalActiveMagicEffectValue2 = player.GetTotalActiveMagicEffectValue(MagicEffectType.Riches);
				float totalActiveMagicEffectValue3 = player.GetTotalActiveMagicEffectValue(MagicEffectType.LuckyLoot);
				float totalActiveMagicEffectValue4 = player.GetTotalActiveMagicEffectValue(MagicEffectType.HeadHunter);
				float totalActiveMagicEffectValue5 = player.GetTotalActiveMagicEffectValue(MagicEffectType.Prosperity);
				float totalActiveMagicEffectValue6 = player.GetTotalActiveMagicEffectValue(MagicEffectType.LifeSiphon);
				float totalActiveMagicEffectValue7 = player.GetTotalActiveMagicEffectValue(MagicEffectType.CorpseRot);
				if (totalActiveMagicEffectValue != num)
				{
					zDO.Set("el-luck", totalActiveMagicEffectValue);
				}
				if (totalActiveMagicEffectValue2 != num2)
				{
					zDO.Set("el-rich", totalActiveMagicEffectValue2);
				}
				if (totalActiveMagicEffectValue3 != num3)
				{
					zDO.Set("el-lky", totalActiveMagicEffectValue3);
				}
				if (totalActiveMagicEffectValue4 != num4)
				{
					zDO.Set("el-hh", totalActiveMagicEffectValue4);
				}
				if (totalActiveMagicEffectValue5 != num5)
				{
					zDO.Set("el-prs", totalActiveMagicEffectValue5);
				}
				if (totalActiveMagicEffectValue6 != num6)
				{
					zDO.Set("el-lsiph", totalActiveMagicEffectValue6);
				}
				if (totalActiveMagicEffectValue7 != num7)
				{
					zDO.Set("el-crot", totalActiveMagicEffectValue7);
				}
				IncreaseMiningDrop.Instance.Publish(player, zDO);
				IncreaseTreeDrop.Instance.Publish(player, zDO);
			}
		}
	}

	public static void UpdatePlayerZDOForEquipment(Player player, ItemDrop.ItemData item, bool equip)
	{
		if (!(player != null) || !(((Character)player).m_nview != null))
		{
			return;
		}
		ZDO zDO = ((Character)player).m_nview.GetZDO();
		if (zDO == null)
		{
			return;
		}
		MagicItem magicItem = item.GetMagicItem();
		string value;
		if (equip)
		{
			value = ((magicItem != null && magicItem.IsUniqueLegendary()) ? magicItem.LegendaryID : "");
		}
		else
		{
			value = "";
		}
		switch (item.m_shared.m_itemType)
		{
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
		case ItemDrop.ItemData.ItemType.Bow:
		case ItemDrop.ItemData.ItemType.Shield:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			if (((Humanoid)player).m_leftItem?.m_dropPrefab.name == item.m_dropPrefab.name)
			{
				zDO.Set("lf-ell", value);
			}
			if (((Humanoid)player).m_rightItem?.m_dropPrefab.name == item.m_dropPrefab.name)
			{
				zDO.Set("ri-ell", value);
			}
			break;
		case ItemDrop.ItemData.ItemType.Chest:
			zDO.Set("ch-ell", value);
			break;
		case ItemDrop.ItemData.ItemType.Legs:
			zDO.Set("lg-ell", value);
			break;
		case ItemDrop.ItemData.ItemType.Helmet:
			zDO.Set("hl-ell", value);
			break;
		case ItemDrop.ItemData.ItemType.Shoulder:
			zDO.Set("sh-ell", value);
			break;
		case ItemDrop.ItemData.ItemType.Utility:
			zDO.Set("ut-ell", value);
			break;
		case ItemDrop.ItemData.ItemType.Trinket:
			zDO.Set("tr-ell", value);
			break;
		}
	}
}
