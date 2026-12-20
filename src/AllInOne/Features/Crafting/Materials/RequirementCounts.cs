using AllInOne.Logistics;
// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using System.Globalization;
using AllInOne.Recipes;
using AllInOne.Display;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne;

internal static partial class CraftFromContainers
{
	internal static void CheckCountPatches() => RequirementPanel.CheckCompatibility();

	// The server replaces inventory snapshots on every stock generation.
	// Reuse only UI totals across redraws, never live boxes or debit decisions.
	[HarmonyPatch]
	private static class RequirementPanel
	{
		private static readonly MaterialCountSnapshot Shared = new();
		private static List<StockBox> fallback;
		private static int depth;
		private static bool compatible;
		private static MaterialUse use;

		internal static void Clear() => Shared.Clear();

		internal static int Count(Player player, string name, int needed)
		{
			using var sample = PerformanceMetrics.Measure(WorkKind.Materials);
			if (depth != 1) return Stored(MaterialBoxes(player.transform.position, use: use), name, needed, building: use != MaterialUse.Craft);
			if (!compatible) return Stored(fallback ??= MaterialBoxes(player.transform.position, use: use), name, needed, building: use != MaterialUse.Craft);
			if (!BaseStock.Inside) { BaseStock.Demand(); return 0; }
			bool reserve = Reserve(use != MaterialUse.Craft);
			if (!Shared.Matches(BaseStock.Generation, Game.m_worldLevel, reserve))
			{
				bool measure = PerformanceMetrics.Enabled;
				int checkedItems = 0;
				Shared.Clear();
				foreach (var box in BaseStock.Read())
				{
					if (!box.Materials) continue;
					Shared.BeginBox();
					var items = box.GetInventory().GetAllItems();
					if (measure) checkedItems += items.Count;
					foreach (var item in items)
					{
						if (item?.m_shared != null && item.m_worldLevel >= Game.m_worldLevel)
							Shared.Add(item.m_shared.m_name, item.m_stack, reserve);
					}
				}
				PerformanceMetrics.Count(WorkKind.Materials, checkedItems);
				Shared.Publish(BaseStock.Generation, Game.m_worldLevel, reserve);
			}
			else PerformanceMetrics.Count(WorkKind.Materials, 0, 1);
			return Shared.Read(name, needed);
		}

		internal static void CheckCompatibility()
		{
			compatible = false;
			var method = AccessTools.Method(typeof(Inventory), nameof(Inventory.CountItems),
				new[] { typeof(string), typeof(int), typeof(bool) });
			if (method != null)
			{
				var hooks = Harmony.GetPatchInfo(method);
				compatible = hooks == null || !System.Linq.Enumerable.Any(hooks.Owners, owner => owner != AllInOnePlugin.PluginGuid);
			}
			if (!compatible) CommunityPatch.QueryHooks.Warn(typeof(Inventory), nameof(Inventory.CountItems));
		}

		[HarmonyTargetMethods]
		private static IEnumerable<System.Reflection.MethodBase> Targets()
		{
			yield return AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.SetupRequirementList));
			yield return AccessTools.Method(typeof(Hud), nameof(Hud.SetupPieceInfo));
		}

		// Hud passes the hovered piece. InventoryGui passes the recipe quality.
		[HarmonyPrefix]
		private static void AllInOne_BeginRequirements(object __0, out MaterialUse __state)
		{
			__state = use;
			use = __0 is Piece piece ? PlacementUse(piece) : MaterialUse.Craft;
			++depth;
		}

		[HarmonyFinalizer]
		private static void AllInOne_EndRequirements(MaterialUse __state)
		{
			use = __state;
			if (--depth != 0) return;
			fallback = null;
		}
	}

	// One cost, one read-only inventory snapshot and one renderer per ingredient.
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.SetupRequirement))]
	private static class RequirementRow
	{
		[HarmonyPostfix]
		private static void AllInOne_RequirementRow(Transform elementRoot, Piece.Requirement req, Player player, bool craft,
			int quality, int craftMultiplier, bool __result)
		{
			if (!__result || !Settings.Ready || !player || !elementRoot || !req?.m_resItem ||
				req.m_resItem.m_itemData?.m_shared == null) return;
			RecipeTools.AddCompToRequirement(elementRoot, req);
			bool containers = UsesContainers(player);
			bool compact = AllInOnePlugin.ShowHaveCount?.Value == true;
			bool formatted = containers && !string.IsNullOrWhiteSpace(resourceString.Value);
			bool improved = craft && RecipeSettings.RandyInstance;
			bool colored = DisplayModule.Enabled && DisplayModule.showAvailableItemsAmount.Value &&
				!UnityInput.Current.GetKey(KeyCode.LeftAlt) && !UnityInput.Current.GetKey(KeyCode.RightAlt);
			if (!containers && !compact && !improved && !colored) return;
			var label = elementRoot.Find("res_amount")?.GetComponent<TMP_Text>();
			if (!label) return;
			int unit = req.GetAmount(quality);
			int required = unit * craftMultiplier;
			if (required <= 0) return;
			string name = req.m_resItem.m_itemData.m_shared.m_name;
			int available = player.GetInventory().CountItems(name);
			bool fullCount = compact || formatted || improved || colored;
			if (containers && (available < required || fullCount))
			{
				int needed = fullCount ? int.MaxValue - available : required - available;
				bool shortage = available < required;
				available += RequirementPanel.Count(player, name, needed);
				if (shortage && available >= required)
					label.color = Mathf.Sin(Time.time * 10f) > 0f ? flashColor.Value : unFlashColor.Value;
			}
			if (compact) Show(label, required, available);
			else if (formatted) label.text = string.Format(resourceString.Value, available, required);
			else if (improved) RecipeTools.UpdateRequirementLabelsRandy(label, available, unit * CraftQueue.SelectedAmount);
			else if (colored && int.TryParse(label.text, out _))
				label.SetText(label.text + $" <color=#{ColorUtility.ToHtmlStringRGBA(DisplayModule.availableItemsAmountColor.Value)}>({available})</color>");
		}
	}

	private static void Show(TMP_Text label, int required, int available)
	{
		label.text = required + "/" + Short(available);
		label.textWrappingMode = TextWrappingModes.NoWrap;
		label.overflowMode = TextOverflowModes.Overflow;
	}

	private static string Short(int n)
	{
		if (n < 1000)
		{
			return n.ToString();
		}
		if (n < 10000)
		{
			return ((float)n / 1000f).ToString("0.#", CultureInfo.InvariantCulture) + "k";
		}
		return n / 1000 + "k";
	}
}
