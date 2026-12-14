using System;

namespace AllInOne.SkillFeatures;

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
		new BonusSkill(BonusStaminaSkills.Swim, () => Skills.SkillType.Swim, () => PerkConfig.EnableSwimming.Value),
		new BonusSkill(BonusStaminaSkills.Fishing, () => Skills.SkillType.Fishing, () => true),
		new BonusSkill(BonusStaminaSkills.Sneak, () => Skills.SkillType.Sneak, () => PerkConfig.EnableStealth.Value),
		new BonusSkill(BonusStaminaSkills.Jump, () => Skills.SkillType.Jump, () => PerkConfig.EnableJump.Value),
		new BonusSkill(BonusStaminaSkills.Dodge, () => Skills.SkillType.Dodge, () => PerkConfig.EnableDodge.Value),
		new BonusSkill(BonusStaminaSkills.Ride, () => Skills.SkillType.Ride, () => PerkConfig.EnableRide.Value),
		new BonusSkill(BonusStaminaSkills.Woodcutting, () => Skills.SkillType.WoodCutting, () => PerkConfig.EnableWoodcutting.Value),
		new BonusSkill(BonusStaminaSkills.Mining, () => Skills.SkillType.Pickaxes, () => PerkConfig.EnableMining.Value),
		new BonusSkill(BonusStaminaSkills.Run, () => Skills.SkillType.Run, () => PerkConfig.EnableRun.Value),
		new BonusSkill(BonusStaminaSkills.Hauling, () => Hauling.HaulingSkill, () => PerkConfig.EnableHauling.Value)
	};

	private static readonly BonusSkill[] EitrSkills = new BonusSkill[2]
	{
		new BonusSkill(BonusEitrSkills.BloodMagic, () => Skills.SkillType.BloodMagic, () => PerkConfig.EnableBloodMagic.Value),
		new BonusSkill(BonusEitrSkills.ElementalMagic, () => Skills.SkillType.ElementalMagic, () => PerkConfig.EnableElementalMagic.Value)
	};

	internal static void Apply(Player __instance, ref float stamina, ref float eitr)
	{
		if ((bool)__instance && Player.m_localPlayerExists && !(__instance != Player.m_localPlayer))
		{
			if (PerkConfig.EnableExtraStamina.Value)
			{
				stamina += GetExtraBaseStat(__instance, StaminaSkills, (int)PerkConfig.EnableExtraStaminaSkills.Value, PerkConfig.ExtraStaminaPerSkill.Value);
			}
			if (PerkConfig.EnableExtraEitr.Value)
			{
				eitr += GetExtraBaseStat(__instance, EitrSkills, (int)PerkConfig.EnableExtraEitrSkills.Value, PerkConfig.ExtraEitrPerSkill.Value);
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
