using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class RescueSettings
{
	internal static ConfigEntry<bool> TeamRescue;
	internal static ConfigEntry<int> BleedoutSeconds;
	internal static ConfigEntry<int> AllyRange;
	internal static ConfigEntry<int> RescueRange;
	internal static ConfigEntry<int> RescueSeconds;
	internal static ConfigEntry<int> RescueContributionPercent;
	internal static ConfigEntry<int> ReviveHealthPercent;
	internal static ConfigEntry<int> ReviveStaminaPercent;
	internal static ConfigEntry<int> ReviveProtectionSeconds;
	internal static ConfigEntry<int> WoundedSeconds;
	internal static ConfigEntry<bool> InterruptOnDamage;
	internal static ConfigEntry<int> BleedoutMultiplier;
	internal static ConfigEntry<float> CrawlSpeed;
	internal static ConfigEntry<KeyCode> CallForHelpKey;

	internal static void Bind()
	{
		TeamRescue = Settings.Bind("1. Death", "TeamRescue", true,
			Loc.T("rescue.TeamRescue"), Loc.T("rescue.TeamRescue.help"));
		BleedoutSeconds = Settings.Bind("1. Death", "BleedoutSeconds", 45,
			Loc.T("rescue.BleedoutSeconds"), Loc.T("rescue.BleedoutSeconds.help"), new AcceptableValueRange<int>(5, 180));
		AllyRange = Settings.Bind("1. Death", "AllyRange", 100,
			Loc.T("rescue.AllyRange"), Loc.T("rescue.AllyRange.help"), new AcceptableValueRange<int>(5, 250));
		RescueRange = Settings.Bind("1. Death", "RescueRange", 3,
			Loc.T("rescue.RescueRange"), Loc.T("rescue.RescueRange.help"), new AcceptableValueRange<int>(1, 6));
		RescueSeconds = Settings.Bind("1. Death", "RescueSeconds", 4,
			Loc.T("rescue.RescueSeconds"), Loc.T("rescue.RescueSeconds.help"), new AcceptableValueRange<int>(1, 15));
		RescueContributionPercent = Settings.Bind("1. Death", "RescueContributionPercent", 50,
			Loc.T("rescue.RescueContributionPercent"), Loc.T("rescue.RescueContributionPercent.help"), new AcceptableValueRange<int>(0, 75));
		ReviveHealthPercent = Settings.Bind("1. Death", "ReviveHealthPercent", 25,
			Loc.T("rescue.ReviveHealthPercent"), Loc.T("rescue.ReviveHealthPercent.help"), new AcceptableValueRange<int>(1, 100));
		ReviveStaminaPercent = Settings.Bind("1. Death", "ReviveStaminaPercent", 30,
			Loc.T("rescue.ReviveStaminaPercent"), Loc.T("rescue.ReviveStaminaPercent.help"), new AcceptableValueRange<int>(0, 100));
		ReviveProtectionSeconds = Settings.Bind("1. Death", "ReviveProtectionSeconds", 2,
			Loc.T("rescue.ReviveProtectionSeconds"), Loc.T("rescue.ReviveProtectionSeconds.help"), new AcceptableValueRange<int>(0, 10));
		WoundedSeconds = Settings.Bind("1. Death", "WoundedSeconds", 120,
			Loc.T("rescue.WoundedSeconds"), Loc.T("rescue.WoundedSeconds.help"), new AcceptableValueRange<int>(0, 600));
		InterruptOnDamage = Settings.Bind("1. Death", "InterruptOnDamage", true,
			Loc.T("rescue.InterruptOnDamage"), Loc.T("rescue.InterruptOnDamage.help"));
		BleedoutMultiplier = Settings.Bind("1. Death", "BleedoutMultiplier", 10,
			Loc.T("rescue.BleedoutMultiplier"), Loc.T("rescue.BleedoutMultiplier.help"), new AcceptableValueRange<int>(2, 30));
		CrawlSpeed = Settings.Bind("1. Death", "CrawlSpeed", 0.6f,
			Loc.T("rescue.CrawlSpeed"), Loc.T("rescue.CrawlSpeed.help"), new AcceptableValueRange<float>(0, 2));
		CallForHelpKey = Settings.Bind("1. Death", "CallForHelpKey", KeyCode.G,
			Loc.T("rescue.CallForHelpKey"), Loc.T("rescue.CallForHelpKey.help"));
	}
}
