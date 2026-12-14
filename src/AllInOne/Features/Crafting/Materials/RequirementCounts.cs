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
	// A requirement panel redraw can query every ingredient individually. Keep
	// its filtered list only for this call. Allocation always does a fresh query.
	[HarmonyPatch]
	private static class RequirementPanel
	{
		internal static bool Drawing;
		internal static List<Container> Boxes;

		[HarmonyTargetMethods]
		private static IEnumerable<System.Reflection.MethodBase> Targets()
		{
			yield return AccessTools.Method(typeof(InventoryGui), nameof(InventoryGui.SetupRequirementList));
			yield return AccessTools.Method(typeof(Hud), nameof(Hud.SetupPieceInfo));
		}

		private static void Prefix(out (bool, List<Container>) __state)
		{
			__state = (Drawing, Boxes);
			Drawing = true;
			Boxes = null;
		}

		private static void Finalizer((bool, List<Container>) __state) => (Drawing, Boxes) = __state;
	}

	// One cost, one read-only inventory snapshot and one renderer per ingredient.
	[HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.SetupRequirement))]
	private static class RequirementRow
	{
		private static void Postfix(Transform elementRoot, Piece.Requirement req, Player player, bool craft,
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
				var boxes = RequirementPanel.Drawing ? RequirementPanel.Boxes ??= GetNearbyContainers(player.transform.position)
					: GetNearbyContainers(player.transform.position);
				available += Stored(boxes, name, needed);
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
