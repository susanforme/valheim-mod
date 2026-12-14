using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class CombatSkillIdentities
{
	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static class CharacterDamagePatch
	{
		[HarmonyPrefix]
		[HarmonyPriority(200)]
		private static void Prefix(Character __instance, HitData hit)
		{
			Apply(__instance, hit);
		}
	}

	[HarmonyPatch(typeof(Character), "AddStaggerDamage")]
	private static class PlayerStaggerPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Character __instance, ref float damage)
		{
			Player player = __instance as Player;
			if (Enabled && !(player == null))
			{
				ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
				if (currentWeapon != null && currentWeapon.m_shared != null && currentWeapon.m_shared.m_skillType == VanillaSkillTypes.Fists)
				{
					float num = SkillRuntime.SignedFactor(player, VanillaSkillTypes.Fists);
					damage *= Mathf.Max(0.1f, 1f - Budget * num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "GetAttackStamina")]
	private static class SecondaryStaminaPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Attack __instance, ref float __result)
		{
			if (!Enabled || __instance == null)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null)
			{
				return;
			}
			ItemDrop.ItemData currentWeapon = localPlayer.GetCurrentWeapon();
			if (currentWeapon == null || currentWeapon.m_shared == null)
			{
				return;
			}
			Type type = currentWeapon.m_shared.GetType();
			if (s_sharedDataType != type)
			{
				s_sharedDataType = type;
				CombatSkillIdentities.s_secondaryAttackField = AccessTools.Field(type, "m_secondaryAttack");
			}
			FieldInfo s_secondaryAttackField = CombatSkillIdentities.s_secondaryAttackField;
			if (!(s_secondaryAttackField == null) && typeof(Attack).IsAssignableFrom(s_secondaryAttackField.FieldType) && s_secondaryAttackField.GetValue(currentWeapon.m_shared) is Attack attack && attack == __instance)
			{
				Skills.SkillType skillType = currentWeapon.m_shared.m_skillType;
				if (skillType == Skills.SkillType.Spears)
				{
					float num = SkillRuntime.SignedFactor(localPlayer, skillType);
					__result *= Mathf.Max(0.1f, 1f - Budget * 0.5f * num);
				}
			}
		}
	}

	private struct BlockState
	{
		internal bool Applied;

		internal FieldInfo Field;

		internal float Original;
	}

	[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
	private static class BlockStaminaIdentityPatch
	{
		[HarmonyPrefix]
		private static void Prefix(Humanoid __instance, ref BlockState __state)
		{
			__state = default(BlockState);
			Player player = __instance as Player;
			if (!Enabled || player == null)
			{
				return;
			}
			float num = SkillRuntime.SignedFactor(player, Skills.SkillType.Blocking);
			if (!Mathf.Approximately(num, 0f))
			{
				FieldInfo blockStaminaDrainField = BlockStaminaDrainField;
				if (!(blockStaminaDrainField == null) && !(blockStaminaDrainField.FieldType != typeof(float)))
				{
					object obj = ((blockStaminaDrainField.DeclaringType != null && blockStaminaDrainField.DeclaringType.IsAssignableFrom(__instance.GetType())) ? __instance : player);
					float num2 = (float)blockStaminaDrainField.GetValue(obj);
					blockStaminaDrainField.SetValue(obj, Mathf.Max(0f, num2 * (1f - Budget * num)));
					__state.Applied = true;
					__state.Field = blockStaminaDrainField;
					__state.Original = num2;
				}
			}
		}

		[HarmonyPostfix]
		private static void Postfix(Humanoid __instance, BlockState __state)
		{
			Restore(__instance, __state);
		}

		[HarmonyFinalizer]
		private static Exception Finalizer(Humanoid __instance, BlockState __state, Exception __exception)
		{
			Restore(__instance, __state);
			return __exception;
		}

		private static void Restore(Humanoid instance, BlockState state)
		{
			if (!state.Applied || instance == null || state.Field == null)
			{
				return;
			}
			try
			{
				state.Field.SetValue(instance, state.Original);
			}
			catch
			{
			}
		}
	}

	private static readonly FieldInfo HitStaggerMultiplierField = AccessTools.Field(typeof(HitData), "m_staggerMultiplier");

	private static readonly FieldInfo HitBackstabBonusField = AccessTools.Field(typeof(HitData), "m_backstabBonus");

	// Optional on older game builds. Current HitData has no secondary flag.
	private static readonly FieldInfo HitSecondaryField = typeof(HitData).GetField("m_secondary",
		BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);

	private static readonly FieldInfo HitPushForceField = AccessTools.Field(typeof(HitData), "m_pushForce");

	private static readonly FieldInfo BlockStaminaDrainField = AccessTools.Field(typeof(Humanoid), "m_blockStaminaDrain") ?? AccessTools.Field(typeof(Player), "m_blockStaminaDrain");

	private static Type s_sharedDataType;

	private static FieldInfo s_secondaryAttackField;

	private static float Budget => SkillServices.Settings?.CombatIdentityPowerBudgetAt100.Value ?? 0.04f;

	private static bool Enabled => SkillServices.Settings == null || SkillServices.Settings.CombatIdentitiesEnabled.Value;

	private static void Apply(Character target, HitData hit)
	{
		if (!Enabled || target == null || hit == null)
		{
			return;
		}
		Character attacker = hit.GetAttacker();
		Player player = attacker as Player;
		if (player == null)
		{
			return;
		}
		Skills.SkillType skill = hit.m_skill;
		float num = Mathf.Clamp(SkillRuntime.GetLevel(player, skill) / 100f, -1f, 1f);
		if (Mathf.Approximately(num, 0f))
		{
			return;
		}
		float num2 = Budget * num;
		switch (skill)
		{
		case Skills.SkillType.Swords:
			if (target.IsStaggering())
			{
				hit.m_damage.Modify(1f + num2);
			}
			return;
		case Skills.SkillType.Clubs:
			MultiplyFloat(hit, HitStaggerMultiplierField, 1f + num2);
			return;
		case Skills.SkillType.Axes:
			hit.m_damage.Modify(1f + num2 * 0.5f);
			MultiplyFloat(hit, HitStaggerMultiplierField, 1f + num2 * 0.5f);
			return;
		case Skills.SkillType.Knives:
		{
			float num3 = GetFloat(hit, HitBackstabBonusField, 1f);
			if (num3 > 1.01f)
			{
				hit.m_damage.Modify(1f + num2);
			}
			return;
		}
		case Skills.SkillType.Polearms:
			if (GetBool(hit, HitSecondaryField, fallback: false))
			{
				MultiplyFloat(hit, HitStaggerMultiplierField, 1f + num2 * 0.5f);
				MultiplyFloat(hit, HitPushForceField, 1f + num2 * 0.5f);
				return;
			}
			break;
		}
		if (skill != VanillaSkillTypes.Fists)
		{
		}
	}

	private static bool GetBool(object owner, FieldInfo field, bool fallback)
	{
		if (owner == null || field == null || field.FieldType != typeof(bool))
		{
			return fallback;
		}
		try
		{
			return (bool)field.GetValue(owner);
		}
		catch
		{
			return fallback;
		}
	}

	private static float GetFloat(object owner, FieldInfo field, float fallback)
	{
		if (owner == null || field == null || field.FieldType != typeof(float))
		{
			return fallback;
		}
		try
		{
			return (float)field.GetValue(owner);
		}
		catch
		{
			return fallback;
		}
	}

	private static void MultiplyFloat(object owner, FieldInfo field, float multiplier)
	{
		if (owner == null || field == null || field.FieldType != typeof(float))
		{
			return;
		}
		try
		{
			field.SetValue(owner, Mathf.Max(0f, (float)field.GetValue(owner) * multiplier));
		}
		catch
		{
		}
	}
}
