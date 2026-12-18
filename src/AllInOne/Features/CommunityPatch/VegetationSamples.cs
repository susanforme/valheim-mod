using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
internal static class VegetationSamples
{
	private static bool patched, compatible, fastBounds;
	internal static void Reset() => compatible = fastBounds = false;

	internal static void Check()
	{
		var inside = QueryHooks.Unique(typeof(ZoneSystem), "InsideClearArea");
		// A runtime accumulating floats at single precision needs the original LINQ path.
		compatible = patched && new List<float> { 1e8f, 1f, -1e8f }.Average() == 1f / 3f &&
			QueryHooks.Exclusive(QueryHooks.Unique(typeof(ZoneSystem), "PlaceVegetation"));
		// Other mods such as ImmersiveTrader can add exclusions even to an empty area list.
		// Their decisions are independent of the numeric samples accumulated above.
		fastBounds = compatible && inside?.GetMethodBody()?.GetILAsByteArray().Length == 154 && QueryHooks.Exclusive(inside);
		if (!compatible) QueryHooks.Warn(typeof(ZoneSystem), "PlaceVegetation");
	}

	internal struct Batch
	{
		internal bool Initialized, Enabled;
		internal List<float> Source;
		internal int Count;
		internal double Sum;
		internal float Best;
		internal bool Original;
		internal ZoneSystem.ClearArea Area;
		internal float MinX, MaxX, MinZ, MaxZ;

		internal bool Use()
		{
			if (!Initialized)
			{
				Enabled = compatible && Rules.VegetationSamples.Active();
				Initialized = true;
			}
			return Enabled;
		}
	}

	// The first query for each vegetation type occurs at exactly ten samples.
	// Thereafter the game appends one sample before each adjacent Max/Average pair.
	internal static float Maximum(IEnumerable<float> source, ref Batch batch)
	{
		if (!batch.Use() || source is not List<float> items || items.Count < 10) return source.Max();
		if (batch.Source != items || items.Count == 10 || items.Count != batch.Count + 1)
		{
			batch.Source = items;
			batch.Count = 0;
			batch.Sum = 0;
			batch.Best = items[0];
			batch.Original = false;
		}
		while (batch.Count < items.Count)
		{
			float value = items[batch.Count++];
			if (float.IsNaN(value) || float.IsInfinity(value) || value == 0f && 1f / value < 0f)
				batch.Original = true;
			if (value > batch.Best) batch.Best = value;
			batch.Sum += value;
		}
		return batch.Original ? source.Max() : batch.Best;
	}

	internal static float Average(IEnumerable<float> source, ref Batch batch) =>
		batch.Enabled && !batch.Original && ReferenceEquals(source, batch.Source) && batch.Count == batch.Source.Count
			? (float)(batch.Sum / batch.Count) : source.Average();

	internal static bool Blocked(ZoneSystem world, List<ZoneSystem.ClearArea> areas, Vector3 point, ref Batch batch)
	{
		if (!fastBounds || !batch.Use() || areas.Count > 1) return world.InsideClearArea(areas, point);
		if (areas.Count == 0) return false;
		// ClearArea's center and radius are readonly. Check identity for a replaced entry.
		var area = areas[0];
		if (area == null) return world.InsideClearArea(areas, point);
		if (batch.Area != area)
		{
			batch.Area = area;
			batch.MinX = area.m_center.x - area.m_radius;
			batch.MaxX = area.m_center.x + area.m_radius;
			batch.MinZ = area.m_center.z - area.m_radius;
			batch.MaxZ = area.m_center.z + area.m_radius;
		}
		return point.x > batch.MinX && point.x < batch.MaxX && point.z > batch.MinZ && point.z < batch.MaxZ;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var input = new List<CodeInstruction>(instructions);
		patched = false;
		var body = original.GetMethodBody();
		if (body is not { InitLocals: true } || body.GetILAsByteArray().Length != 2172) return input;
		var max = ((System.Func<IEnumerable<float>, float>)Enumerable.Max).Method;
		var avg = ((System.Func<IEnumerable<float>, float>)Enumerable.Average).Method;
		int i = input.FindIndex(op => op.Calls(max));
		if (i < 1 || i + 4 >= input.Count || !input[i + 4].Calls(avg) ||
			input[i - 1].operand is not FieldInfo { Name: "s_tempVeg" } field ||
			!input[i - 1].LoadsField(field) || !input[i + 3].LoadsField(field)) return input;
		var code = new List<CodeInstruction>(input);
		var cache = generator.DeclareLocal(typeof(Batch));
		bool Replace(MethodInfo from, string name) => QueryHooks.WithCache<Batch>(code, generator, from,
			QueryHooks.Unique(typeof(VegetationSamples), name), 1, cache);
		patched = Replace(max, nameof(Maximum)) && Replace(avg, nameof(Average)) &&
			Replace(QueryHooks.Unique(typeof(ZoneSystem), "InsideClearArea"), nameof(Blocked));
		return patched ? code : input;
	}
}
