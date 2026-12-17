using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// The passive rule always runs first. A target outside hearing range can
// still be visible. Never skip sight based on a pre-hearing position alone.
[HarmonyPatch]
internal static class AiPerception
{
	private static bool patched, compatible;
	internal static bool Compatible => compatible;

	private static MethodInfo Sense() => AccessTools.DeclaredMethod(typeof(BaseAI), "CanSenseTarget",
		new[] { typeof(Transform), typeof(Vector3), typeof(float), typeof(float), typeof(float),
			typeof(bool), typeof(bool), typeof(Character), typeof(bool), typeof(bool) });

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> AllInOne_SenseTargets()
	{
		if (Sense() is { IsStatic: true } method) yield return method;
	}

	internal static void Reset() => compatible = false;

	internal static void Check()
	{
		compatible = false;
		if (!patched || !QueryHooks.Exclusive(Sense()))
		{
			QueryHooks.Warn(typeof(BaseAI), "CanSenseTarget", patched ? "CanSenseTarget(static)" : nameof(AllInOne_SenseTranspiler));
			return;
		}
		foreach (var method in Helpers())
		{
			if (CompatibleHelper(method, Harmony.GetPatchInfo(method))) continue;
			QueryHooks.Warn(typeof(BaseAI), "CanSenseTarget", method.DeclaringType.Name + "." +
				method.Name + " " + QueryHooks.Describe(method.DeclaringType, method.Name));
			return;
		}
		compatible = true;
	}

	// These two postfixes only read permissions and return a visibility flag.
	// Neither can extend a hard distance limit. In-range calls still run both.
	internal static bool CompatibleHelper(MethodInfo method, Patches info)
	{
		if (info == null) return true;
		foreach (var group in new[] { info.Prefixes, info.Transpilers, info.Finalizers, info.ILManipulators })
			foreach (var patch in group)
				if (patch.owner != AllInOnePlugin.PluginGuid) return false;
		foreach (var patch in info.Postfixes)
		{
			if (patch.owner == AllInOnePlugin.PluginGuid) continue;
			if (method.DeclaringType != typeof(Player) || patch.owner != "server_devcommands") return false;
			var hook = patch.PatchMethod;
			var type = hook?.DeclaringType;
			if (type == null || !ModHooks.Matches(patch.owner, "1.120", type.Assembly)) return false;
			if ((method.Name, type.FullName, hook.Name) is not
				(("InGhostMode", "ServerDevcommands.GhostFeatures", "InGhostModePostfix") or
				 ("InDebugFlyMode", "ServerDevcommands.FlyFeatures", "InDebugFlyModePostfix"))) return false;
		}
		return true;
	}

	// Instance CanSenseTarget overloads are callers, never skipped helpers.
	// Their prefixes (including Seasons' frozen-ocean check) still run first.
	internal static IEnumerable<MethodInfo> Helpers()
	{
		foreach (var type in new[] { typeof(BaseAI), typeof(Character), typeof(Player) })
		foreach (var method in type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance |
			BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
		{
			if (method.Name is "CanSeeTarget" or "CanHearTarget" or
				"InInterior" or "IsPlayer" or "InDebugFlyMode" or "InGhostMode")
				yield return method;
		}
	}

	// Match Vector3.Distance and the game's strict comparisons (including NaN).
	// Interior hearing can only shorten the original radius. Never memoize a
	// position, line of sight, noise, stealth, hostility or a path across actors.
	internal static bool Outside(Vector3 origin, Vector3 target, float hear, float view, out bool beyondHearing)
	{
		float distance = Vector3.Distance(target, origin);
		beyondHearing = distance > hear;
		return beyondHearing && distance > view;
	}

	private static bool Skip(Transform me, float hear, float view, Character target, out bool beyondHearing)
	{
		beyondHearing = false;
		return compatible && Rules.AiPerception.Active() && target && me &&
			Outside(me.position, target.transform.position, hear, view, out beyondHearing);
	}

	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> AllInOne_SenseTranspiler(IEnumerable<CodeInstruction> instructions,
		ILGenerator generator, MethodBase original)
	{
		patched = false;
		var code = new List<CodeInstruction>(instructions);
		if (original.GetMethodBody()?.GetILAsByteArray().Length != 73) return code;
		int hear = code.FindIndex(i => i.operand is MethodInfo m && m.DeclaringType == typeof(BaseAI) &&
			m.IsStatic && m.Name == "CanHearTarget" && m.GetMethodBody()?.GetILAsByteArray().Length == 96);
		int see = code.FindIndex(i => i.operand is MethodInfo m && m.DeclaringType == typeof(BaseAI) &&
			m.IsStatic && m.Name == "CanSeeTarget" && m.GetMethodBody()?.GetILAsByteArray().Length == 240);
		int start = hear - 3;
		if (start < 1 || see != hear + 11 || see + 6 != code.Count || code[start].opcode != OpCodes.Ldarg_0 ||
			code[start + 1].opcode != OpCodes.Ldarg_2 || code[start + 2].opcode != OpCodes.Ldarg_S ||
			(code[hear + 1].opcode != OpCodes.Brfalse_S && code[hear + 1].opcode != OpCodes.Brfalse) || code[hear + 1].operand is not Label sight ||
			!code[see - 7].labels.Contains(sight) || code[see - 7].opcode != OpCodes.Ldarg_0 ||
			code[see - 5].opcode != OpCodes.Ldarg_3 || !Equals(code[start + 2].operand, code[see - 1].operand) ||
			code[code.Count - 2].opcode != OpCodes.Ldc_I4_0 || code[code.Count - 1].opcode != OpCodes.Ret ||
			code.Exists(i => i.blocks.Count != 0)) return code;
		// All branches out of the passive rule must pass the guard. Leave the
		// original helper calls and their arguments untouched for the fallback.
		var beyond = generator.DeclareLocal(typeof(bool));
		var no = generator.DefineLabel();
		code[code.Count - 2].labels.Add(no);
		var first = new CodeInstruction(OpCodes.Ldarg_0);
		first.labels.AddRange(code[start].labels);
		code[start].labels.Clear();
		code.InsertRange(start, new[] {
			first, new CodeInstruction(OpCodes.Ldarg_2), new CodeInstruction(OpCodes.Ldarg_3),
			new CodeInstruction(OpCodes.Ldarg_S, code[start + 2].operand),
			new CodeInstruction(OpCodes.Ldloca, beyond),
			new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(AiPerception), nameof(Skip))),
			new CodeInstruction(OpCodes.Brtrue, no),
			new CodeInstruction(OpCodes.Ldloc, beyond), new CodeInstruction(OpCodes.Brtrue, sight)
		});
		patched = true;
		return code;
	}
}
