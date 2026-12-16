using System;
using HarmonyLib;

namespace ImmersiveTrader.Weapons;

[HarmonyPatch(typeof(Attack), "Start")]
internal static class BjornAttackStart
{
	private static void Postfix(bool __result, Humanoid character, ItemDrop.ItemData weapon)
	{
		if (!__result || character == null || weapon == null || weapon.m_shared == null || character != Player.m_localPlayer)
		{
			return;
		}
		try
		{
			BjornStaff.Variant variant = BjornStaff.Find(weapon.m_shared.m_name);
			if (variant != null)
			{
				BjornAttacks.Face(character);
				if (variant.Kind == "wisp")
				{
					BjornAttacks.Do(variant, character, weapon);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Bjorn staff cast: " + ex);
		}
	}
}
