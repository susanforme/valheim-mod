using System;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;
using HarmonyLib;

namespace BalrondExtraSkills;

internal static class HarmonyCompat
{
	private static readonly string[] ConventionalPatchMethods = new string[4] { "Prefix", "Postfix", "Transpiler", "Finalizer" };

	internal static void PatchAssembly(Harmony harmony, Assembly assembly, ManualLogSource log)
	{
		if (harmony == null)
		{
			throw new ArgumentNullException("harmony");
		}
		if (assembly == null)
		{
			throw new ArgumentNullException("assembly");
		}
		int num = 0;
		int num2 = 0;
		Type[] array;
		try
		{
			array = assembly.GetTypes();
		}
		catch (ReflectionTypeLoadException ex)
		{
			array = ex.Types.Where((Type t) => t != null).ToArray();
			log?.LogWarning("Harmony compatibility scan encountered type-load warnings: " + ex.Message);
		}
		Type[] array2 = array;
		foreach (Type type in array2)
		{
			if (type?.Namespace?.StartsWith("BalrondExtraSkills", StringComparison.Ordinal) != true) continue;
			if (IsPatchClass(type))
			{
				try
				{
					harmony.CreateClassProcessor(type).Patch();
					num++;
				}
				catch (Exception ex2)
				{
					num2++;
					log?.LogError("Skipped incompatible Harmony patch class " + type.FullName + ". Remaining patches continue. " + ex2);
				}
			}
		}
		if (log != null)
		{
			if (num2 == 0)
			{
				log.LogInfo("Harmony compatibility registration completed: " + num + " patch classes.");
				return;
			}
			log.LogWarning("Harmony compatibility registration completed: " + num + " patch classes, " + num2 + " skipped.");
		}
	}

	private static bool IsPatchClass(Type type)
	{
		if (type == null)
		{
			return false;
		}
		bool flag = type.GetCustomAttributes(typeof(HarmonyPatch), inherit: false).Length != 0;
		MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MethodInfo methodInfo in methods)
		{
			bool flag2 = methodInfo.GetCustomAttributes(typeof(HarmonyPatch), inherit: false).Length != 0;
			if ((Enumerable.Contains(ConventionalPatchMethods, methodInfo.Name) || methodInfo.GetCustomAttributes(typeof(HarmonyPrefix), inherit: false).Length != 0 || methodInfo.GetCustomAttributes(typeof(HarmonyPostfix), inherit: false).Length != 0 || methodInfo.GetCustomAttributes(typeof(HarmonyTranspiler), inherit: false).Length != 0 || methodInfo.GetCustomAttributes(typeof(HarmonyFinalizer), inherit: false).Length != 0) && (flag || flag2))
			{
				return true;
			}
		}
		return false;
	}
}
