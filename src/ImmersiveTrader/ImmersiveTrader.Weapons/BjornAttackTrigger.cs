using System;
using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
internal static class BjornAttackTrigger
{
	private static readonly AccessTools.FieldRef<Attack, ItemDrop.ItemData> Weapon = AccessTools.FieldRefAccess<Attack, ItemDrop.ItemData>("m_weapon");

	private static readonly AccessTools.FieldRef<Attack, Humanoid> Character = AccessTools.FieldRefAccess<Attack, Humanoid>("m_character");

	private static void Postfix(Attack __instance)
	{
		try
		{
			ItemDrop.ItemData itemData = Weapon(__instance);
			Humanoid humanoid = Character(__instance);
			if (itemData != null && !(humanoid == null) && itemData.m_shared != null)
			{
				BjornStaff.Variant variant = BjornStaff.Find(itemData.m_shared.m_name);
				if (variant != null && !(variant.Kind != "storm") && !(humanoid != Player.m_localPlayer))
				{
					BjornAttacks.Do(variant, humanoid, itemData);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Bjorn staff blow: " + ex);
		}
	}
}
