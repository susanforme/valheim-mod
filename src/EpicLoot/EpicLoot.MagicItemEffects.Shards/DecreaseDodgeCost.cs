using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class DecreaseDodgeCost
{
	[HarmonyPatch(typeof(Player), "GetEquipmentDodgeStaminaModifier")]
	private static class GetEquipmentDodgeStaminaModifier_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Player __instance, ref float __result)
		{
			if (!(__instance != Player.m_localPlayer))
			{
				__result -= __instance.GetTotalActiveMagicEffectValue(MagicEffectType.DecreaseDodgeCost, 0.01f);
			}
		}
	}
}
