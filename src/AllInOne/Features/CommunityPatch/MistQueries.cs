using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Scratch arrays contain values only. Each emission gets a fresh local cursor.
// If a nested emission borrows the same array, the outer cursor starts over.
internal struct MistSamples<T> where T : class
{
	internal readonly struct Volume(Vector3 center, float radius, float top)
	{
		internal readonly Vector3 Center = center;
		internal readonly float Radius = radius, Top = top;
		internal readonly bool Included = true;
	}

	[ThreadStatic] private static Volume[] scratch;
	[ThreadStatic] private static int generation;
	private int version, filled, length;
	private List<T> source;
	private T ignore;
	private bool enabled;

	internal static void Reset()
	{
		scratch = null;
		++generation;
	}

	internal bool Begin(List<T> items, T exclude)
	{
		if (source == items && version == generation && length == items.Count && ReferenceEquals(ignore, exclude))
			return enabled;
		enabled = MistQueries.Enabled;
		source = items;
		ignore = exclude;
		filled = 0;
		length = items.Count;
		version = ++generation;
		if (enabled && length > 0 && (scratch == null || scratch.Length < length))
			scratch = new Volume[Math.Max(16, length * 2)];
		return enabled;
	}

	internal bool Inside(Vector3 point, float extra, bool clearing, Func<T, T, Volume> read)
	{
		var volumes = scratch;
		for (int i = 0; i < length; ++i)
		{
			if (i == filled)
			{
				volumes[i] = read(source[i], ignore);
				++filled;
			}
			ref readonly var item = ref volumes[i];
			if (!item.Included) continue;
			float distance = Vector3.Distance(item.Center, point);
			if (clearing ? distance + extra < item.Radius :
				distance < item.Radius + extra && point.y - extra < item.Top) return true;
		}
		return false;
	}
}

// Replace only queries inside emission loops. Gameplay visibility, sorting,
// movement accounting, RNG and all calls to ParticleSystem.Emit stay intact.
[HarmonyPatch]
internal static class MistQueries
{
	private static bool local, distant, compatible;
	internal static bool Enabled => compatible && Rules.MistQueries.Active();

	internal static void Reset()
	{
		compatible = false;
		MistSamples<Mister>.Reset();
		MistSamples<Demister>.Reset();
	}

	internal static void Check()
	{
		compatible = local && distant && Safe(typeof(ParticleMist), "Emit", 229) &&
			Safe(typeof(ParticleMist), "MisterEmit", 446) && Safe(typeof(Mister), "InsideMister", 114) &&
			Safe(typeof(Mister), "IsInsideOtherMister", 119) && Safe(typeof(ParticleMist), "IsInsideOtherDemister", 92);
		if (!compatible) QueryHooks.Warn(typeof(ParticleMist), "Emit");
	}

	private static bool Safe(Type type, string name, int size)
	{
		var method = QueryHooks.Unique(type, name);
		return method?.GetMethodBody()?.GetILAsByteArray().Length == size && QueryHooks.Exclusive(method);
	}

	private static MistSamples<Mister>.Volume Fog(Mister item, Mister ignore)
	{
		if (!ReferenceEquals(ignore, null) && item == ignore) return default;
		var center = item.transform.position;
		return new(center, item.m_radius, center.y + item.m_height);
	}

	private static MistSamples<Demister>.Volume Field(Demister item, Demister ignore) =>
		item == ignore ? default : new(item.transform.position, item.m_forceField.endRange, 0f);

	private static bool Inside(Vector3 point, float radius, ref MistSamples<Mister> samples) =>
		samples.Begin(Mister.m_instances, null) ? samples.Inside(point, radius, false, Fog) :
			Mister.InsideMister(point, radius);

	private static bool Other(Vector3 point, Mister ignore, ref MistSamples<Mister> samples) =>
		samples.Begin(Mister.m_instances, ignore) ? samples.Inside(point, 0f, false, Fog) :
			Mister.IsInsideOtherMister(point, ignore);

	private static bool Cleared(ParticleMist mist, List<Demister> fields, Vector3 point, float radius,
		Demister ignore, ref MistSamples<Demister> samples) =>
		samples.Begin(fields, ignore) ? samples.Inside(point, radius, true, Field) :
			mist.IsInsideOtherDemister(fields, point, radius, ignore);

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> Targets()
	{
		foreach (string name in new[] { "Emit", "MisterEmit" })
			if (QueryHooks.Unique(typeof(ParticleMist), name) is { } method) yield return method;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var input = new List<CodeInstruction>(instructions);
		var code = new List<CodeInstruction>(input);
		bool near = original.Name == "Emit";
		int count = near ? 2 : 1;
		var body = original.GetMethodBody();
		bool matched = body is { InitLocals: true } && body.GetILAsByteArray().Length == (near ? 229 : 446) &&
			QueryHooks.WithCache<MistSamples<Mister>>(code, generator,
				QueryHooks.Unique(typeof(Mister), near ? "InsideMister" : "IsInsideOtherMister"),
				QueryHooks.Unique(typeof(MistQueries), near ? nameof(Inside) : nameof(Other)), count) &&
			QueryHooks.WithCache<MistSamples<Demister>>(code, generator,
				QueryHooks.Unique(typeof(ParticleMist), "IsInsideOtherDemister"),
				QueryHooks.Unique(typeof(MistQueries), nameof(Cleared)), count);
		if (near) local = matched;
		else distant = matched;
		return matched ? code : input;
	}
}
