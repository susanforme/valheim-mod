using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// MWL ships empty markers for optional Praetoris traders. Only prune the
// unresolved marker on Jötunn's scene clone, before recursive mock resolution.
[HarmonyPatch(typeof(Jotunn.PrefabExtension), nameof(Jotunn.PrefabExtension.FixReferences), typeof(GameObject), typeof(bool))]
internal static class OptionalPortTrader
{
	private static void Prefix(GameObject __0, bool __1)
	{
		if (!__1 || !__0 || __0.name is not ("MWL_Port1" or "MWL_Port2" or "MWL_Port3" or "MWL_Port4" or "MWL_Port5" or "MWL_Port6")
			|| !__0.scene.IsValid() || Jotunn.Managers.PrefabManager.Cache.GetPrefab<GameObject>("PraetorisBountyNPC")) return;
		const string markerName = "JVLmock_PraetorisBountyNPC";
		var marker = __0.transform.Find(markerName) ?? __0.transform.Find("Blueprint/" + markerName);
		if (marker && marker.childCount == 0 && marker.GetComponents<Component>().Length == 1)
			UnityEngine.Object.DestroyImmediate(marker.gameObject);
	}
}

// Only the two scene creation loops treat a missing prefab as already handled.
// Do not claim the ZDO, mark it Created, or suppress any explicit destruction RPC.
[HarmonyPatch(typeof(ZNetScene))]
internal static class SceneCreation
{
	private static bool Created(ZDO data)
	{
		if (data.Created) return true;
		if (!Performance.Preserve.Value || !ZNet.instance || !ZNet.instance.IsServer() || !data.Persistent) return false;
		int prefab = data.GetPrefab();
		return prefab != 0 && !ZNetScene.instance.GetPrefab(prefab);
	}

	private static int Divisor() => Settings.Ready ? Rules.Burst.Value : 100;

	[HarmonyTranspiler, HarmonyPatch("CreateObjectsSorted")]
	private static IEnumerable<CodeInstruction> Near(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(Protect(instructions));
		for (int i = 1; i + 1 < code.Count; ++i)
		{
			if (!code[i].LoadsConstant(100) || code[i + 1].opcode != OpCodes.Div ||
				code[i - 1].operand is not System.Reflection.MethodInfo { Name: "get_Count" }) continue;
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(SceneCreation), nameof(Divisor));
			break;
		}
		return code;
	}

	[HarmonyTranspiler, HarmonyPatch("CreateDistantObjects")]
	private static IEnumerable<CodeInstruction> Distant(IEnumerable<CodeInstruction> instructions) => Protect(instructions);

	private static IEnumerable<CodeInstruction> Protect(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.PropertyGetter(typeof(ZDO), "Created"), AccessTools.Method(typeof(SceneCreation), nameof(Created)));
}

// Preserve unresolved location records separately. The game continues to parse its own
// file format. Associate each immutable snapshot with the game's actual save clone so
// background saving never touches Unity objects or a new world's records.
[HarmonyPatch(typeof(ZoneSystem))]
internal static class LocationRecords
{
	private readonly struct Record(int hash, Vector3 position, bool placed)
	{
		internal void Write(ZPackage package)
		{
			package.Write(hash);
			package.Write(position);
			package.Write(placed);
		}
	}

	private static readonly ConditionalWeakTable<ZoneSystem, List<Record>> Missing = new();
	private static readonly ConditionalWeakTable<List<ZoneSystem.LocationInstance>, Record[]> Snapshots = new();

	[HarmonyPrefix, HarmonyPatch("Load")]
	private static void Begin(ZoneSystem __instance) => Missing.Remove(__instance);

	private static ZoneSystem.ZoneLocation Resolve(ZoneSystem world, int hash, Vector3 position, bool placed)
	{
		var result = world.GetLocation(hash);
		if (result == null && Performance.Preserve.Value)
			Missing.GetOrCreateValue(world).Add(new Record(hash, position, placed));
		return result;
	}

	[HarmonyTranspiler, HarmonyPatch("Load")]
	private static IEnumerable<CodeInstruction> Capture(IEnumerable<CodeInstruction> instructions)
	{
		// Capture the exact Vector3 and bool just read by the vanilla record loop.
		var code = new List<CodeInstruction>(instructions);
		var find = AccessTools.Method(typeof(ZoneSystem), "GetLocation", new[] { typeof(int) });
		for (int i = 8; i < code.Count; ++i)
		{
			if (!code[i].Calls(find) || !code[i - 3].IsStloc() || !code[i - 6].IsStloc() ||
				!code[i - 4].Calls(AccessTools.Method(typeof(ZPackage), "ReadBool")) ||
				!code[i - 7].Calls(AccessTools.Method(typeof(ZPackage), "ReadVector3"))) continue;
			if (code[i - 6].operand is not LocalBuilder { LocalType: var p } pos || p != typeof(Vector3) ||
				code[i - 3].operand is not LocalBuilder { LocalType: var b } flag || b != typeof(bool)) continue;
			var position = new CodeInstruction(OpCodes.Ldloc, pos);
			var placed = new CodeInstruction(OpCodes.Ldloc, flag);
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(LocationRecords), nameof(Resolve));
			code.Insert(i, position.MoveLabelsFrom(code[i]));
			code.Insert(i + 1, placed);
			break;
		}
		return code;
	}

	[HarmonyPostfix, HarmonyPatch("PrepareSave")]
	private static void Snapshot(ZoneSystem __instance)
	{
		var clone = __instance.m_tempLocationsSaveClone;
		if (clone == null || !Missing.TryGetValue(__instance, out var records) || records.Count == 0) return;
		Snapshots.Remove(clone);
		Snapshots.Add(clone, records.ToArray());
	}

	private static void CountAndMissing(ZPackage package, List<ZoneSystem.LocationInstance> clone)
	{
		Snapshots.TryGetValue(clone, out var records);
		package.Write(checked(clone.Count + (records?.Length ?? 0)));
		if (records != null)
			foreach (var record in records) record.Write(package);
	}

	[HarmonyTranspiler, HarmonyPatch("Save")]
	private static IEnumerable<CodeInstruction> Append(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var list = AccessTools.Field(typeof(ZoneSystem), "m_tempLocationsSaveClone");
		var count = AccessTools.PropertyGetter(typeof(List<ZoneSystem.LocationInstance>), "Count");
		var write = AccessTools.Method(typeof(ZPackage), "Write", new[] { typeof(int) });
		for (int i = 2; i < code.Count; i++)
		{
			if (!code[i - 2].LoadsField(list) || !code[i - 1].Calls(count) || !code[i].Calls(write)) continue;
			code[i - 1].opcode = OpCodes.Nop;
			code[i - 1].operand = null;
			code[i].opcode = OpCodes.Call;
			code[i].operand = AccessTools.Method(typeof(LocationRecords), nameof(CountAndMissing));
			break;
		}
		return code;
	}
}
