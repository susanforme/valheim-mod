using System;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;

namespace EpicLoot.MagicItemEffects;

public static class ModifyBlock
{
	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetDeflectionForce", new Type[] { typeof(int) })]
	private static class ModifyParry_ItemData_GetDeflectionForce_Patch
	{
		private static void Postfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (RunModifyBlockPatchs(__instance))
			{
				float deflectionForceValue = GetDeflectionForceValue(Player.m_localPlayer, __instance, __result, ModifyParryWindow.IsParry());
				__result = deflectionForceValue;
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetBaseBlockPower", new Type[] { typeof(int) })]
	private static class ModifyParry_ItemDrop_ItemData_GetBaseBlockPower_Patch
	{
		private static void Postfix(ItemDrop.ItemData __instance, ref float __result)
		{
			if (RunModifyBlockPatchs(__instance))
			{
				float blockPowerValue = GetBlockPowerValue(Player.m_localPlayer, __instance, __result, ModifyParryWindow.IsParry());
				__result = blockPowerValue;
			}
		}
	}

	public static bool RunModifyBlockPatchs(ItemDrop.ItemData item)
	{
		if (Player.m_localPlayer == null || ((Humanoid)Player.m_localPlayer).GetCurrentBlocker() != item)
		{
			return false;
		}
		return true;
	}

	public static float GetDeflectionForceValue(Player player, ItemDrop.ItemData item, float originalValue, bool didParry)
	{
		float num = GetMultiplier(player, MagicEffectType.ModifyBlockForce, item);
		if (didParry)
		{
			num += GetMultiplier(player, MagicEffectType.ModifyParry, item);
		}
		return originalValue + originalValue * num + GetDuelistDeflectionBonus(player, item);
	}

	public static float GetBlockPowerValue(Player player, ItemDrop.ItemData item, float originalValue, bool didParry)
	{
		float num = GetMultiplier(player, MagicEffectType.ModifyBlockPower, item);
		if (didParry)
		{
			num += GetMultiplier(player, MagicEffectType.ModifyParry, item);
		}
		return originalValue + originalValue * num + GetDuelistBlockBonus(player, item);
	}

	public static float GetMultiplier(Player player, string effectName, ItemDrop.ItemData item)
	{
		float multiplier = 0f;
		ModifyWithLowHealth.Apply(player, effectName, (string effect) =>
		{
			multiplier += MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, item, effect, 0.01f);
		});
		return multiplier;
	}

	public static float GetDuelistDeflectionBonus(Player player, ItemDrop.ItemData item)
	{
		float result = 0f;
		if ((player == null || ((Humanoid)player).m_leftItem == null) && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, MagicEffectType.Duelist, out var effectValue, 0.01f))
		{
			result = ModifyDamage.GetDamageWithMagicEffects(item).EpicLootGetTotalDamage() / 2f * effectValue;
		}
		return result;
	}

	public static float GetDuelistBlockBonus(Player player, ItemDrop.ItemData item)
	{
		float result = 0f;
		if ((player == null || ((Humanoid)player).m_leftItem == null) && MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, item, MagicEffectType.Duelist, out var effectValue, 0.01f))
		{
			result = ModifyDamage.GetDamageWithMagicEffects(item).EpicLootGetTotalDamage() * effectValue;
		}
		return result;
	}
}
