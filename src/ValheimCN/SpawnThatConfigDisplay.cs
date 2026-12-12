using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCN;

internal static class SpawnThatConfigDisplay
{
	private const string PluginGuid = "asharppen.valheim.spawn_that";

	internal static void Install(Harmony harmony, Assembly configurationManagerAssembly)
	{
		var searcher = configurationManagerAssembly.GetType("ConfigurationManager.SettingSearcher");
		if (searcher == null || AccessTools.DeclaredMethod(searcher, "GetPluginConfig", new[] { typeof(BaseUnityPlugin) }) is not { } method)
			return;

		try
		{
			harmony.Patch(method, transpiler: new HarmonyMethod(typeof(SpawnThatConfigDisplay), nameof(UseSpawnThatConfig)));
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("配置管理器无法显示 Spawn That 的设置：" + ex.Message);
		}
	}

	private static IEnumerable<CodeInstruction> UseSpawnThatConfig(IEnumerable<CodeInstruction> instructions)
	{
		var getter = AccessTools.PropertyGetter(typeof(BaseUnityPlugin), nameof(BaseUnityPlugin.Config));
		var read = AccessTools.DeclaredMethod(typeof(SpawnThatConfigDisplay), nameof(ReadPluginConfig));
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(getter))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = read;
			}
			yield return instruction;
		}
	}

	private static ConfigFile ReadPluginConfig(BaseUnityPlugin plugin)
	{
		ConfigFile config = plugin.Config;
		if (plugin.Info?.Metadata?.GUID != PluginGuid || config is { Count: > 0 } || !LocEngine.ConfigUiEnabled)
			return config;

		// Spawn That binds spawn_that.cfg separately. Expose its live entries to the existing settings editor.
		var manager = plugin.GetType().Assembly.GetType("SpawnThat.Configuration.ConfigurationManager");
		var general = manager == null ? null : AccessTools.DeclaredField(manager, "GeneralConfig")?.GetValue(null);
		return general == null ? config : AccessTools.DeclaredField(general.GetType(), "Config")?.GetValue(general) as ConfigFile ?? config;
	}
}
