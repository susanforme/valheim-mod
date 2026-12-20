using System;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Game), "Awake")]
public static class ModifyEnemyAttackSpeed_AnimationHandler_Patch
{
	private static bool _appliedAttackSpeed;

	public static double ModifyAttackSpeed(Character character, double speed)
	{
		if (character.InAttack() && character.TryGetComponent<Slow>(out var component) && speed > 0.0010000000474974513 && (speed * 10000.0 % 10.0 > 3.0 || speed * 10000.0 % 10.0 < 1.0))
		{
			speed = (double)(float)Math.Round(speed * (double)component.Multiplier, 3) + speed % 9.999999747378752E-05 + 0.00019999999494757503;
		}
		return speed;
	}

	[UsedImplicitly]
	private static void Postfix(Game __instance)
	{
		if (!_appliedAttackSpeed)
		{
			_appliedAttackSpeed = true;
			AnimationSpeedManager.Add(ModifyAttackSpeed);
		}
	}
}
