using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AllInOne.SkillFeatures;

internal static class ForgedItems
{
	internal class CraftContext
	{
		public Recipe Recipe;

		public string PrefabName;

		public int TargetQuality;

		public int Multiplier;

		public bool IsUpgrade;

		public bool AtUpgrader;

		public bool Forgeable;

		public CraftingStation Station;

		public ItemDrop.ItemData UpgradeItem;

		public bool HadMasterwork;

		public bool HadLightweight;

		public bool IdolFound;

		public bool AwaitingItem = true;

		public ItemDrop.ItemData Produced;

		public bool GainedMasterwork;

		public bool GainedLightweight;

		public bool RefineAttempted;

		public bool RefineSucceeded;
	}

	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	private static class ForgedCraftPatch
	{
		[HarmonyPrefix]
		[HarmonyBefore(new string[] { "akuichi.ReforgedPotential" })]
		private static void Prefix(InventoryGui __instance, bool __runOriginal)
		{
			PendingCraft = null;
			if (__runOriginal && Settings.Ready && PerkConfig.EnableForging.Value && !(__instance.m_craftRecipe == null) && !(__instance.m_craftRecipe.m_item == null) && !(Player.m_localPlayer == null))
			{
				Recipe craftRecipe = __instance.m_craftRecipe;
				ItemDrop.ItemData craftUpgradeItem = __instance.m_craftUpgradeItem;
				CraftingStation currentCraftingStation = Player.m_localPlayer.GetCurrentCraftingStation();
				PendingCraft = new CraftContext
				{
					Recipe = craftRecipe,
					PrefabName = craftRecipe.m_item.gameObject.name,
					TargetQuality = ((craftUpgradeItem == null) ? 1 : (craftUpgradeItem.m_quality + 1)),
					Multiplier = ((!__instance.m_multiCrafting) ? 1 : __instance.m_multiCraftAmount),
					IsUpgrade = (craftUpgradeItem != null),
					AtUpgrader = (currentCraftingStation != null && currentCraftingStation.m_upgrader),
					Forgeable = IsForgeable(craftRecipe.m_item.m_itemData.m_shared),
					Station = currentCraftingStation,
					UpgradeItem = craftUpgradeItem,
					HadMasterwork = HasMark(craftUpgradeItem, AllInOne.SaveKeys.Masterwork),
					HadLightweight = HasMark(craftUpgradeItem, AllInOne.SaveKeys.Lightweight),
					IdolFound = (ForgingRefinement.FindUpgraderResource(craftRecipe) != null)
				};
			}
		}

		[HarmonyPostfix]
		private static void Postfix()
		{
			CraftContext pendingCraft = PendingCraft;
			PendingCraft = null;
			if (pendingCraft != null && !(Player.m_localPlayer == null))
			{
				if (pendingCraft.AtUpgrader)
				{
					pendingCraft.RefineAttempted = pendingCraft.IdolFound && pendingCraft.UpgradeItem != null && !Player.m_localPlayer.GetInventory().ContainsItem(pendingCraft.UpgradeItem);
					pendingCraft.RefineSucceeded = pendingCraft.RefineAttempted && pendingCraft.Produced != null && pendingCraft.Produced.m_quality >= pendingCraft.TargetQuality;
				}
				Forging.GrantCraftXP(Player.m_localPlayer, pendingCraft);
				ShowGainedPerks(pendingCraft);
			}
		}

		[HarmonyFinalizer]
		private static void Finalizer()
		{
			PendingCraft = null;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(Vector2i),
		typeof(bool),
		typeof(bool),
		typeof(bool)
	})]
	private static class ForgedCraftAddItemPatch
	{
		private static HashSet<ItemDrop.ItemData> ItemsBefore;

		[HarmonyPrefix]
		private static void Prefix(Inventory __instance, string name, ref int quality)
		{
			ItemsBefore = null;
			CraftContext pendingCraft = PendingCraft;
			if (pendingCraft != null && pendingCraft.AwaitingItem && name == pendingCraft.PrefabName &&
				Player.m_localPlayer && __instance == Player.m_localPlayer.GetInventory())
			{
				if (pendingCraft.AtUpgrader && quality < 1)
				{
					quality = 1;
				}
				if (pendingCraft.Forgeable)
				{
					ItemsBefore = new HashSet<ItemDrop.ItemData>(__instance.GetAllItems());
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Inventory __instance, string name, ItemDrop.ItemData __result)
		{
			CraftContext pendingCraft = PendingCraft;
			HashSet<ItemDrop.ItemData> itemsBefore = ItemsBefore;
			ItemsBefore = null;
			if (pendingCraft == null || !pendingCraft.AwaitingItem || name != pendingCraft.PrefabName || !Player.m_localPlayer || __instance != Player.m_localPlayer.GetInventory())
			{
				return;
			}
			pendingCraft.AwaitingItem = false;
			pendingCraft.Produced = __result;
			if (__result == null || itemsBefore == null)
			{
				return;
			}
			bool flag = pendingCraft.HadMasterwork || QualifiesForMasterwork(Player.m_localPlayer);
			bool flag2 = pendingCraft.HadLightweight || MakesLightweight(Player.m_localPlayer);
			if (!flag && !flag2)
			{
				return;
			}
			foreach (ItemDrop.ItemData allItem in __instance.GetAllItems())
			{
				if (!itemsBefore.Contains(allItem) && !(allItem.m_shared.m_name != __result.m_shared.m_name) && allItem.m_customData != null)
				{
					if (flag)
					{
						allItem.m_customData[AllInOne.SaveKeys.Masterwork] = "1";
					}
					if (flag2)
					{
						allItem.m_customData[AllInOne.SaveKeys.Lightweight] = "1";
					}
				}
			}
			pendingCraft.GainedMasterwork = flag && !pendingCraft.HadMasterwork;
			pendingCraft.GainedLightweight = flag2 && !pendingCraft.HadLightweight;
			__instance.UpdateTotalWeight();
			Logger.LogDebug($"Forged {name} (masterwork: {flag}, lightweight: {flag2}).");
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData))]
	private static class ForgedItemStatPatches
	{
		[HarmonyPostfix]
		[HarmonyPatch("GetDamage", new Type[]
		{
			typeof(int),
			typeof(float)
		})]
		private static void DamagePostfix(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
		{
			if (__instance.m_customData != null && __instance.m_customData.Count != 0 && __instance.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Shield)
			{
				float num = StatMultiplier(__instance);
				if (num != 1f)
				{
					__result.Modify(num);
				}
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch("GetArmor", new Type[]
		{
			typeof(int),
			typeof(float)
		})]
		private static void ArmorPostfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (__instance.m_customData != null && __instance.m_customData.Count != 0)
			{
				__result *= StatMultiplier(__instance);
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch("GetBaseBlockPower", new Type[] { typeof(int) })]
		private static void BlockPowerPostfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (__instance.m_customData != null && __instance.m_customData.Count != 0 && __instance.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Shield)
			{
				__result *= StatMultiplier(__instance);
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch("GetWeight")]
		private static void WeightPostfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (__instance.m_customData != null && __instance.m_customData.Count != 0 && LightweightActive(__instance))
			{
				__result *= 1f - PerkConfig.LightweightWeightReduction.Value;
			}
		}

		[HarmonyPostfix]
		[HarmonyPatch("GetNonStackedWeight")]
		private static void NonStackedWeightPostfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (__instance.m_customData != null && __instance.m_customData.Count != 0 && LightweightActive(__instance))
			{
				__result *= 1f - PerkConfig.LightweightWeightReduction.Value;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateModifiers")]
	private static class LightweightMovementPatch
	{
		private static void Postfix(Player __instance)
		{
			if (MovementModifierIndex >= 0 && __instance.m_equipmentModifierValues != null && MovementModifierIndex < __instance.m_equipmentModifierValues.Length && PerkConfig.EnableForging.Value && PerkConfig.EnableLightweight.Value)
			{
				float num = MovementPenaltyRefund(__instance.m_rightItem) + MovementPenaltyRefund(__instance.m_leftItem) + MovementPenaltyRefund(__instance.m_chestItem) + MovementPenaltyRefund(__instance.m_legItem) + MovementPenaltyRefund(__instance.m_helmetItem) + MovementPenaltyRefund(__instance.m_shoulderItem) + MovementPenaltyRefund(__instance.m_utilityItem) + MovementPenaltyRefund(__instance.m_trinketItem);
				__instance.m_equipmentModifierValues[MovementModifierIndex] += num;
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	private static class ForgedItemTooltipPatch
	{
		private static void Postfix(ItemDrop.ItemData item, ref string __result)
		{
			if (item == null || item.m_customData == null || item.m_customData.Count == 0)
			{
				return;
			}
			bool flag = MasterworkActive(item);
			bool flag2 = LightweightActive(item);
			if (!flag && !flag2)
			{
				return;
			}
			StringBuilder stringBuilder = new StringBuilder(__result);
			stringBuilder.Append('\n');
			if (flag)
			{
				stringBuilder.Append("\n<color=#E8B04A>" + Translate("$forging_masterwork") + "</color>: " + StatBonusText(item, PerkConfig.MasterworkStatBonus.Value));
			}
			if (flag2)
			{
				List<string> list = new List<string>();
				list.Add(Translate("$forging_bonus_weight").Replace("{0}", Percent(PerkConfig.LightweightWeightReduction.Value)));
				float movementModifier = item.m_shared.m_movementModifier;
				if (movementModifier < 0f)
				{
					float num = movementModifier * (1f - PerkConfig.LightweightMovementPenaltyReduction.Value);
					list.Add(Translate("$forging_bonus_movement").Replace("{0}", (num * 100f).ToString("+0.#;-0.#;0")));
				}
				else
				{
					list.Add(StatBonusText(item, PerkConfig.LightweightNoPenaltyStatBonus.Value));
				}
				stringBuilder.Append("\n<color=#9FD3E8>" + Translate("$forging_lightweight") + "</color>: " + string.Join(", ", list));
			}
			__result = stringBuilder.ToString();
		}

		private static string StatBonusText(ItemDrop.ItemData item, float bonus)
		{
			string token;
			switch (item.m_shared.m_itemType)
			{
			case ItemDrop.ItemData.ItemType.Shield:
				token = "$forging_bonus_block";
				break;
			case ItemDrop.ItemData.ItemType.Helmet:
			case ItemDrop.ItemData.ItemType.Chest:
			case ItemDrop.ItemData.ItemType.Legs:
			case ItemDrop.ItemData.ItemType.Shoulder:
				token = "$forging_bonus_armor";
				break;
			default:
				token = "$forging_bonus_damage";
				break;
			}
			return Translate(token).Replace("{0}", Percent(bonus));
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	private static class ForgedPerkPreviewPatch
	{
		private static void Postfix(InventoryGui __instance, Player player)
		{
			if (!PerkConfig.EnableForging.Value || player == null)
			{
				return;
			}
			Recipe recipe = __instance.m_selectedRecipe.Recipe;
			if (recipe == null || recipe.m_item == null || !IsForgeable(recipe.m_item.m_itemData.m_shared))
			{
				return;
			}
			ItemDrop.ItemData itemData = __instance.m_selectedRecipe.ItemData;
			KeyboardShortcut value = PerkConfig.AOEToggleHotkey.Value;
			if (QualifiesForLightweight(player) && !LightweightActive(itemData) && value.MainKey != KeyCode.None)
			{
				if (value.IsDown() && !TypingInCraftingWindow())
				{
					LightweightCraftingEnabled = !LightweightCraftingEnabled;
					player.Message(MessageHud.MessageType.TopLeft, Translate(LightweightCraftingEnabled ? "$forging_lightweight_enabled" : "$forging_lightweight_disabled"));
				}
				__instance.m_recipeDecription.text = string.Format("[<color=yellow><b>{0}</b></color>] {1}\n\n{2}", value, Translate("$forging_lightweight_hint"), __instance.m_recipeDecription.text);
			}
			bool flag = QualifiesForMasterwork(player) || MasterworkActive(itemData);
			bool flag2 = MakesLightweight(player) || LightweightActive(itemData);
			if (flag || flag2)
			{
				List<string> list = new List<string>();
				if (flag)
				{
					list.Add(Translate("$forging_masterwork"));
				}
				if (flag2)
				{
					list.Add(Translate("$forging_lightweight"));
				}
				__instance.m_recipeName.text = __instance.m_recipeName.text + " <color=#E8B04A>(" + string.Join(", ", list) + ")</color>";
			}
		}

		private static bool TypingInCraftingWindow()
		{
			if ((Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible() || Menu.IsVisible())
			{
				return true;
			}
			GameObject gameObject = ((EventSystem.current != null) ? EventSystem.current.currentSelectedGameObject : null);
			if (gameObject == null)
			{
				return false;
			}
			if (!gameObject.TryGetComponent<TMP_InputField>(out var component) || !component.isFocused)
			{
				if (gameObject.TryGetComponent<InputField>(out var component2))
				{
					return component2.isFocused;
				}
				return false;
			}
			return true;
		}
	}

	internal const string MasterworkKey = AllInOne.SaveKeys.Masterwork;

	internal const string LightweightKey = AllInOne.SaveKeys.Lightweight;

	private static readonly int MovementModifierIndex = Array.IndexOf(Player.s_equipmentModifierSources, "m_movementModifier");

	private static CraftContext PendingCraft = null;

	internal static bool LightweightCraftingEnabled = true;

	internal static bool IsForgeable(ItemDrop.ItemData.SharedData shared)
	{
		if (shared == null || shared.m_maxStackSize > 1)
		{
			return false;
		}
		switch (shared.m_itemType)
		{
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
		case ItemDrop.ItemData.ItemType.Bow:
		case ItemDrop.ItemData.ItemType.Shield:
		case ItemDrop.ItemData.ItemType.Helmet:
		case ItemDrop.ItemData.ItemType.Chest:
		case ItemDrop.ItemData.ItemType.Legs:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.Shoulder:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			return true;
		default:
			return false;
		}
	}

	private static bool HasMark(ItemDrop.ItemData item, string key)
	{
		if (item != null && item.m_customData != null && item.m_customData.Count > 0)
		{
			if (item.m_customData.ContainsKey(key)) return true;
			string old = key == MasterworkKey ? AllInOne.SaveKeys.LegacyMasterwork : AllInOne.SaveKeys.LegacyLightweight;
			if (!item.m_customData.TryGetValue(old, out string value)) return false;
			item.m_customData[key] = value;
			return true;
		}
		return false;
	}

	internal static bool MasterworkActive(ItemDrop.ItemData item)
	{
		if (PerkConfig.EnableForging.Value && PerkConfig.EnableMasterwork.Value)
		{
			return HasMark(item, AllInOne.SaveKeys.Masterwork);
		}
		return false;
	}

	internal static bool LightweightActive(ItemDrop.ItemData item)
	{
		if (PerkConfig.EnableForging.Value && PerkConfig.EnableLightweight.Value)
		{
			return HasMark(item, AllInOne.SaveKeys.Lightweight);
		}
		return false;
	}

	internal static bool QualifiesForMasterwork(Player player)
	{
		if (PerkConfig.EnableForging.Value && PerkConfig.EnableMasterwork.Value && player != null)
		{
			return Forging.ForgingLevel(player) >= (float)PerkConfig.MasterworkLevel.Value;
		}
		return false;
	}

	internal static bool QualifiesForLightweight(Player player)
	{
		if (PerkConfig.EnableForging.Value && PerkConfig.EnableLightweight.Value && player != null)
		{
			return Forging.ForgingLevel(player) >= (float)PerkConfig.LightweightLevel.Value;
		}
		return false;
	}

	internal static bool MakesLightweight(Player player)
	{
		if (LightweightCraftingEnabled)
		{
			return QualifiesForLightweight(player);
		}
		return false;
	}

	internal static float StatMultiplier(ItemDrop.ItemData item)
	{
		if (item.m_customData == null || item.m_customData.Count == 0)
		{
			return 1f;
		}
		float num = 1f;
		if (MasterworkActive(item))
		{
			num += PerkConfig.MasterworkStatBonus.Value;
		}
		if (LightweightActive(item) && item.m_shared.m_movementModifier >= 0f)
		{
			num += PerkConfig.LightweightNoPenaltyStatBonus.Value;
		}
		return num;
	}

	private static float MovementPenaltyRefund(ItemDrop.ItemData item)
	{
		if (item == null || item.m_shared.m_movementModifier >= 0f || !LightweightActive(item))
		{
			return 0f;
		}
		return (0f - item.m_shared.m_movementModifier) * PerkConfig.LightweightMovementPenaltyReduction.Value;
	}

	private static void ShowGainedPerks(CraftContext craft)
	{
		if ((craft.GainedMasterwork || craft.GainedLightweight) && !(DamageText.instance == null))
		{
			List<string> list = new List<string>();
			if (craft.GainedMasterwork)
			{
				list.Add(Loc.GameText("$forging_masterwork"));
			}
			if (craft.GainedLightweight)
			{
				list.Add(Loc.GameText("$forging_lightweight"));
			}
			Vector3 pos = Player.m_localPlayer.transform.position + Vector3.up * 1.5f;
			DamageText.instance.ShowText(DamageText.TextType.Bonus, pos, string.Join(", ", list), player: true);
		}
	}

	private static string Translate(string token)
	{
		return Loc.GameText(token);
	}

	private static string Percent(float value)
	{
		return (value * 100f).ToString("0.#");
	}
}
