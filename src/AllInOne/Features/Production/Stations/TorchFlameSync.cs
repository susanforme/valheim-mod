using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Stations;

// Only replace the display decision. Fuel consumption, environment checks,
// interactions and ignition still use the game's actual IsBurning().
[HarmonyPatch(typeof(Fireplace), "UpdateState")]
internal static class TorchFlameSync
{
	private const int Off = 1, Lit = 2;
	private static readonly int FlameKey = SaveKeys.TorchFlame.GetStableHashCode();
	private static readonly ConditionalWeakTable<Fireplace, Visual> Visuals = new();

	private sealed class Visual
	{
		internal readonly bool Torch;
		internal ParticleSystem[] Particles;

		internal Visual(Fireplace fire)
		{
			string name = Utils.GetPrefabName(fire.gameObject);
			Torch = name.IndexOf("groundtorch", StringComparison.OrdinalIgnoreCase) >= 0 ||
				name.IndexOf("walltorch", StringComparison.OrdinalIgnoreCase) >= 0;
		}
	}

	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> AllInOne_TorchDisplay(IEnumerable<CodeInstruction> instructions)
	{
		var burning = typeof(Fireplace).GetMethod(nameof(Fireplace.IsBurning),
			BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		bool found = false;
		foreach (var op in instructions)
		{
			if (op.Calls(burning))
			{
				found = true;
				op.opcode = OpCodes.Call;
				op.operand = ((Func<Fireplace, bool>)ShowFlame).Method;
			}
			yield return op;
		}
		if (!found) AllInOnePlugin.Log.LogWarning("Fireplace.UpdateState has no IsBurning call. Torch display sync is unavailable.");
	}

	private static bool ShowFlame(Fireplace fire)
	{
		var view = fire.m_nview;
		if (!Settings.Ready || !view || !view.IsValid() ||
			!Visuals.GetValue(fire, static f => new Visual(f)).Torch) return fire.IsBurning();

		var zdo = view.GetZDO();
		int state = zdo.GetInt(FlameKey);
		if (view.IsOwner())
		{
			bool burning = fire.IsBurning();
			int next = burning ? Lit : Off;
			if (state != next) zdo.Set(FlameKey, next);
			return burning;
		}
		// Local terrain and water can load at different times on different peers.
		// Never override an explicit switch-off or light a preview/unknown record.
		if (zdo.GetInt(ZDOVars.s_state, 1) != 1) return false;
		return state == Lit || state != Off && fire.IsBurning();
	}

	[HarmonyPostfix]
	private static void AllInOne_ResumeFlame(Fireplace __instance)
	{
		if (Settings.Dedicated || !Visuals.TryGetValue(__instance, out var visual) || !visual.Torch) return;
		var root = __instance.m_enabledObject;
		if (!root || !root.activeInHierarchy) return;
		// SetActive(true) on an already active root does not resume a stopped loop.
		visual.Particles ??= root.GetComponentsInChildren<ParticleSystem>(true);
		foreach (var particle in visual.Particles)
		{
			if (!particle || !particle.gameObject.activeInHierarchy || !particle.isStopped) continue;
			var main = particle.main;
			if (main.loop && main.playOnAwake) particle.Play(false);
		}
	}
}
