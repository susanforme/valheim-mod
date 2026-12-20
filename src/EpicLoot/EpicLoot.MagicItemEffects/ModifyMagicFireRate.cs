using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

public class ModifyMagicFireRate
{
	[HarmonyPatch(typeof(Attack), "UpdateProjectile")]
	public static class ModifyFireRate_Attack_UpdateProjectile_Patch
	{
		public static void Prefix(Attack __instance, out float __state)
		{
			__state = -1f;
			if (__instance.m_projectileBursts > 1 && __instance.m_character is Player player)
			{
				string fireRateEffect = GetFireRateEffect(__instance.GetWeapon());
				if (fireRateEffect != null && player.HasActiveMagicEffect(fireRateEffect, out var effectValue, 0.01f))
				{
					__state = __instance.m_burstInterval;
					__instance.m_burstInterval *= 1f - effectValue;
				}
			}
		}

		public static void Postfix(Attack __instance, float __state)
		{
			if (__state >= 0f)
			{
				__instance.m_burstInterval = __state;
			}
		}
	}

	[HarmonyPatch(typeof(Game), "Awake")]
	private static class Game_Awake_Patch
	{
		private static bool _registered;

		[UsedImplicitly]
		private static void Postfix()
		{
			if (!_registered)
			{
				_registered = true;
				AnimationSpeedManager.Add(ModifyFireAnimationSpeed);
			}
		}
	}

	private static string GetFireRateEffect(ItemDrop.ItemData weapon)
	{
		if (weapon?.m_shared == null)
		{
			return null;
		}
		if (weapon.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Bow)
		{
			return MagicEffectType.ModifyFireRate;
		}
		Skills.SkillType skillType = weapon.m_shared.m_skillType;
		if (skillType != Skills.SkillType.ElementalMagic && skillType != Skills.SkillType.BloodMagic)
		{
			return null;
		}
		return MagicEffectType.ModifyMagicFireRate;
	}

	public static double ModifyFireAnimationSpeed(Character character, double speed)
	{
		if (!(character is Player player) || !player.InAttack() || ((Humanoid)player).m_currentAttack == null)
		{
			return speed;
		}
		Attack currentAttack = ((Humanoid)player).m_currentAttack;
		if (currentAttack.m_attackType != Attack.AttackType.Projectile || currentAttack.m_projectileBursts > 1)
		{
			return speed;
		}
		string fireRateEffect = GetFireRateEffect(currentAttack.GetWeapon());
		if (fireRateEffect == null)
		{
			return speed;
		}
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(fireRateEffect, 0.01f);
		if (!(totalActiveMagicEffectValue > 0f))
		{
			return speed;
		}
		return speed * (1.0 + (double)totalActiveMagicEffectValue);
	}
}
