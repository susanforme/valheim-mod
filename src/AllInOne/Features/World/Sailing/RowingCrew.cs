// Crew physics and controls adapted from VikingOarsmen, Paulo Fabene (MIT).
using System;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne.Sailing;

internal static partial class RowingCrew
{
	private static ConfigEntry<float> slow, half, full, gear2, gear3, reverse, strokeSpeed, volume;
	private static ConfigEntry<bool> hint, hud, splash, sound;
	internal static ConfigEntry<float> Power, Limit, Ramp, Falloff, Steering;
	internal static bool ShowHint => hint.Value;
	internal static bool Splash => splash.Value;

	internal static void Initialize()
	{
		var group = Loc.T("sailing.group");
		const string section = "Sailing - Ships";
		ConfigEntry<float> Number(string id, float value, float min, float max, string label, string help, bool local = false) =>
			Settings.Module(section, id, value, group, label, help, local, new AcceptableValueRange<float>(min, max));
		ConfigEntry<bool> Display(string id, string label, string help) => Settings.Module(section, id, true, group, label, help, local: true);

		Power = Number("PowerPerRower", .08f, 0, 2, Loc.T("rowing.power"), Loc.T("rowing.power.help"));
		gear2 = Number("Gear2Multiplier", 1.4f, 0, 5, Loc.T("rowing.gear2"), Loc.T("rowing.multiplier.help"));
		gear3 = Number("Gear3Multiplier", 1.8f, 0, 5, Loc.T("rowing.gear3"), Loc.T("rowing.multiplier.help"));
		reverse = Number("ReverseMultiplier", -1f, -5, 0, Loc.T("rowing.reverse"), Loc.T("rowing.reverse.help"));
		Limit = Number("MaxRowingPower", 1.5f, 0, 5, Loc.T("rowing.limit"), Loc.T("rowing.limit.help"));
		Falloff = Number("CrewFalloff", 0, 0, .5f, Loc.T("rowing.falloff"), Loc.T("rowing.falloff.help"));
		Steering = Number("SteeringMultiplier", 0, -2, 2, Loc.T("rowing.turn"), Loc.T("rowing.turn.help"));
		Ramp = Number("RampUpTime", 1.5f, 0, 10, Loc.T("rowing.ramp"), Loc.T("rowing.ramp.help"));
		slow = Number("StaminaDrainIntervalSlow", 1.8f, .5f, 5, Loc.T("rowing.slow"), Loc.T("rowing.interval.help"));
		half = Number("StaminaDrainIntervalHalf", 1.4f, .5f, 5, Loc.T("rowing.half"), Loc.T("rowing.interval.help"));
		full = Number("StaminaDrainIntervalFull", 1f, .5f, 5, Loc.T("rowing.full"), Loc.T("rowing.interval.help"));
		hint = Display("ShowOarHint", Loc.T("rowing.hint"), Loc.T("rowing.hint.help"));
		hud = Display("ShowCrewHud", Loc.T("rowing.hud"), Loc.T("rowing.hud.help"));
		splash = Display("Splash", Loc.T("rowing.splash"), Loc.T("rowing.splash.help"));
		sound = Display("RowingSound", Loc.T("rowing.sound"), Loc.T("rowing.sound.help"));
		volume = Number("RowingSoundVolume", 1, 0, 1, Loc.T("rowing.volume"), Loc.T("rowing.volume.help"), true);
		strokeSpeed = Number("StrokeSpeed", 1, .5f, 2, Loc.T("rowing.animation"), Loc.T("rowing.animation.help"));
	}

	internal static float Interval(int gear) => gear == 3 ? full.Value : gear == 2 ? half.Value : slow.Value;
	internal static float Weight(int gear) => gear switch { 3 => gear3.Value, 2 => gear2.Value, 1 => 1, -1 => reverse.Value, _ => 0 };

	// All clients sample the same world clock. Packet arrival starts/stops participation,
	// never the cycle itself. Animation, splashes, panel and sounds share that cycle.
	internal static double Cycle(int gear) => ZNet.instance.GetTimeSeconds() * strokeSpeed.Value / Interval(gear);
	internal static float Phase(int gear)
	{
		double cycle = Cycle(gear);
		return (float)(cycle - Math.Floor(cycle));
	}
}
