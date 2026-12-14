using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

internal static class PatchDiagnostics
{
	internal static void Report(ManualLogSource log)
	{
		if (log != null)
		{
			int checkedCount = 0;
			int missingCount = 0;
			Check(log, "Arcana: Player.RPC_UseEitr(long,float)", AccessTools.Method(typeof(Player), "RPC_UseEitr", new Type[2]
			{
				typeof(long),
				typeof(float)
			}), ref checkedCount, ref missingCount);
			Check(log, "Hauling: Player.UpdateStats(float)", AccessTools.Method(typeof(Player), "UpdateStats", new Type[1] { typeof(float) }), ref checkedCount, ref missingCount);
			Check(log, "Exploration: Minimap.Explore(Vector3,float)", AccessTools.Method(typeof(Minimap), "Explore", new Type[2]
			{
				typeof(Vector3),
				typeof(float)
			}), ref checkedCount, ref missingCount);
			Check(log, "Exploration: Minimap.Explore(int,int)", AccessTools.Method(typeof(Minimap), "Explore", new Type[2]
			{
				typeof(int),
				typeof(int)
			}), ref checkedCount, ref missingCount);
			Check(log, "Exploration: Player.AddKnownBiome", FindDeclaredMethod(typeof(Player), "AddKnownBiome"), ref checkedCount, ref missingCount);
			Check(log, "Exploration: Player.AddKnownLocationName", FindDeclaredMethod(typeof(Player), "AddKnownLocationName"), ref checkedCount, ref missingCount);
			Check(log, "Fortitude: Character.ApplyDamage", FindDeclaredMethod(typeof(Character), "ApplyDamage"), ref checkedCount, ref missingCount);
			Check(log, "Fortitude: Player.GetBodyArmor", FindDeclaredMethod(typeof(Player), "GetBodyArmor"), ref checkedCount, ref missingCount);
			Check(log, "Woodcutting: TreeBase.RPC_Damage", FindDeclaredMethod(typeof(TreeBase), "RPC_Damage"), ref checkedCount, ref missingCount);
			if (missingCount == 0)
			{
				log.LogInfo("[BES diagnostics] Critical gameplay patches active: " + checkedCount + "/" + checkedCount + ".");
			}
			else
			{
				log.LogWarning("[BES diagnostics] Missing critical gameplay patches: " + missingCount + " of " + checkedCount + ". See warnings above.");
			}
		}
	}

	private static MethodBase FindDeclaredMethod(Type type, string name)
	{
		List<MethodInfo> declaredMethods = AccessTools.GetDeclaredMethods(type);
		if (declaredMethods == null)
		{
			return null;
		}
		for (int i = 0; i < declaredMethods.Count; i++)
		{
			MethodInfo methodInfo = declaredMethods[i];
			if (methodInfo != null && methodInfo.Name == name)
			{
				return methodInfo;
			}
		}
		return null;
	}

	private static void Check(ManualLogSource log, string label, MethodBase method, ref int checkedCount, ref int missingCount)
	{
		checkedCount++;
		if (method == null)
		{
			missingCount++;
			log.LogWarning("[BES diagnostics] Target not found: " + label);
			return;
		}
		Patches patchInfo = Harmony.GetPatchInfo(method);
		if (patchInfo == null || patchInfo.Owners == null || !patchInfo.Owners.Contains("balrond.astafaraios.BalrondExtraSkills"))
		{
			missingCount++;
			log.LogWarning("[BES diagnostics] Patch owner not present on target: " + label);
		}
	}
}
