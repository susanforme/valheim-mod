using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class DigPreview
{
	private sealed class Ring
	{
		internal Vector3 Center, Normal, Right, Up;
		internal float Probe, Radius, Deadline;
		internal bool Result;
		internal readonly Vector3[] Vertices = new Vector3[48];
		internal readonly bool[] Valid = new bool[48];
	}

	private static readonly ConditionalWeakTable<object, Dictionary<float, Ring>> Cache = new();
	private static FieldInfo vertices, valid, radius;

	internal static void Attach(Harmony harmony, Assembly assembly)
	{
		var type = assembly.GetType("HearthBelow.Digging.DigProjector");
		if (type == null) return;
		var vector = typeof(Vector3);
		var method = AccessTools.DeclaredMethod(type, "ConformRing",
			new[] { vector, vector, vector, vector, typeof(float), typeof(float) });
		vertices = AccessTools.DeclaredField(type, "_ring");
		valid = AccessTools.DeclaredField(type, "_valid");
		radius = AccessTools.DeclaredField(type, "Radius");
		if (method?.ReturnType != typeof(bool) || vertices?.FieldType != typeof(Vector3[]) ||
			valid?.FieldType != typeof(bool[]) || radius?.FieldType != typeof(float)) return;
		harmony.Patch(method, new HarmonyMethod(typeof(DigPreview), nameof(Before)), new HarmonyMethod(typeof(DigPreview), nameof(After)));
	}

	private static bool Before(object __instance, Vector3 center, Vector3 normal, Vector3 right, Vector3 up,
		float scale, float probe, ref bool __result, out Ring __state)
	{
		__state = null;
		if (!Performance.Dig.Value || vertices.GetValue(__instance) is not Vector3[] { Length: 48 } points ||
			valid.GetValue(__instance) is not bool[] { Length: 48 } flags) return true;
		var rings = Cache.GetOrCreateValue(__instance);
		if (rings.Count > 8) rings.Clear();
		if (!rings.TryGetValue(scale, out var ring)) rings.Add(scale, ring = new Ring());
		float size = (float)radius.GetValue(__instance);
		if (Time.unscaledTime < ring.Deadline && ring.Center == center && ring.Normal == normal &&
			ring.Right == right && ring.Up == up && ring.Probe == probe && ring.Radius == size)
		{
			ring.Vertices.CopyTo(points, 0);
			ring.Valid.CopyTo(flags, 0);
			__result = ring.Result;
			return false;
		}
		ring.Deadline = 0;
		ring.Center = center;
		ring.Normal = normal;
		ring.Right = right;
		ring.Up = up;
		ring.Probe = probe;
		ring.Radius = size;
		__state = ring;
		return true;
	}

	private static void After(object __instance, bool __runOriginal, bool __result, Ring __state)
	{
		if (!__runOriginal || __state == null || vertices.GetValue(__instance) is not Vector3[] { Length: 48 } points ||
			valid.GetValue(__instance) is not bool[] { Length: 48 } flags) return;
		points.CopyTo(__state.Vertices, 0);
		flags.CopyTo(__state.Valid, 0);
		__state.Result = __result;
		__state.Deadline = Time.unscaledTime + 0.2f;
	}
}
