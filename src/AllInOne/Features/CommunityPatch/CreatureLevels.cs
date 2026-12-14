using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class CreatureLevels
{
	private static FieldInfo map, forest, heights, factor, show;
	private static Type itemData;
	private static MethodInfo initialize;
	private static Minimap deferred;

	internal static void Attach(Harmony harmony, Assembly assembly)
	{
		itemData = assembly.GetType("CreatureLevelControl.OriginalItemData");
		var items = assembly.GetType("CreatureLevelControl.ItemControl+PatchConfigReading");
		if (items != null && itemData != null && typeof(Component).IsAssignableFrom(itemData))
		{
			initialize = AccessTools.DeclaredMethod(itemData, "Init", Type.EmptyTypes);
			var setup = AccessTools.DeclaredMethod(items, "Postfix");
			if (setup != null && initialize?.ReturnType == typeof(void))
				harmony.Patch(setup, transpiler: new HarmonyMethod(typeof(CreatureLevels), nameof(Once)));
		}
		if (Settings.Dedicated) return;
		var circles = assembly.GetType("CreatureLevelControl.WorldLevelMinimapCircles");
		var config = assembly.GetType("CreatureLevelControl.CreatureLevelControl");
		var patch = assembly.GetType("CreatureLevelControl.WorldLevelMinimapCircles+PatchMinimapCircles");
		if (circles == null || config == null || patch == null) return;
		var generate = AccessTools.DeclaredMethod(patch, "Postfix", new[] { typeof(Minimap) });
		var draw = AccessTools.DeclaredMethod(circles, "DrawDistanceLevelCircles", new[] { typeof(Minimap) });
		map = AccessTools.DeclaredField(circles, "originalMapColors");
		forest = AccessTools.DeclaredField(circles, "originalForestColors");
		heights = AccessTools.DeclaredField(circles, "originalHeightColors");
		factor = AccessTools.DeclaredField(config, "difficultySecondFactor");
		show = AccessTools.DeclaredField(config, "displayDistanceFromSpawnCircles");
		if (generate == null || draw == null || map?.FieldType != typeof(Color[]) || forest?.FieldType != typeof(Color[]) ||
			heights?.FieldType != typeof(Color[]) || factor == null || show == null) return;
		harmony.Patch(draw, prefix: new HarmonyMethod(typeof(CreatureLevels), nameof(Draw)));
		harmony.Patch(generate, prefix: new HarmonyMethod(typeof(CreatureLevels), nameof(Generate)));
	}

	private static IEnumerable<CodeInstruction> Once(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var method = AccessTools.Method(typeof(GameObject), "AddComponent", Type.EmptyTypes);
		if (method == null || !method.IsGenericMethodDefinition) return code;
		var add = method.MakeGenericMethod(itemData);
		for (int i = 1; i < code.Count; i++)
		{
			if (!code[i - 1].Calls(add) || !code[i].Calls(initialize)) continue;
			code[i - 1].opcode = OpCodes.Call;
			code[i - 1].operand = AccessTools.Method(typeof(CreatureLevels), nameof(InitializeItem));
			code[i].opcode = OpCodes.Nop;
			code[i].operand = null;
			break;
		}
		return code;
	}

	private static void InitializeItem(GameObject item)
	{
		if (!item || Performance.ItemData.Active() && item.GetComponent(itemData)) return;
		initialize.Invoke(item.AddComponent(itemData), null);
	}

	private static bool Needed() => !Performance.Circles.Value ||
		factor.GetValue(null) is not ConfigEntryBase mode || show.GetValue(null) is not ConfigEntryBase visible ||
		mode.BoxedValue.ToString() == "Distance" && visible.BoxedValue.ToString() == "On";

	private static void ClearPixels()
	{
		map.SetValue(null, null);
		forest.SetValue(null, null);
		heights.SetValue(null, null);
	}

	internal static void Reset()
	{
		if (deferred) ClearPixels();
		deferred = null;
	}

	private static bool Generate(Minimap __0, bool __runOriginal)
	{
		if (!__runOriginal) return true;
		deferred = null;
		if (!__0 || Needed()) return true;
		ClearPixels();
		deferred = __0;
		return false;
	}

	private static bool Draw(Minimap __0)
	{
		if (!deferred || deferred != __0) return true;
		if (!Needed() || !__0.m_mapTexture || !__0.m_forestMaskTexture || !__0.m_heightTexture) return false;
		map.SetValue(null, __0.m_mapTexture.GetPixels());
		forest.SetValue(null, __0.m_forestMaskTexture.GetPixels());
		heights.SetValue(null, __0.m_heightTexture.GetPixels());
		deferred = null;
		return true;
	}
}
