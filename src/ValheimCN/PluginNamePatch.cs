using BepInEx;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch(typeof(BepInPlugin), "Name", MethodType.Getter)]
internal static class PluginNamePatch
{
	internal static void Postfix(BepInPlugin __instance, ref string __result)
	{
		if ((ValheimCNPlugin.CfgEnabled == null || ValheimCNPlugin.CfgEnabled.Value) && LocEngine.PluginNameOverrides.TryGetValue(__instance.GUID, out var value) && value != null)
		{
			__result = value;
		}
	}
}
