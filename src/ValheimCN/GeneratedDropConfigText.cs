using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;

namespace ValheimCN;

internal static class GeneratedDropConfigText
{
	private static readonly string[] PluginGuids = { "MonsterLabZ", "Therzie.Warfare", "Therzie.Monstrum", "Therzie.Wizardry" };
	private static readonly Dictionary<Assembly, string> Owners = new();
	private static readonly HashSet<string> CreatureLabels = new(StringComparer.Ordinal)
	{
		"per level", "per player", "Loot is multiplied by the creature's level.", "Drops one per player."
	};
	private static int lastPluginCount = -1;

	internal static void TryLateInstall()
	{
		var plugins = Chainloader.PluginInfos;
		if (lastPluginCount == plugins.Count)
			return;

		bool waitingForInstance = false;
		foreach (string guid in PluginGuids)
		{
			if (!plugins.TryGetValue(guid, out var plugin))
				continue;
			if (plugin.Instance == null)
			{
				waitingForInstance = true;
				continue;
			}
			var assembly = plugin.Instance.GetType().Assembly;
			if (Owners.ContainsKey(assembly))
				continue;

			bool creature = guid == "MonsterLabZ";
			var type = assembly.GetType(creature ? "CreatureManager.Creature" : "ItemManager.Item");
			if (type == null || AccessTools.DeclaredMethod(type, creature ? "drawConfigTable" : "drawDropsConfigTable") is not { } method)
				continue;

			Owners[assembly] = guid;
			try
			{
				ValheimCNPlugin.HarmonyInstance.Patch(method, transpiler: new HarmonyMethod(typeof(GeneratedDropConfigText), nameof(TranslateLabels)));
			}
			catch (Exception ex)
			{
				ValheimCNPlugin.Warn(guid + " 掉落物配置文案无法汉化：" + ex.Message);
			}
		}
		if (!waitingForInstance)
			lastPluginCount = plugins.Count;
	}

	private static IEnumerable<CodeInstruction> TranslateLabels(IEnumerable<CodeInstruction> instructions, MethodBase __originalMethod)
	{
		string guid = Owners[__originalMethod.DeclaringType.Assembly];
		var translate = AccessTools.DeclaredMethod(typeof(GeneratedDropConfigText), nameof(TranslateLabel));
		foreach (var instruction in instructions)
		{
			yield return instruction;
			if (instruction.opcode == OpCodes.Ldstr && instruction.operand is string label &&
				(guid == "MonsterLabZ" ? CreatureLabels.Contains(label) : label == "Level scaling drop amount"))
			{
				yield return new CodeInstruction(OpCodes.Ldstr, guid);
				yield return new CodeInstruction(OpCodes.Call, translate);
			}
		}
	}

	private static string TranslateLabel(string label, string guid) =>
		LocEngine.ConfigUiEnabled && LocEngine.Get(guid) is { Active: true } dictionary &&
		dictionary.GlobalExact.TryGetValue(label, out string translated) ? translated : label;
}
