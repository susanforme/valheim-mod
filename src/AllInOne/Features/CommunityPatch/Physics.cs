using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(Utils), "ChebyshevDistance", typeof(Vector3), typeof(Vector3))]
internal static class Distance
{
	[HarmonyPriority(Priority.Last)]
	private static bool Prefix(Vector3 a, Vector3 b, ref float __result, bool __runOriginal)
	{
		if (!__runOriginal || !Performance.Distance.Active()) return true;
		var d = a - b;
		__result = Mathf.Max(Mathf.Abs(d.x), Mathf.Max(Mathf.Abs(d.y), Mathf.Abs(d.z)));
		return false;
	}
}

[HarmonyPatch(typeof(Pathfinding), "TimeoutTiles")]
internal static class Navigation
{
	private sealed class Pressure { internal float Next; internal bool High; }
	private static readonly ConditionalWeakTable<Pathfinding, Pressure> State = new();

	// Both previous plugins handled this method. Change the timeout only during this
	// cleanup pass so a different world or another mod never inherits the short value.
	private static void Prefix(Pathfinding __instance, out float? __state)
	{
		__state = null;
		if (!Performance.Links.Active() || __instance.m_tileTimeout <= 10) return;
		var pressure = State.GetOrCreateValue(__instance);
		if (Time.time >= pressure.Next)
		{
			pressure.Next = Time.time + 1;
			int limit = pressure.High ? 40000 : 45000;
			int links = 0;
			foreach (var tile in __instance.m_tiles.Values)
			{
				links += (tile.m_links1?.Count ?? 0) + (tile.m_links2?.Count ?? 0);
				if (links >= limit) break;
			}
			pressure.High = links >= limit;
		}
		if (!pressure.High) return;
		__state = __instance.m_tileTimeout;
		__instance.m_tileTimeout = 10f;
	}

	private static void Finalizer(Pathfinding __instance, float? __state)
	{
		if (__state.HasValue) __instance.m_tileTimeout = __state.Value;
	}
}

[HarmonyPatch(typeof(StaticPhysics), "SUpdate", typeof(float), typeof(Vector2s))]
internal static class RestingObjects
{
	private static void Prefix(StaticPhysics __instance, float time, out bool __state) =>
		__state = !__instance.m_falling && time > __instance.m_updateTime;

	[HarmonyPostfix]
	private static void AllInOne_Resting(StaticPhysics __instance, float time, bool __state, bool __runOriginal)
	{
		if (!__state || !__runOriginal || __instance.m_falling || !Performance.Static.Active()) return;
		float interval = Performance.Interval;
		// Stable staggering avoids adding work to Unity's random stream.
		__instance.m_updateTime = time + interval * (0.75f + (__instance.GetInstanceID() & 255) / 510f);
	}
}

[HarmonyPatch(typeof(Procreation), "Procreate")]
internal static class ProcreationGuard
{
	private static bool Prefix(Procreation __instance)
	{
		if (__instance.m_tameable || !Performance.Breed.Active()) return true;
		__instance.m_tameable = __instance.GetComponent<Tameable>();
		return __instance.m_tameable;
	}
}

[HarmonyPatch(typeof(Character), "UpdateWalking", typeof(float))]
internal static class SlideDirection
{
	private static Quaternion Direction(Vector3 slide, Character character) =>
		slide.sqrMagnitude < 0.000001f && Performance.Slide.Active() ? character.transform.rotation : Quaternion.LookRotation(slide);

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var original = AccessTools.Method(typeof(Quaternion), nameof(Quaternion.LookRotation), new[] { typeof(Vector3) });
		var code = new List<CodeInstruction>(instructions);
		int index = code.FindIndex(op => op.Calls(original));
		if (index < 0 || index != code.FindLastIndex(op => op.Calls(original))) return code;
		code[index].operand = AccessTools.Method(typeof(SlideDirection), nameof(Direction));
		code.Insert(index, new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code[index]));
		return code;
	}
}

[HarmonyPatch(typeof(ZSyncTransform), "OwnerSync")]
internal static class Drift
{
	private sealed class Kind { internal bool Floating; }
	private static readonly ConditionalWeakTable<ZSyncTransform, Kind> Kinds = new();

	[HarmonyPrefix]
	private static void AllInOne_Drift(ZSyncTransform __instance)
	{
		var sync = __instance;
		if (!sync.m_wasOwner || !sync.m_syncPosition || sync.m_characterParentSync || !sync.m_body ||
			sync.m_character || sync.m_projectile || !Performance.Floating.Active()) return;
		float step = Performance.Step * 0.01f;
		if (!sync.m_nview || !sync.m_nview.IsValid() || !sync.m_nview.IsOwner()) return;
		if (!Kinds.TryGetValue(sync, out var kind))
		{
			kind = new Kind { Floating = sync.GetComponent<Floating>() && !sync.GetComponent<Ship>() &&
				!sync.GetComponent<Vagon>() && !sync.GetComponent<Fish>() };
			Kinds.Add(sync, kind);
		}
		if (!kind.Floating) return;
		var data = sync.m_nview.GetZDO();
		var body = sync.m_body;
		var position = body.position;
		if ((position - data.GetPosition()).sqrMagnitude < step * step) sync.m_positionCached = position;
		Vector3 velocity = body.linearVelocity;
		var last = data.GetVec3(ZDOVars.s_velHash, Vector3.zero);
		// Never suppress the transition to a stop.
		if (velocity.sqrMagnitude >= 0.01f && (velocity - last).sqrMagnitude < 0.01f)
			sync.m_velocityCached = velocity;
	}
}

[HarmonyPatch(typeof(ZSyncAnimation), "SetFloat", typeof(int), typeof(float))]
internal static class MovementAnimation
{
	private const int Salt = 438569;
	private static readonly int Forward = Salt + ZSyncAnimation.GetHash("forward_speed");
	private static readonly int Side = Salt + ZSyncAnimation.GetHash("sideway_speed");
	private static readonly int Turn = Salt + ZSyncAnimation.GetHash("turn_speed");
	private static readonly ConditionalWeakTable<ZSyncAnimation, PlayerFlag> Players = new();
	private sealed class PlayerFlag { internal bool Value; }

	private static void Write(ZDO data, int key, float value, ZSyncAnimation animation)
	{
		if ((key == Forward || key == Side || key == Turn) && Performance.Animation.Active() &&
			!Players.GetValue(animation, static a => new PlayerFlag { Value = a.GetComponent<Player>() }).Value)
		{
			if (Math.Abs(value) < 0.1f) value = 0;
			if (value != 0 && Math.Abs(value - data.GetFloat(key)) < 0.1f) return;
		}
		data.Set(key, value);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var set = AccessTools.Method(typeof(ZDO), "Set", new[] { typeof(int), typeof(float) });
		var code = new List<CodeInstruction>(instructions);
		int index = code.FindIndex(op => op.Calls(set));
		if (index < 0 || index != code.FindLastIndex(op => op.Calls(set)) || !code.Exists(op => op.LoadsConstant(Salt))) return code;
		code[index].opcode = OpCodes.Call;
		code[index].operand = AccessTools.Method(typeof(MovementAnimation), nameof(Write));
		code.Insert(index, new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(code[index]));
		return code;
	}
}
