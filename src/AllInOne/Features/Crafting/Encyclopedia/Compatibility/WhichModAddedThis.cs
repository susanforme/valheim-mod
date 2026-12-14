using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace VNEI.Logic.Compatibility;

public class WhichModAddedThis
{
	private static MethodInfo GetTooltipModNameMethod;

	public static bool IsLoaded => Chainloader.PluginInfos.ContainsKey("com.maxsch.valheim.WhichModAddedThis");

	static WhichModAddedThis()
	{
		if (IsLoaded)
		{
			Type type = AccessTools.TypeByName("WhichModAddedThis.Patches, WhichModAddedThis");
			if (type != null) GetTooltipModNameMethod = AccessTools.Method(type, "GetTooltipModName");
		}
	}

	public static string GetTooltipModName(string modName)
	{
		if (GetTooltipModNameMethod != null)
		{
			return (string)GetTooltipModNameMethod.Invoke(null, new object[1] { modName });
		}
		return string.Empty;
	}
}
