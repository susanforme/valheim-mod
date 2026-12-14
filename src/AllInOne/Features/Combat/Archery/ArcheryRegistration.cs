using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace AllInOne.Combat;

[HarmonyPatch]
internal static class ArcheryRegistration
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		yield return AccessTools.Method(typeof(ObjectDB), "Awake");
		yield return AccessTools.Method(typeof(ObjectDB), "CopyOtherDB");
	}

	private static void Postfix()
	{
		ArcheryModule.TryRegisterItems();
		ArcheryModule.TryRegisterRecipes();
	}
}
