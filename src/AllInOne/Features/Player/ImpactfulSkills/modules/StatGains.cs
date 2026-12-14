using System;
using HarmonyLib;
using ImpactfulSkills.patches;

namespace ImpactfulSkills.modules;

[HarmonyPatch]
internal static class StatGains
{
	[Flags]
	public enum BonusStaminaSkills
	{
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Swim")]
		Swim = 1,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Fishing")]
		Fishing = 2,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Sneak")]
		Sneak = 4,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Jump")]
		Jump = 8,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Dodge")]
		Dodge = 0x10,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Ride")]
		Ride = 0x20,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Woodcutting")]
		Woodcutting = 0x40,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Mining")]
		Mining = 0x80,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Run")]
		Run = 0x100,
		[AllInOne.LocalizedDescription("extensions.enum.BonusStaminaSkills.Hauling")]
		Hauling = 0x200
	}

	[Flags]
	public enum BonusEitrSkills
	{
		[AllInOne.LocalizedDescription("extensions.enum.BonusEitrSkills.BloodMagic")]
		BloodMagic = 1,
		[AllInOne.LocalizedDescription("extensions.enum.BonusEitrSkills.ElementalMagic")]
		ElementalMagic = 2
	}

	private sealed class BonusSkill
	{
		public readonly int Flag;

		public readonly Func<Skills.SkillType> Skill;

		public readonly Func<bool> Enabled;

		public BonusSkill(Enum flag, Func<Skills.SkillType> skill, Func<bool> enabled)
		{
			Flag = Convert.ToInt32(flag);
			Skill = skill;
			Enabled = enabled;
		}
	}

	internal static readonly BonusStaminaSkills AllStaminaSkills = AllFlags<BonusStaminaSkills>();

	internal static readonly BonusEitrSkills AllEitrSkills = AllFlags<BonusEitrSkills>();

	private static readonly BonusSkill[] StaminaSkills = new BonusSkill[10]
	{
		new BonusSkill(BonusStaminaSkills.Swim, () => Skills.SkillType.Swim, () => ValConfig.EnableSwimming.Value),
		new BonusSkill(BonusStaminaSkills.Fishing, () => Skills.SkillType.Fishing, () => true),
		new BonusSkill(BonusStaminaSkills.Sneak, () => Skills.SkillType.Sneak, () => ValConfig.EnableStealth.Value),
		new BonusSkill(BonusStaminaSkills.Jump, () => Skills.SkillType.Jump, () => ValConfig.EnableJump.Value),
		new BonusSkill(BonusStaminaSkills.Dodge, () => Skills.SkillType.Dodge, () => ValConfig.EnableDodge.Value),
		new BonusSkill(BonusStaminaSkills.Ride, () => Skills.SkillType.Ride, () => ValConfig.EnableRide.Value),
		new BonusSkill(BonusStaminaSkills.Woodcutting, () => Skills.SkillType.WoodCutting, () => ValConfig.EnableWoodcutting.Value),
		new BonusSkill(BonusStaminaSkills.Mining, () => Skills.SkillType.Pickaxes, () => ValConfig.EnableMining.Value),
		new BonusSkill(BonusStaminaSkills.Run, () => Skills.SkillType.Run, () => ValConfig.EnableRun.Value),
		new BonusSkill(BonusStaminaSkills.Hauling, () => Hauling.HaulingSkill, () => ValConfig.EnableHauling.Value)
	};

	private static readonly BonusSkill[] EitrSkills = new BonusSkill[2]
	{
		new BonusSkill(BonusEitrSkills.BloodMagic, () => Skills.SkillType.BloodMagic, () => ValConfig.EnableBloodMagic.Value),
		new BonusSkill(BonusEitrSkills.ElementalMagic, () => Skills.SkillType.ElementalMagic, () => ValConfig.EnableElementalMagic.Value)
	};

	private static float BaseStamina = float.NaN;

	[HarmonyPostfix]
	[HarmonyPatch(typeof(Player), "SetLocalPlayer")]
	private static void CacheBaseStats(Player __instance)
	{
		if ((bool)__instance && !(__instance != Player.m_localPlayer) && float.IsNaN(BaseStamina))
		{
			BaseStamina = __instance.m_baseStamina;
		}
	}

	[HarmonyPostfix]
	[HarmonyPriority(200)]
	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	private static void UpdateMaxStats(Player __instance, ref float stamina, ref float eitr)
	{
		if ((bool)__instance && Player.m_localPlayerExists && !(__instance != Player.m_localPlayer))
		{
			if (ValConfig.EnableExtraStamina.Value)
			{
				stamina += GetExtraBaseStat(__instance, StaminaSkills, (int)ValConfig.EnableExtraStaminaSkills.Value, ValConfig.ExtraStaminaPerSkill.Value);
			}
			if (ValConfig.EnableExtraEitr.Value)
			{
				eitr += GetExtraBaseStat(__instance, EitrSkills, (int)ValConfig.EnableExtraEitrSkills.Value, ValConfig.ExtraEitrPerSkill.Value);
			}
		}
	}

	private static float GetExtraBaseStat(Player __instance, BonusSkill[] bonusSkills, int selectedSkills, float bonusPerSkill)
	{
		float num = 0f;
		foreach (BonusSkill bonusSkill in bonusSkills)
		{
			if ((selectedSkills & bonusSkill.Flag) != 0 && bonusSkill.Enabled())
			{
				num += bonusPerSkill * __instance.GetBonusSkillFactor(bonusSkill.Skill());
			}
		}
		return num;
	}

	private static T AllFlags<T>() where T : Enum
	{
		int num = 0;
		foreach (object value in Enum.GetValues(typeof(T)))
		{
			num |= Convert.ToInt32(value);
		}
		return (T)Enum.ToObject(typeof(T), num);
	}
}
