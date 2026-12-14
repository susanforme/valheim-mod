using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using ImpactfulSkills.compatibility;
using ImpactfulSkills.modules;
using ImpactfulSkills.patches;
using Jotunn.Entities;
using Jotunn.Managers;
using Jotunn.Utils;
using UnityEngine;

namespace ImpactfulSkills;

internal class ImpactfulSkills
{
	public const string PluginGUID = "MidnightsFX.ImpactfulSkills";

	public const string PluginName = "ImpactfulSkills";

	public const string PluginVersion = "0.27.0";

	public ValConfig cfg;

	internal static AssetBundle EmbeddedResourceBundle;

	public static ManualLogSource Log;

	internal void Initialize()
	{
		Log = AllInOne.AllInOnePlugin.Log;
		cfg = new ValConfig(AllInOne.Settings.File);
		EmbeddedResourceBundle = AssetUtils.LoadAssetBundleFromResources("ImpactfulSkills.AssetsEmbedded.impactfulskills", typeof(ImpactfulSkills).Assembly);
		Gathering.SetupGatherables();
		Mining.SetupMining();
		AnimalWhisper.SetupAnimalSkill();
		Voyaging.SetupSailingSkill();
		Hauling.SetupHaulingSkill();
		Forging.SetupForgingSkill();
		SkillCaps.SetupSkillCapMap();
		if (!AllInOne.Settings.Dedicated) HaulingXPTracker.Create();
		SkillRates.SetupSkillRateConfigs();
		SkillRates.RegisterIntegratedSkills();
		Modcheck.CheckModCompat();
	}
}
