using AllInOne.SkillFeatures.Grid;
using System;
using BepInEx.Logging;
using HarmonyLib;
using Jotunn.Utils;

namespace AllInOne.SkillFeatures;

internal static class SkillModule
{
	// Skill definitions must exist before rates are bound. FinishRegistration
	// snapshots the same keys on every peer, including a headless server.
	internal static void Initialize(AllInOnePlugin host, Harmony harmony)
	{
		if (SkillServices.Started) return;
		var log = AllInOnePlugin.Log;
		SkillServices.Instance = host;
		SkillServices.HarmonyInstance = harmony;
		SkillServices.Log = log;
		SkillServices.Settings = new ExtraSkillsConfig();
		PerkConfig.Initialize();
		SkillServices.ModResourceLoader = new ModResourceLoader();
		SkillServices.ModResourceLoader.loadAssets();
		SkillServices.EmbeddedResourceBundle = AssetUtils.LoadAssetBundleFromResources(
			"ImpactfulSkills.AssetsEmbedded.impactfulskills", typeof(SkillModule).Assembly);

		Modcheck.CheckModCompat();
		RegisterSkillsSafe(log);
		SkillRegistry.NotifyAssetsReady();
		Gathering.SetupGatherables();
		Mining.SetupMining();
		AnimalWhisper.SetupAnimalSkill();
		BreedingRewards.Initialize();
		Voyaging.SetupSailingSkill();
		Hauling.SetupHaulingSkill();
		Forging.SetupForgingSkill();
		SkillCaps.SetupSkillCapMap();
		ExperienceRates.SetupSkillRateConfigs();
		ExperienceRates.RegisterIntegratedSkills();
		RunStage(log, "SkillsReworked", SkillsReworkedCompat.Warmup);
		RunStage(log, "OdinHorse", OdinHorseCompat.Warmup);
		RunStage(log, "MonsterMayhem", MonsterMayhemTamingCompat.Warmup);
		if (!Settings.Dedicated)
		{
			HaulingXPTracker.Create();
			TotalLevelHud.Ensure();
		}
		ReportCompatibility();
		SkillServices.Started = true;
	}

	// The plugin owns patching and unpatching. Exclude UI and input on the server.
	internal static bool ServerPatch(Type type)
	{
		if (type.Namespace != typeof(SkillModule).Namespace) return false;
		var owner = type;
		while (owner.DeclaringType != null) owner = owner.DeclaringType;
		return owner != typeof(AOEKeyHintPatch) && owner != typeof(AOEToggleHotkeyPatch) &&
			owner != typeof(CompendiumSkillPerks) && owner != typeof(ConsoleSkillNames) &&
			owner != typeof(TotalLevelHud) && owner != typeof(SkillCommands) &&
			owner != typeof(LevelUpMessage) && owner != typeof(SkillTooltipEnhancements) &&
			owner != typeof(UnlockMessages) && owner != typeof(TamingProgressHud) &&
			!SkillRegistry.IsDialogPatch(type);
	}

	internal static void ResetSession()
	{
		if (!SkillServices.Started) return;
		SkillGain.Reset();
		SharedKnowledge.Reset();
		BreedingRewards.ResetSession();
		Mining.ResetSession();
		CraftRewards.ResetSession();
		Gathering.ResetSession();
		WoodcuttingSeedReturn.ResetSession();
		if (!Settings.Dedicated)
		{
			PlantGrid.Reset();
			HaulingXPTracker.Reset();
		}
		SneakSpeedBonus.ResetRuntimeState();
		VitalitySkill.ResetRuntimeState();
		ArcanaSkill.ResetRuntimeState();
		EnduranceSkill.ResetRuntimeState();
		ExplorationSkill.ResetRuntimeState();
		FortitudeSkill.ResetRuntimeState();
		HaulingSkill.ResetRuntimeState();
		SailingSkill.ResetRuntimeState();
		TamingSkill.ResetRuntimeState();
		ResourceRegenerationBonus.ResetRuntimeState();
		SkillRuntime.InvalidateAllLevelCache();
		TotalLevelService.Invalidate();
		ResourceCapacityBonus.Invalidate();
	}

	internal static void Shutdown()
	{
		if (!SkillServices.Started) return;
		if (!Settings.Dedicated) TotalLevelHud.Release();
		SkillServices.Started = false;
		SkillServices.Settings = null;
		SkillServices.HarmonyInstance = null;
		SkillServices.ModResourceLoader = null;
		SkillServices.EmbeddedResourceBundle = null;
		SkillServices.Log = null;
		SkillServices.Instance = null;
	}

	private static void RunStage(ManualLogSource log, string name, Action action)
	{
		if (action == null)
		{
			return;
		}
		try
		{
			action();
		}
		catch (Exception ex)
		{
			log.LogError("[Skills] " + name + " failed. Remaining independent systems will continue. " + ex);
		}
	}

	private static void RegisterSkillsSafe(ManualLogSource log)
	{
		TryRegisterSkill(log, () => VitalitySkill.Instance, "VitalitySkill");
		TryRegisterSkill(log, () => ArcanaSkill.Instance, "ArcanaSkill");
		TryRegisterSkill(log, () => FortitudeSkill.Instance, "FortitudeSkill");
		TryRegisterSkill(log, () => EnduranceSkill.Instance, "EnduranceSkill");
		TryRegisterSkill(log, () => HaulingSkill.Instance, "HaulingSkill");
		TryRegisterSkill(log, () => ExplorationSkill.Instance, "ExplorationSkill");
		TryRegisterSkill(log, () => SailingSkill.Instance, "SailingSkill");
		TryRegisterSkill(log, () => TamingSkill.Instance, "TamingSkill");
	}

	private static void TryRegisterSkill(ManualLogSource log, Func<BaseSkill> getter, string skillName)
	{
		try
		{
			BaseSkill baseSkill = getter?.Invoke();
			if (baseSkill == null)
			{
				log.LogWarning("[Skills] Skill instance for " + skillName + " is null.");
			}
			else if (baseSkill.SkillType == Skills.SkillType.None)
			{
				log.LogWarning("[Skills] Skill " + skillName + " has SkillType.None after initialization. Check FixedSkillId / registration.");
			}
		}
		catch (Exception ex)
		{
			log.LogError("[Skills] Failed to initialize skill " + skillName + ". " + ex);
		}
	}

	private static void ReportCompatibility()
	{
		ExtraSkillsConfig settings = SkillServices.Settings;
		ManualLogSource log = SkillServices.Log;
		if (settings != null && log != null && settings.LogCompatibility.Value)
		{
			log.LogInfo("[Skills compatibility] BAO=" + ModPresenceCompat.IsBaoActive + ", MonsterMayhem=" + ModPresenceCompat.IsMonsterMayhemActive + " (Taming=" + MonsterMayhemTamingCompat.Status + "), SkillsReworked=" + SkillsReworkedCompat.IsActive + " (" + SkillsReworkedCompat.Version + "), DualMastery=" + ModPresenceCompat.IsDualMasteryActive + ", BetterArchery=" + ModPresenceCompat.IsBetterArcheryActive + ", OdinHorse=" + OdinHorseCompat.IsActive + " (" + OdinHorseCompat.Version + ", " + OdinHorseCompat.BindingStatus + "), Windstride=" + ModPresenceCompat.IsWindstrideBowAnimationsActive + ", NegativeSkills=" + NegativeSkillsCompat.IsActive + ", RuneforgingSkillId=" + 16050 + ", SRBindings={" + SkillsReworkedCompat.BindingStatus + "}");
		}
	}
}
