using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Game), "Awake")]
public static class ModifyAttackSpeed_ApplyAnimationHandler_Patch
{
	internal static bool appliedAttackSpeed;

	public static double ModifyAttackSpeed(Character character, double speed)
	{
		if (character is Player player && player.InAttack() && ((Humanoid)player).m_currentAttack != null)
		{
			speed *= 1.0 + (double)player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyAttackSpeed, 0.01f);
			if (ModifyWithLowHealth.PlayerHasLowHealth(player))
			{
				speed *= 1.0 + (double)player.GetTotalActiveMagicEffectValue(ModifyWithLowHealth.EffectNameWithLowHealth(MagicEffectType.ModifyAttackSpeed), 0.01f);
			}
		}
		return speed;
	}

	[UsedImplicitly]
	private static void Postfix(Game __instance)
	{
		if (!appliedAttackSpeed)
		{
			AnimationSpeedManager.Add((Character character, double speed) => ModifyAttackSpeed(character, speed));
			appliedAttackSpeed = true;
		}
	}
}
