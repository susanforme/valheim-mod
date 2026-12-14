// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using HarmonyLib;
using UnityEngine;

namespace AllInOne.RecipePins;

// Read the exact recipe and upgrade route before vanilla rebuilds the inventory list.
// The postfix only changes local notes if the game records a successful craft.
[HarmonyPatch]
internal static class CraftCompletion
{
	private struct Craft
	{
		internal string Key;
		internal float Completed;
		internal ItemDrop.ItemData Item;
		internal int TargetLevel;
	}

	private static float Completed()
	{
		var stats = Game.instance?.GetPlayerProfile()?.m_playerStats;
		return stats == null || stats.Length == 0 ? float.NaN : stats[0][PlayerStatType.CraftsOrUpgrades];
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting)), HarmonyPrefix]
	private static void BeforeCraft(InventoryGui __instance, Player player, out Craft __state)
	{
		__state = default;
		if (!player || player != Player.m_localPlayer) return;
		var recipe = __instance.m_craftRecipe;
		if (!recipe || !recipe.m_item) return;

		var item = __instance.m_craftUpgradeItem;
		int targetLevel = (item?.m_quality ?? 0) + 1;
		__state = new Craft { Completed = Completed(), Item = item, TargetLevel = targetLevel };
		if (!PinModule.Enabled || !PinModule.AutoUnpinAfterCrafting.Value) return;
		var manager = PinModule.Instance.RecipeMgr;
		if (manager.PinnedRecipes.Count == 0) return;
		var station = player.GetCurrentCraftingStation();
		var key = item == null ? manager.BuildRecipeKey(recipe)
			: PinKey.BuildUpgradeKey(recipe.m_item.name, targetLevel, station && station.m_upgrader);
		if (manager.PinnedRecipes.ContainsKey(key))
			__state.Key = key;
	}

	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.DoCrafting)), HarmonyPostfix]
	private static void AfterCraft(Player player, Craft __state, bool __runOriginal)
	{
		if (!player || player != Player.m_localPlayer || __state.TargetLevel == 0) return;
		bool matched = true;
		if (__state.Item != null)
		{
			var pos = __state.Item.m_gridPos;
			var result = player.GetInventory().GetItemAt(pos.x, pos.y);
			matched = result?.m_quality == __state.TargetLevel && result.m_shared.m_name == __state.Item.m_shared.m_name;
		}
		int count = CraftingModule.Progress.Record(__state.Completed, Completed(), __runOriginal, matched);
		if (count > 0 && __state.Key != null && PinModule.Enabled)
			Consume(__state.Key, __state.Item == null ? count : 1);
	}

	[HarmonyPatch(typeof(Player), nameof(Player.PlacePiece), typeof(Piece), typeof(Vector3), typeof(Quaternion), typeof(bool), typeof(bool)), HarmonyPostfix]
	private static void AfterBuild(Player __instance, Piece piece, bool __runOriginal)
	{
		if (__runOriginal && __instance == Player.m_localPlayer && piece && PinModule.Enabled && PinModule.AutoUnpinAfterBuilding.Value)
			Consume(Utils.GetPrefabName(piece.gameObject), 1);
	}

	private static void Consume(string key, int count)
	{
		var manager = PinModule.Instance.RecipeMgr;
		if (!manager.PinnedRecipes.TryGetValue(key, out var total)) return;
		for (int i = 0; i < count && total > 0; ++i)
		{
			if (total <= manager.GetGroupClaimCount(key)) manager.DecrementGroupMemberCounts(key);
			--total;
		}
		if (total <= 0)
		{
			manager.PinnedRecipes.Remove(key);
			manager.PinnedRecipeOrder.Remove(key);
		}
		else manager.PinnedRecipes[key] = total;
		manager.RefreshRecipeCache();
		PinModule.Instance.DataMgr.SavePins();
	}
}
