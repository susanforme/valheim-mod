using System;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(InventoryGui), "UpdateCharacterStats", new Type[] { typeof(Player) })]
public static class ModifyArmor_InventoryGui_UpdateCharacterStats_Patch
{
	public static void Postfix(InventoryGui __instance, Player player)
	{
		__instance.m_armor.text = player.GetBodyArmor().ToString("0.#");
	}
}
