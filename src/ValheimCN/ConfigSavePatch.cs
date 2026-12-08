using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCN;

internal static class ConfigSavePatch
{
	internal static void Apply(Harmony harmony)
	{
		if (harmony == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = AccessTools.Method(typeof(ConfigFile), "Save");
			if (methodInfo == null)
			{
				ValheimCNPlugin.Warn("未找到 ConfigFile.Save，cfg 注释保存后置补丁未挂载。");
				return;
			}
			harmony.Patch(methodInfo, null, new HarmonyMethod(AccessTools.Method(typeof(ConfigSavePatch), "Postfix")));
			ValheimCNPlugin.Log("已拦截 ConfigFile.Save（保存后同步汉化 cfg 注释）。");
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("cfg 补丁挂载失败：" + ex.Message);
		}
	}

	private static void Postfix(ConfigFile __instance)
	{
		try
		{
			ConfigLocalizer.OnConfigSaved(__instance);
		}
		catch (Exception)
		{
		}
	}
}
