using System;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using AdventureBackpacks.Extensions;
using HarmonyLib;

namespace AllInOne.InventoryFeatures.Equipment;

public static class SEManPatches
{
	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(int),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	internal static class AddStatusEffectPatch
	{
		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(SEMan __instance, int nameHash, ref StatusEffect __result)
		{
			if (!PlayerPatches.PlayerUpdateEnvStatusEffectsPatch.IsUpdatingEnvStatusEffects)
			{
				return true;
			}
			if (__instance.m_character != Player.m_localPlayer)
			{
				return true;
			}
			EffectsBase value2;
			if (nameHash == SEMan.s_statusEffectWet)
			{
				if (EffectsFactory.EffectList.TryGetValue(BackpackEffect.WaterResistance, out var value) && value != null && value.IsEffectActive(Player.m_localPlayer))
				{
					__result = null;
					return false;
				}
			}
			else if (nameHash == SEMan.s_statusEffectCold && EffectsFactory.EffectList.TryGetValue(BackpackEffect.ColdResistance, out value2) && value2 != null && value2.IsEffectActive(Player.m_localPlayer))
			{
				__result = null;
				return false;
			}
			return true;
		}
	}
}
