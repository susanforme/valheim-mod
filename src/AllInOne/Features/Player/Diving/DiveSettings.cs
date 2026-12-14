// Adapted from blacks7ar VikingsDoSwim 1.4.2. See Modules.md.
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.Diving.Functions;
using AllInOne.Diving.Utils;

namespace AllInOne.Diving;

internal static class DiveSettings
{
	public static ConfigEntry<float> _maxSwimSpeed;

	public static ConfigEntry<Toggle> _enableExpMultiplier;

	public static ConfigEntry<float> _swimExpMultiplier;

	public static ConfigEntry<Toggle> _displayExpGained;

	public static ConfigEntry<KeyCode> _diveHotkey;

	public static ConfigEntry<KeyCode> _ascendHotkey;

	public static ConfigEntry<float> _colorBrightnessFactor;

	public static ConfigEntry<float> _minFogDensity;

	public static ConfigEntry<float> _maxFogDensity;

	private static ConfigEntry<KeyCode> _sprintKey;

	public static ConfigEntry<float> _swimStaminaDrainMinSkill;

	public static ConfigEntry<float> _swimStaminaDrainMaxSkill;

	public static bool _SprintKeyHeld;

	public static int _forwardSpeed;

	public static int _sidewaySpeed;

	public static int _turnSpeed;

	public static int _inWater;

	public static int _onGround;

	public static int _encumbered;

	public static int _flying;

	public static bool _RestInWater = false;

	public static float _WaterLevelCamera = 30f;

	public static float _CharacterSwimDepth = 0f;

	public static float _DiveAxis = 0f;

	public static bool _IsDiving = false;

	public static bool _IsSwimming = false;

	public static string _EnvName = "";


	internal static void Bind()
	{
		const string main = "Diving - General";
		string movement = Loc.T("DiveSettings.Swimming_and_diving");
		_maxSwimSpeed = Settings.Module(main, "Max Swim Speed", 4f, movement, Loc.T("DiveSettings.Max_Swim_Speed"), Loc.T("config.DiveSettings.Max_Swim_Speed.help"), range: new AcceptableValueRange<float>(1f, 10f));
		_sprintKey = Settings.Module(main, "Sprint Hotkey", KeyCode.LeftShift, movement, Loc.T("DiveSettings.Sprint_Hotkey"), Loc.T("config.DiveSettings.Sprint_Hotkey.help"), true);
		_diveHotkey = Settings.Module(main, "Dive Hotkey", KeyCode.LeftControl, movement, Loc.T("DiveSettings.Dive_Hotkey"), Loc.T("config.DiveSettings.Dive_Hotkey.help"), true);
		_ascendHotkey = Settings.Module(main, "Ascend Hotkey", KeyCode.Space, movement, Loc.T("DiveSettings.Ascend_Hotkey"), Loc.T("config.DiveSettings.Ascend_Hotkey.help"), true);
		var drain = new AcceptableValueRange<float>(0f, 10f);
		_swimStaminaDrainMinSkill = Settings.Module(main, "Swim Stamina Drain Min Skill", 5f, movement, Loc.T("DiveSettings.Swim_Stamina_Drain_Min_Skill"), Loc.T("config.DiveSettings.Swim_Stamina_Drain_Min_Skill.help"), range: drain);
		_swimStaminaDrainMaxSkill = Settings.Module(main, "Swim Stamina Drain Max Skill", 2f, movement, Loc.T("DiveSettings.Swim_Stamina_Drain_Max_Skill"), Loc.T("config.DiveSettings.Swim_Stamina_Drain_Max_Skill.help"), range: drain);
		const string xp = "Diving - Skill Exp";
		_enableExpMultiplier = Settings.Module(xp, "Enable Exp Multiplier", Toggle.On, movement, Loc.T("DiveSettings.Enable_Exp_Multiplier"), Loc.T("config.DiveSettings.Enable_Exp_Multiplier.help"));
		_swimExpMultiplier = Settings.Module(xp, "Exp Gain Factor", 1f, movement, Loc.T("DiveSettings.Exp_Gain_Factor"), Loc.T("config.DiveSettings.Exp_Gain_Factor.help"), range: new AcceptableValueRange<float>(0.1f, 5f));
		_displayExpGained = Settings.Module(xp, "Display Exp Gained", Toggle.On, movement, Loc.T("DiveSettings.Display_Exp_Gained"), Loc.T("config.DiveSettings.Display_Exp_Gained.help"), true);
		const string effects = "Diving - Underwater Effects";
		_colorBrightnessFactor = Settings.Module(effects, "Color Brightness Factor", -0.0392f, Loc.T("DiveSettings.Underwater_visuals"), Loc.T("DiveSettings.Color_Brightness_Factor"), Loc.T("config.DiveSettings.Color_Brightness_Factor.help"), true);
		_minFogDensity = Settings.Module(effects, "Minimum Fog Density", 0.065f, Loc.T("DiveSettings.Underwater_visuals"), Loc.T("DiveSettings.Minimum_Fog_Density"), Loc.T("config.DiveSettings.Minimum_Fog_Density.help"), true, new AcceptableValueRange<float>(0f, 1f));
		_maxFogDensity = Settings.Module(effects, "Maximum Fog Density", 1.8f, Loc.T("DiveSettings.Underwater_visuals"), Loc.T("DiveSettings.Maximum_Fog_Density"), Loc.T("config.DiveSettings.Maximum_Fog_Density.help"), true, new AcceptableValueRange<float>(0f, 3f));
		ConfigSetup.Init();
	}

	internal static void Initialize()
	{
		_forwardSpeed = ZSyncAnimation.GetHash("forward_speed");
		_sidewaySpeed = ZSyncAnimation.GetHash("sideway_speed");
		_turnSpeed = ZSyncAnimation.GetHash("turn_speed");
		_inWater = ZSyncAnimation.GetHash("inWater");
		_onGround = ZSyncAnimation.GetHash("onGround");
		_encumbered = ZSyncAnimation.GetHash("encumbered");
		_flying = ZSyncAnimation.GetHash("flying");
		PrefabSetup.Init();

	}

	private static Player _owner;
	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!ReferenceEquals(player, _owner))
		{
			_owner = player;
			_IsSwimming = _IsDiving = _RestInWater = false;
			_DiveAxis = _CharacterSwimDepth = 0f;
			_WaterLevelCamera = 30f;
			DiveVisuals.Restore();
		}
		_SprintKeyHeld = player && !GameplayWindows.AnyOpen && (Input.GetKey(_sprintKey.Value) || ZInput.GetButton("JoyRun"));
	}
}
