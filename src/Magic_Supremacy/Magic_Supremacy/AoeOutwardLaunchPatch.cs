using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

public static class AoeOutwardLaunchPatch
{
	private static class DevLog
	{
		public const bool Enabled = false;
	}

	[HarmonyPatch(typeof(Aoe), "OnHit")]
	private static class Aoe_OnHit_OutwardLaunchPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			MethodInfo replacementMethod = AccessTools.Method(typeof(AoeOutwardLaunchPatch), "GetLaunchDirection");
			bool patched = false;
			foreach (CodeInstruction instruction in instructions)
			{
				if (!patched && IsDirToCall(instruction))
				{
					yield return new CodeInstruction(OpCodes.Ldarg_0);
					yield return new CodeInstruction(OpCodes.Call, replacementMethod);
					patched = true;
					Log("Patched Aoe.OnHit launch direction.");
				}
				else
				{
					yield return instruction;
				}
			}
			if (!patched)
			{
				Log("WARNING: Could not find DirTo call inside Aoe.OnHit.");
			}
		}
	}

	private static readonly HashSet<string> OutwardLaunchAoes = new HashSet<string> { "aoe_totemcaller_shield_break_DO" };
	private static void Log(string msg)
	{
	}

	private static bool IsDirToCall(CodeInstruction instruction)
	{
		if (instruction.opcode != OpCodes.Call && instruction.opcode != OpCodes.Callvirt)
		{
			return false;
		}
		if (!(instruction.operand is MethodInfo methodInfo))
		{
			return false;
		}
		if (methodInfo.Name != "DirTo")
		{
			return false;
		}
		if (methodInfo.ReturnType != typeof(Vector3))
		{
			return false;
		}
		ParameterInfo[] parameters = methodInfo.GetParameters();
		if (parameters.Length == 2 && parameters[0].ParameterType == typeof(Vector3))
		{
			return parameters[1].ParameterType == typeof(Vector3);
		}
		return false;
	}

	private static Vector3 GetLaunchDirection(Vector3 from, Vector3 to, Aoe aoe)
	{
		Vector3 normalized = (to - from).normalized;
		if (aoe == null)
		{
			return normalized;
		}
		if (!aoe.m_launchCharacters)
		{
			return normalized;
		}
		string prefabName = Utils.GetPrefabName(aoe.name);
		if (!OutwardLaunchAoes.Contains(prefabName))
		{
			return normalized;
		}
		Vector3 normalized2 = (from - to).normalized;
		Log("Inverted launch direction for " + prefabName);
		return normalized2;
	}
}
