using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Only rewrite concrete getters with a default value. The out-parameter
// overloads have different missing-field semantics and stay untouched.
[HarmonyPatch]
internal static class ZdoReads
{
	private static bool compatible;
	internal static volatile bool Active;

	internal static void Reset()
	{
		Active = compatible = false;
		EquipmentFields.Reset();
	}

	internal static void Check()
	{
		Reset();
		var getter = QueryHooks.Unique(typeof(ZDOHelper), "GetValueOrDefault");
		compatible = getter?.GetMethodBody()?.GetILAsByteArray().Length == 26;
		foreach (var method in Harmony.GetAllPatchedMethods())
			if (method.DeclaringType == typeof(ZDOHelper) && method.Name == "GetValueOrDefault" &&
				!QueryHooks.Exclusive(method)) compatible = false;
		if (!compatible) QueryHooks.Warn("ZDOHelper.GetValueOrDefault");
		else EquipmentFields.Check();
	}

	internal static void Poll() => Active = compatible && Rules.FieldReads.Active();

	internal static MethodInfo Getter(int i)
	{
		var (type, name) = ZdoWrites.Values[i];
		return typeof(ZDOExtraData).GetMethod(name, BindingFlags.Public | BindingFlags.NonPublic |
			BindingFlags.Static, null, new[] { typeof(ZDOID), typeof(int), type }, null);
	}

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> Targets()
	{
		for (int i = 0; i < ZdoWrites.Values.Length; ++i)
		{
			var method = Getter(i);
			if (method?.ReturnType == ZdoWrites.Values[i].Type) yield return method;
		}
	}

	internal static T Read<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> table, ZDOID id, int key, T fallback)
	{
		if (!Active) return ZDOHelper.GetValueOrDefault(table, id, key, fallback);
		return table.TryGetValue(id, out var fields) ? fields.GetValueOrDefault(key, fallback) : fallback;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
		ZdoWrites.Rewrite(instructions, original, "GetValueOrDefault", typeof(ZdoReads), nameof(Read));
}

[HarmonyPatch(typeof(VisEquipment), "UpdateEquipmentVisuals")]
internal static class EquipmentFields
{
	private static readonly MethodInfo Get = typeof(ZDO).GetMethod("GetInt", new[] { typeof(int), typeof(int) });
	private static bool patched, compatible;

	internal struct Cache
	{
		internal ZDO Source;
		internal BinarySearchDictionary<int, int> Fields;
	}

	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		var getter = ZdoReads.Getter(0);
		compatible = patched && Get?.GetMethodBody()?.GetILAsByteArray().Length == 14 &&
			getter?.GetMethodBody()?.GetILAsByteArray().Length == 14 &&
			QueryHooks.Exclusive(Get) && QueryHooks.Exclusive(getter);
		var update = QueryHooks.Unique(typeof(VisEquipment), "UpdateEquipmentVisuals");
		var patches = update == null ? null : Harmony.GetPatchInfo(update);
		if (patches != null)
			foreach (var patch in patches.Transpilers)
				if (patch.owner != AllInOnePlugin.PluginGuid) compatible = false;
		if (!compatible) QueryHooks.Warn("VisEquipment.UpdateEquipmentVisuals");
	}

	// There are no intervening method calls in this sequence of equipment reads.
	// A local cache also isolates nested updates and the extra-slot prefix.
	internal static int Read(ZDO data, int hash, int fallback, ref Cache cache)
	{
		if (!compatible || !ZdoReads.Active) return data.GetInt(hash, fallback);
		if (!ReferenceEquals(cache.Source, data))
		{
			ZDOExtraData.s_ints.TryGetValue(data.m_uid, out cache.Fields);
			cache.Source = data;
		}
		return cache.Fields?.GetValueOrDefault(hash, fallback) ?? fallback;
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		var code = new List<CodeInstruction>(instructions);
		var body = original.GetMethodBody();
		patched = body is { InitLocals: true } && body.GetILAsByteArray().Length == 817 &&
			QueryHooks.WithCache<Cache>(code, generator, Get, QueryHooks.Unique(typeof(EquipmentFields), nameof(Read)), 20);
		return code;
	}
}
