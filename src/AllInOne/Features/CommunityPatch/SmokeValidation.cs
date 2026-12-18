using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

[HarmonyPatch(typeof(SmokeSpawner), "Spawn")]
internal static class SmokeValidation
{
	private static readonly HashSet<int> reported = new();
	internal static void Reset() => reported.Clear();

	// Keep TestBlocked, the spawn timer and the smoke cap in vanilla control.
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> AllInOne_FilterSmoke(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		for (int i = 0; i + 1 < code.Count; i++)
		{
			if (code[i].opcode != OpCodes.Call || code[i + 1].opcode != OpCodes.Pop ||
				code[i].operand is not MethodInfo { Name: "Instantiate" } method ||
				method.DeclaringType != typeof(Object) || method.ReturnType != typeof(GameObject)) continue;
			var args = method.GetParameters();
			if (args.Length != 3 || args[0].ParameterType != typeof(GameObject) ||
				args[1].ParameterType != typeof(Vector3) || args[2].ParameterType != typeof(Quaternion)) continue;
			code[i].opcode = OpCodes.Ldarg_0;
			code[i].operand = null;
			code.Insert(i + 1, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(SmokeValidation), nameof(SpawnChecked))));
			break;
		}
		return code;
	}

	private static GameObject SpawnChecked(GameObject prefab, Vector3 position, Quaternion rotation, SmokeSpawner source)
	{
		string missing = null;
		if (!prefab) missing = "prefab";
		else if (prefab.TryGetComponent<Smoke>(out _))
		{
			if (!prefab.TryGetComponent<Rigidbody>(out _)) missing = "Rigidbody";
			else if (!prefab.TryGetComponent<MeshRenderer>(out var renderer)) missing = "MeshRenderer";
			else if (!renderer.sharedMaterial) missing = "material";
		}
		if (missing == null) return Object.Instantiate(prefab, position, rotation);
		if (reported.Add(prefab ? prefab.GetInstanceID() : 0))
			AllInOnePlugin.Log.LogWarning($"Invalid smoke prefab {prefab}: missing {missing}, source={source.transform.root.name}, position={position}");
		return null;
	}
}
