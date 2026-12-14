// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using AzuAntiArthriticCrafting.RecipeTracking.Favoriting;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace AzuAntiArthriticCrafting.Patches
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
			GameObject gameObject = null;
			gameObject = __instance.m_craftButton.gameObject;
			if (!(gameObject == null))
			{
				CreateFilterToggles(__instance);
				CreateRightFilterToggles(__instance);
				CreateTutorialButton(__instance);
				gameObject.AddComponent<MaxCraftAmount>();
				__instance.m_tabCraft.onClick.AddListener(AAACraft.Cancel);
				__instance.m_tabUpgrade.onClick.AddListener(AAACraft.Cancel);
				FavoriteManager.LoadFavorites();
			}
		}

		private static void CreateFilterToggles(InventoryGui instance)
		{
			FavoriteManager.BuildFilterRow(instance);
		}

		private static void CreateRightFilterToggles(InventoryGui instance)
		{
			FavoriteManager.BuildRightFilterRow(instance);
		}

		private static void CreateTutorialButton(InventoryGui instance)
		{
			FavoriteManager.BuildTutorialRow(instance);
		}

	}
	[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
	internal static class InventoryGuiSetupRequirementPatch
	{

		private static void Postfix(InventoryGui __instance, Transform elementRoot, Piece.Requirement req, Player player, bool craft, int quality)
		{
			if (!(req.m_resItem == null) && req.m_resItem.m_itemData?.m_shared != null)
			{
				AzuAntiArthriticCrafting.Utilities.Utilities.AddCompToRequirement(elementRoot, req);
				if (Chainloader.PluginInfos.ContainsKey("randyknapp.mods.improvedbuildhud") && craft)
				{
					AzuAntiArthriticCrafting.Utilities.Utilities.UpdateRequirementLabelsRandy(elementRoot, req, quality);
				}
			}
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
			__instance.m_craftDuration = AllInOne.Settings.Ready && BatchCraftSettings.OverrideCraftingDuration.IsOn()
				? BatchCraftSettings.CraftingDuration.Value : baseDuration;
		}

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			int num = list.FindIndex((CodeInstruction c) => c.opcode == OpCodes.Ldstr && c.operand as string == "AltPlace");
			if (num < 0)
			{
				return list.AsEnumerable();
			}
			int num2 = list.FindIndex(num, IsStloc);
			if (num2 < 0)
			{
				BatchCraftSettings.Log.LogWarning("UpdateRecipe transpiler: no store after AltPlace, leaving IL alone");
				return list.AsEnumerable();
			}
			list.Insert(num2 + 1, new CodeInstruction(OpCodes.Ldc_I4_0));
			list.Insert(num2 + 2, new CodeInstruction(list[num2].opcode, list[num2].operand));
			return list.AsEnumerable();
		}

		private static bool IsStloc(CodeInstruction c)
		{
			if (!(c.opcode == OpCodes.Stloc_S) && !(c.opcode == OpCodes.Stloc) && !(c.opcode == OpCodes.Stloc_0) && !(c.opcode == OpCodes.Stloc_1) && !(c.opcode == OpCodes.Stloc_2))
			{
				return c.opcode == OpCodes.Stloc_3;
			}
			return true;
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

		private static readonly Dictionary<string, int> _preCounts = new Dictionary<string, int>();

		internal static void Reset()
		{
			_streaks.Clear();
			_preCounts.Clear();
		}

		private static string StreakKey(Player p, string itemKey)
		{
			return $"{p.GetPlayerID()}|{itemKey}";
		}

		[HarmonyPriority(800)]
		private static void Prefix(InventoryGui __instance, out CraftState __state)
		{
			__state = null;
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
			_preCounts[key] = num;
		}

		[HarmonyPriority(0)]
		private static void Postfix(InventoryGui __instance, CraftState __state)
		{
			if (__state == null)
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
				_preCounts.Remove(__state.Key);
				return;
			}
			if (__instance.m_craftUpgradeItem != null)
			{
				_preCounts.Remove(__state.Key);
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
				_preCounts.Remove(__state.Key);
				return;
			}
			CraftingStation currentCraftingStation = localPlayer.GetCurrentCraftingStation();
			if (!currentCraftingStation || currentCraftingStation.m_craftingSkill == Skills.SkillType.None)
			{
				_preCounts.Remove(__state.Key);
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
			int value2;
			int num2 = (_preCounts.TryGetValue(__state.Key, out value2) ? value2 : 0);
			_preCounts.Remove(__state.Key);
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
