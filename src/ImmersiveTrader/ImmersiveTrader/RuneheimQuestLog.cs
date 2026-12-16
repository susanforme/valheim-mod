using System;
using System.Reflection;
using HarmonyLib;
using HypnoCode;
using TMPro;
using UnityEngine;

namespace ImmersiveTrader;

internal static class RuneheimQuestLog
{
	private static FieldInfo? accept;

	private static FieldInfo? hint;

	internal static void Setup()
	{
		Type type = Compat.FindType("RuneheimUI.QuestLogPage");
		if (type == null)
		{
			return;
		}
		try
		{
			MethodInfo methodInfo = AccessTools.Method(type, "OpenLogPrefix");
			MethodInfo methodInfo2 = AccessTools.Method(type, "Relayout");
			MethodInfo methodInfo3 = AccessTools.Method(type, "DrawDetails");
			accept = AccessTools.Field(type, "accept");
			hint = AccessTools.Field(type, "hint");
			if (methodInfo == null || methodInfo2 == null || methodInfo3 == null || accept == null || hint == null)
			{
				Plugin.Log.LogWarning("RuneheimUI: its quest page was not found as expected; it may still take the Quest Log key or show Accept.");
			}
			Harmony harmony = new Harmony("p0kahontazz.immersivetrader.runeheimlog");
			if (methodInfo != null)
			{
				harmony.Patch(methodInfo, new HarmonyMethod(typeof(RuneheimQuestLog), "OurLog"));
			}
			if (methodInfo2 != null)
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(typeof(RuneheimQuestLog), "NoAccept"));
			}
			if (methodInfo3 != null)
			{
				harmony.Patch(methodInfo3, null, new HarmonyMethod(typeof(RuneheimQuestLog), "NoAccept"));
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("RuneheimUI: its quest page could not be set up: " + ex.Message);
		}
	}

	private static bool OurLog(ref bool __result)
	{
		__result = true;
		return false;
	}

	private static void NoAccept()
	{
		if (accept?.GetValue(null) is Component component && (bool)component)
		{
			component.gameObject.SetActive(value: false);
		}
		if (hint?.GetValue(null) is TMP_Text tMP_Text && (bool)tMP_Text && tMP_Text.text.Contains("accept"))
		{
			tMP_Text.text = "";
		}
	}
}
