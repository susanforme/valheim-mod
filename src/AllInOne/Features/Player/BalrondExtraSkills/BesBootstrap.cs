using System;
using BalrondExtraSkills.Compatibility;
using BepInEx.Logging;
using HarmonyLib;
using ServerSync;

namespace BalrondExtraSkills;

internal static class BesBootstrap
{
	internal static void Start(BepInEx.BaseUnityPlugin plugin, ManualLogSource log)
	{
		if (plugin == null)
		{
			throw new ArgumentNullException("plugin");
		}
		if (log == null)
		{
			throw new ArgumentNullException("log");
		}
		if (!BesRuntime.Started)
		{
			BesRuntime.Instance = plugin;
			BesRuntime.Log = log;
			log.LogInfo("[BES bootstrap 1/8] Initializing ServerSync and configuration.");
			var configSync = AllInOne.Settings.Sync;
			ExtraSkillsConfig extraSkillsConfig = new ExtraSkillsConfig(plugin, configSync);
			BesRuntime.ConfigSyncInstance = configSync;
			BesRuntime.Settings = extraSkillsConfig;
			log.LogInfo("[BES config] Bound configuration entries: Sailing=" + (extraSkillsConfig.SailingEnabled != null) + ", Taming=" + (extraSkillsConfig.TamingEnabled != null) + ", TotalHUD=" + (extraSkillsConfig.TotalHudEnabled != null) + ".");
			log.LogInfo("[BES bootstrap 2/8] Initializing Harmony.");
			Harmony harmony = new Harmony("balrond.astafaraios.BalrondExtraSkills");
			BesRuntime.HarmonyInstance = harmony;
			log.LogInfo("[BES bootstrap 4/8] Applying Harmony patches for the current Valheim API.");
			RunStage(log, "Harmony compatibility registration", delegate
			{
				HarmonyCompat.PatchAssembly(harmony, typeof(Launch).Assembly, log);
			});
			RunStage(log, "Harmony diagnostics", delegate
			{
				PatchDiagnostics.Report(log);
			});
			log.LogInfo("[BES bootstrap 5/8] Loading embedded assets.");
			RunStage(log, "embedded asset loading", delegate
			{
				BesRuntime.ModResourceLoader = new ModResourceLoader();
				BesRuntime.ModResourceLoader.loadAssets();
			});
			log.LogInfo("[BES bootstrap 6/8] Registering custom skills.");
			RegisterSkillsSafe(log);
			log.LogInfo("[BES bootstrap 7/8] Refreshing skill assets and definitions.");
			RunStage(log, "skill definition refresh", BalrondSkillSystem.NotifyAssetsReady);
			log.LogInfo("[BES bootstrap 8/8] Warming compatibility bridges and HUD.");
			RunStage(log, "SkillsReworked compatibility warmup", SkillsReworkedCompat.Warmup);
			RunStage(log, "OdinHorse compatibility warmup", OdinHorseCompat.Warmup);
			RunStage(log, "MonsterMayhem Taming compatibility warmup", MonsterMayhemTamingCompat.Warmup);
			if (!AllInOne.Settings.Dedicated) RunStage(log, "Total Level HUD initialization", TotalLevelHud.Ensure);
			RunStage(log, "compatibility report", ReportCompatibility);
			BesRuntime.Started = true;
			log.LogInfo("BalrondExtraSkills 0.4.6 loaded with ServerSync.");
		}
	}

	internal static void Stop()
	{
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
		TotalLevelHud.Release();
		try
		{
			BesRuntime.HarmonyInstance?.UnpatchSelf();
		}
		catch (Exception ex)
		{
			if (BesRuntime.Log != null)
			{
				BesRuntime.Log.LogError("BalrondExtraSkills: Failed during Harmony shutdown. " + ex);
			}
		}
		finally
		{
			BesRuntime.Started = false;
			BesRuntime.Settings = null;
			BesRuntime.ConfigSyncInstance = null;
			BesRuntime.HarmonyInstance = null;
			BesRuntime.ModResourceLoader = null;
			BesRuntime.Log = null;
			BesRuntime.Instance = null;
		}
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
			log.LogError("[BES bootstrap] " + name + " failed. Remaining independent systems will continue. " + ex);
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
				log.LogWarning("BalrondExtraSkills: Skill instance for " + skillName + " is null.");
			}
			else if (baseSkill.SkillType == Skills.SkillType.None)
			{
				log.LogWarning("BalrondExtraSkills: Skill " + skillName + " has SkillType.None after initialization. Check FixedSkillId / registration.");
			}
		}
		catch (Exception ex)
		{
			log.LogError("BalrondExtraSkills: Failed to initialize skill " + skillName + ". " + ex);
		}
	}

	private static void ReportCompatibility()
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		ManualLogSource log = BesRuntime.Log;
		if (settings != null && log != null && settings.LogCompatibility.Value)
		{
			log.LogInfo("[BES compatibility] BAO=" + ModPresenceCompat.IsBaoActive + ", MonsterMayhem=" + ModPresenceCompat.IsMonsterMayhemActive + " (Taming=" + MonsterMayhemTamingCompat.Status + "), SkillsReworked=" + SkillsReworkedCompat.IsActive + " (" + SkillsReworkedCompat.Version + "), DualMastery=" + ModPresenceCompat.IsDualMasteryActive + ", BetterArchery=" + ModPresenceCompat.IsBetterArcheryActive + ", OdinHorse=" + OdinHorseCompat.IsActive + " (" + OdinHorseCompat.Version + ", " + OdinHorseCompat.BindingStatus + "), Windstride=" + ModPresenceCompat.IsWindstrideBowAnimationsActive + ", NegativeSkills=" + NegativeSkillsCompat.IsActive + ", RuneforgingSkillId=" + 16050 + ", SRBindings={" + SkillsReworkedCompat.BindingStatus + "}");
		}
	}
}
