// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Globalization;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(InventoryGui), "SetupRequirement")]
internal static class Patch_InventoryGui_SetupRequirement_Count
{
	private static void Postfix(Transform elementRoot, Piece.Requirement req, Player player, int quality, int craftMultiplier, bool __result)
	{
		if (CraftFromContainers.Enabled && CraftFromContainers.AllowByKey()) return;
		if (!__result || AllInOnePlugin.ShowHaveCount == null || !AllInOnePlugin.ShowHaveCount.Value || req == null || req.m_resItem == null || player == null || elementRoot == null)
		{
			return;
		}
		Transform transform = elementRoot.Find("res_amount");
		TMP_Text tMP_Text = ((transform != null) ? transform.GetComponent<TMP_Text>() : null);
		if (!(tMP_Text == null))
		{
			int num = req.GetAmount(quality) * craftMultiplier;
			if (num > 0)
			{
				int n = player.GetInventory().CountItems(req.m_resItem.m_itemData.m_shared.m_name);
				Show(tMP_Text, num, n);
			}
		}
	}

	internal static void Show(TMP_Text label, int required, int available)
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
