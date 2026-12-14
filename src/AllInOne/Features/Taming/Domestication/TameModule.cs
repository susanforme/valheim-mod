// LetMeTameYou 0.1.1 by Meldurson. Configuration and lifecycle use AllInOne.
using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using Newtonsoft.Json;
using ServerSync;
using UnityEngine;

namespace AllInOne.Domestication;

[HarmonyPatch]
internal static class TameModule
{
	private const string General = "Tame - General", Recipes = "Tame - Recipes";
	internal static ConfigEntry<bool> debugout, hatchlingEgg, useTamingTool, increaseHoverWidth, canHandFeed;
	internal static ConfigEntry<int> increasedInteractDistance, maxTamingLevel;
	internal static ConfigEntry<float> hatchingTime, followDistMulti, HoverWidthMultiplier, TamedFedMultiplier;
	internal static ConfigEntry<string> TamingTool_Recipe, TamingTool_Station;
	internal static Dictionary<string,TameRules> Rules = new();
	private static CustomSyncedValue<string> list;
	private sealed class Startup
	{
		public string Overrides;
		public bool Hatch;
		public float Time;
	}
	internal static bool Hatch { get; private set; }
	internal static float HatchTime { get; private set; }

	private static void ApplyStartup(string payload)
	{
		Rules = new();
		var data = JsonConvert.DeserializeObject<Startup>(payload);
		Rules = TameRules.Parse(data.Overrides);
		Hatch = data.Hatch;
		HatchTime = data.Time;
	}
	private static ZNetScene scene;
	private static bool ready, failed, refreshRecipe, leaving;
	private static float loadDeadline;
	internal static bool Active => ready && !failed && !leaving && Settings.Ready && scene && scene == ZNetScene.instance;

	internal static void Initialize()
	{
		string group = Loc.T("TameModule.Creature_taming");
		debugout = Settings.Module(General, "Debug Output", false, group, Loc.T("CraftFromContainers.Debug_Output"), Loc.T("config.TameModule.Debug_Output.help"), local:true);
		hatchlingEgg = Settings.Module(General, "Hatchling Egg", true, group, Loc.T("TameModule.Hatchling_Egg"), Loc.T("config.TameModule.Hatchling_Egg.help"));
		hatchingTime = Settings.Module(General, "Hatching Time", 1800f, group, Loc.T("TameModule.Hatching_Time"), Loc.T("config.TameModule.Hatching_Time.help"), range:new AcceptableValueRange<float>(1, 864000));
		useTamingTool = Settings.Module(General, "useTamingTool", true, group, Loc.T("TameModule.use_Taming_Tool"), Loc.T("config.TameModule.useTamingTool.help"));
		maxTamingLevel = Settings.Module(General, "maxTamingLevel", -1, group, Loc.T("TameModule.max_Taming_Level"), Loc.T("config.TameModule.maxTamingLevel.help"));
		increasedInteractDistance = Settings.Module(General, "Increased Interact Distance", 20, group, Loc.T("TameModule.Increased_Interact_Distance"), Loc.T("config.TameModule.Increased_Interact_Distance.help"), range:new AcceptableValueRange<int>(1,100));
		increaseHoverWidth = Settings.Module(General, "Increased Hover Width", true, group, Loc.T("TameModule.Increased_Hover_Width"), Loc.T("config.TameModule.Increased_Hover_Width.help"), local:true);
		HoverWidthMultiplier = Settings.Module(General, "Hover Width Multiplier", 2f, group, Loc.T("TameModule.Hover_Width_Multiplier"), Loc.T("config.TameModule.Hover_Width_Multiplier.help"), local:true, range:new AcceptableValueRange<float>(1,5));
		followDistMulti = Settings.Module(General, "Follow Distance Multiplier", 1f, group, Loc.T("TameModule.Follow_Distance_Multiplier"), Loc.T("config.TameModule.Follow_Distance_Multiplier.help"), range:new AcceptableValueRange<float>(0.1f,10));
		TamedFedMultiplier = Settings.Module(General, "TamedFedMultiplier", 4f, group, Loc.T("TameModule.Tamed_Fed_Multiplier"), Loc.T("config.TameModule.TamedFedMultiplier.help"), range:new AcceptableValueRange<float>(0.1f,100));
		canHandFeed = Settings.Module(General, "Can Hand Feed", true, group, Loc.T("TameModule.Can_Hand_Feed"), Loc.T("config.TameModule.Can_Hand_Feed.help"));
		TamingTool_Recipe = Settings.Module(Recipes, "TamingTool Recipe", "RawMeat:1,Carrot:1,Mushroom:1,Resin:5", group, Loc.T("TameModule.Taming_Tool_Recipe"), Loc.T("config.TameModule.TamingTool_Recipe.help"));
		TamingTool_Station = Settings.Module(Recipes, "TamingTool Station", "piece_workbench:1", group, Loc.T("TameModule.Taming_Tool_Station"), Loc.T("config.TameModule.TamingTool_Station.help"));
		foreach (ConfigEntryBase entry in new ConfigEntryBase[]{useTamingTool,TamingTool_Recipe,TamingTool_Station})
			Settings.File.SettingChanged += (_, e) => { if (e.ChangedSetting == entry) refreshRecipe = true; };
		var overrides = Settings.Module(General, "Creature Overrides", "{}", group, Loc.T("TameModule.Creature_Overrides"),
			Loc.T("config.TameModule.Creature_Overrides.help"));
		string payload = "";
		try
		{
			payload = JsonConvert.SerializeObject(new Startup { Overrides = overrides.Value, Hatch = hatchlingEgg.Value, Time = hatchingTime.Value });
			ApplyStartup(payload);
		}
		catch (Exception e)
		{
			payload = "";
			AllInOnePlugin.Log.LogError(Loc.T("TameModule.Could_not_load_taming_list_List_blocked") + e.Message);
		}
		list = new CustomSyncedValue<string>(Settings.Sync, NetworkProtocol.TameList, payload);
		list.ValueChanged += () =>
		{
			// ServerSync also invokes this event while restoring LocalBaseValue. An
			// invalid local override must never abort restoration of other modules.
			Rules = new();
			if (!string.IsNullOrEmpty(list.Value)) ApplyStartup(list.Value);
			// An empty snapshot is a load failure, checked only on entering a world.
			// A failed server install revokes any snapshot already sent to clients.
			else if (ready && !leaving && Settings.Remote) failed = true;
		};
	}

	[HarmonyPostfix, HarmonyPatch(typeof(ZNetScene), "Awake"), HarmonyPriority(Priority.Last)]
	private static void AfterSceneAwake() => Tick();

	[HarmonyPostfix, HarmonyPatch(typeof(ObjectDB), "Awake"), HarmonyPriority(Priority.Last)]
	private static void AfterAwake() => Tick();

	// The server snapshot may arrive between Awake and the first spawn pass.
	[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene), "CreateObjects")]
	private static bool BeforeFirstSpawn()
	{
		if (!ZNet.instance) return true;
		if (!ready && !failed && Settings.Ready) Tick();
		// A missing egg or juvenile prefab can cause the game to destroy its ZDO.
		// Defer the entire spawn pass until prefab registration has finished.
		return Active;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Game), nameof(Game.FindSpawnPoint))]
	private static bool WaitForPrefabs() => !ZNet.instance || Active;

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), nameof(ZNet.Shutdown))]
	private static void BeginShutdown() => leaving = true;

	[HarmonyPrefix, HarmonyPatch(typeof(ZNet), nameof(ZNet.Awake))]
	private static void BeginNetwork()
	{
		leaving = false;
		loadDeadline = 0;
	}

	private static void FailLoad(string reason)
	{
		failed = true;
		AllInOnePlugin.Log.LogError(Loc.T("TameModule.Cannot_enable_taming_World_spawning_stopped") + reason);
		if (ZNet.instance.IsServer() && list.Value.Length != 0) list.Value = "";
		PrefabManager.ClearRecipe();
		TameManager.Reset();
	}

	internal static void Tick()
	{
		if (leaving || !ZNet.instance || !ZNetScene.instance) return;
		if (failed)
		{
			if (!Settings.Dedicated && Game.instance)
			{
				leaving = true;
				AllInOnePlugin.Log.LogError(Loc.T("TameModule.Taming_prefabs_unavailable_Leaving_without_saving_the"));
				Game.instance.Logout(save: false);
			}
			return;
		}
		if (!Settings.Ready || scene != ZNetScene.instance)
		{
			// Do not time out while the player is still at the password prompt.
			if (!Settings.Ready && ZNet.instance.GetServerPeer()?.IsReady() != true) return;
			if (!Settings.Ready || !ObjectDB.instance || !ObjectDB.instance.GetItemPrefab("RawMeat") ||
				!ZNetScene.instance.GetPrefab("Wolf"))
			{
				if (loadDeadline == 0) loadDeadline = Time.unscaledTime + 60f;
				if (Time.unscaledTime >= loadDeadline)
					FailLoad(Settings.Ready ? Loc.T("TameModule.Timed_out_waiting_for_raw_meat_or")
						: Loc.T("TameModule.Server_settings_timed_out_Check_AllInOne_versions"));
				return;
			}
			Reset();
			scene = ZNetScene.instance;
			try
			{
				if (Rules.Count == 0) throw new InvalidOperationException(Loc.T("TameModule.Invalid_taming_list_Check_creature_overrides_and"));
				PrefabManager.Initialize();
				PrefabManager.RegisterStick();
				TameManager.Install(scene);
				PrefabManager.ItemReg();
				ObjectDB.instance.UpdateRegisters();
				ready = true;
				refreshRecipe = false;
				DBG.blogDebug(Loc.T("TameModule.Loaded_taming_rules", Rules.Count));
			}
			catch (Exception e)
			{
				FailLoad(e.ToString());
				return;
			}
		}
		if (!ObjectDB.instance) return;
		if (refreshRecipe) { PrefabManager.ItemReg(); ObjectDB.instance.UpdateRegisters(); refreshRecipe = false; }
		TameInteraction.Tick();
		if (!Settings.Dedicated) Display.TameHover.Tick();
	}

	internal static bool CanEat(ZDO animal)
	{
		if (!Active || animal == null || !animal.IsValid()) return false;
		GameObject prefab = scene.GetPrefab(animal.GetPrefab());
		if (!prefab) return false;
		if (!Rules.TryGetValue(prefab.name, out var rule)) return true;
		if (rule.removeTameable) return false;
		if (animal.GetBool(ZDOVars.s_tamed)) return true;
		return (maxTamingLevel.Value < 0 || animal.GetInt(ZDOVars.s_level, 1) <= maxTamingLevel.Value) &&
			rule.Keys.All(k => ZoneSystem.instance && ZoneSystem.instance.CheckKey(k));
	}

	internal static float FedDuration(GameObject prefab, bool tamed)
	{
		if (!prefab || !prefab.TryGetComponent<Tameable>(out var tame)) return 0;
		if (!Rules.TryGetValue(Utils.GetPrefabName(prefab.name), out var rule)) return tame.m_fedDuration;
		return rule.fedDuration * (tamed ? TamedFedMultiplier.Value : 1);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(ZNetScene),"Shutdown")]
	private static void Reset()
	{
		ready = failed = false;
		loadDeadline = 0;
		TameInteraction.Reset();
		if (!Settings.Dedicated) Display.TameHover.Reset();
		PrefabManager.ClearRecipe();
		TameManager.Reset();
		scene = null;
	}

	internal static void Shutdown()
	{
		Reset();
		PrefabManager.Shutdown();
	}
}

internal static class DBG
{
	internal static void blogDebug(string message)
	{
		if (TameModule.debugout.Value) AllInOnePlugin.Log.LogDebug(message);
	}
	internal static void blogWarning(string message) => AllInOnePlugin.Log.LogWarning(Loc.T("TameModule.Creature_taming_2") + message);
}
