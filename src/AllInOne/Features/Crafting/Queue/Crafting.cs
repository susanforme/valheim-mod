// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System.Collections.Generic;
using AllInOne.Recipes.Favorites;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Recipes
{
	[HarmonyPatch(typeof(InventoryGui), "Awake")]
	[HarmonyAfter(new string[] { "randyknapp.mods.auga" })]
	public static class InventoryGuiShowCraftingPanelPatch
	{
		public static void Prefix(InventoryGui __instance)
		{
			FavoriteManager.ModifyRecipeList(__instance);
			FavoriteManager.ModifyDescriptionPanel(__instance);
			RecipeListFixer.FixRecipeList(__instance);
			FavoriteManager.ModifyRecipeElementPrefab(__instance);
		}

		[HarmonyPriority(0)]
		public static void Postfix(InventoryGui __instance)
		{
			Reclaim.RecipeListScroll.Attach(__instance);
			if (!__instance.m_craftButton) return;
			TrackerButton.Attach(__instance);
			CraftQueue.Attach(__instance);
			PaginatorPatches.Attach(__instance);
			FavoriteManager.BuildFilterRow(__instance);
			FavoriteManager.BuildRightFilterRow(__instance);
			FavoriteManager.BuildTutorialRow(__instance);
			__instance.m_craftButton.gameObject.AddComponent<MaxCraftAmount>();
			__instance.m_tabCraft.onClick.AddListener(CraftQueue.Cancel);
			__instance.m_tabUpgrade.onClick.AddListener(CraftQueue.Cancel);
			FavoriteManager.LoadFavorites();
		}
	}

	[HarmonyPatch(typeof(InventoryGui), "UpdateRecipe")]
	internal static class FasterCrafting
	{
		private static InventoryGui originalGui;
		private static float baseDuration;

		private static void Prefix(InventoryGui __instance)
		{
			if (originalGui != __instance)
			{
				originalGui = __instance;
				baseDuration = __instance.m_craftDuration;
			}
			// One vanilla craft per queue entry. Multiplying both duration and the queue count
			// would make N crafts take N squared times as long.
			__instance.m_craftDuration = AllInOne.Settings.Ready && RecipeSettings.OverrideCraftingDuration.IsOn()
				? RecipeSettings.CraftingDuration.Value : baseDuration;
		}
	}
	[HarmonyPatch(typeof(InventoryGui), "DoCrafting")]
	internal static class SequentialSkillBonus
	{
		private sealed class Streak
		{
			public int Level;

			public float LastT;

			public string ItemKey = "";
		}

		private sealed class CraftState
		{
			public string Key = "";

			public int PreCount;

			public int BaseOut;
		}

		private static readonly Dictionary<string, Streak> _streaks = new Dictionary<string, Streak>();

		internal static void Reset()
		{
			_streaks.Clear();

		}

		private static string StreakKey(Player p, string itemKey)
		{
			return $"{p.GetPlayerID()}|{itemKey}";
		}

		[HarmonyPriority(800)]
		private static void Prefix(InventoryGui __instance, bool __runOriginal, out CraftState __state)
		{
			__state = null;
			if (!__runOriginal || AllInOne.SkillFeatures.CraftRewards.OwnsYield(__instance)) return;
			Player localPlayer = Player.m_localPlayer;
			if (!AllInOne.Settings.Ready || !localPlayer || !__instance || !__instance.m_craftRecipe || __instance.m_multiCrafting || __instance.m_craftUpgradeItem != null)
			{
				return;
			}
			Recipe craftRecipe = __instance.m_craftRecipe;
			ItemDrop item = craftRecipe.m_item;
			if (!item)
			{
				return;
			}
			ItemDrop.ItemData.SharedData sharedData = item.m_itemData?.m_shared;
			if (sharedData == null || sharedData.m_maxStackSize <= 1)
			{
				return;
			}
			string key = StreakKey(localPlayer, item.gameObject.name);
			int num = localPlayer.GetInventory().CountItems(sharedData.m_name);
			int num2 = craftRecipe.m_amount;
			if (craftRecipe.m_requireOnlyOneIngredient)
			{
				int amount;
				int extraAmount;
				ItemDrop.ItemData firstRequiredItem = localPlayer.GetFirstRequiredItem(localPlayer.GetInventory(), craftRecipe, 1, out amount, out extraAmount);
				if (firstRequiredItem != null)
				{
					num2 += Mathf.CeilToInt((float)((firstRequiredItem.m_quality - 1) * craftRecipe.m_amount) * craftRecipe.m_qualityResultAmountMultiplier);
				}
			}
			__state = new CraftState
			{
				Key = key,
				PreCount = num,
				BaseOut = Mathf.Max(1, num2)
			};

		}

		[HarmonyPriority(0)]
		private static void Postfix(InventoryGui __instance, bool __runOriginal, CraftState __state)
		{
			if (!__runOriginal || __state == null)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (!localPlayer || !__instance || !__instance.m_craftRecipe)
			{
				return;
			}
			if (__instance.m_multiCrafting)
			{

				return;
			}
			if (__instance.m_craftUpgradeItem != null)
			{

				return;
			}
			ItemDrop item = __instance.m_craftRecipe.m_item;
			if (!item)
			{
				return;
			}
			ItemDrop.ItemData.SharedData sharedData = item.m_itemData?.m_shared;
			if (sharedData == null || sharedData.m_maxStackSize <= 1)
			{

				return;
			}
			CraftingStation currentCraftingStation = localPlayer.GetCurrentCraftingStation();
			if (!currentCraftingStation || currentCraftingStation.m_craftingSkill == Skills.SkillType.None)
			{

				return;
			}
			float time = Time.time;
			float num = (__instance.m_multiCrafting ? __instance.m_multiCraftDuration : __instance.m_craftDuration) + 0.25f;
			if (!_streaks.TryGetValue(__state.Key, out Streak value) || value.ItemKey != item.gameObject.name || time - value.LastT > num)
			{
				value = new Streak
				{
					Level = 0,
					LastT = time,
					ItemKey = item.gameObject.name
				};
				_streaks[__state.Key] = value;
			}
			int num2 = __state.PreCount;

			int baseOut = __state.BaseOut;
			bool num3 = localPlayer.GetInventory().CountItems(sharedData.m_name) - num2 - baseOut > 0;
			int craftBonusAmount = __instance.m_craftBonusAmount;
			if (num3)
			{
				int num4 = value.Level * craftBonusAmount;
				if (num4 > 0)
				{
					localPlayer.GetInventory().AddItem(item.gameObject.name, num4, 1, __instance.m_craftVariant, localPlayer.GetPlayerID(), localPlayer.GetPlayerName(), false, false);
				}
				value.Level++;
			}
			value.LastT = time;
		}
	}
}
