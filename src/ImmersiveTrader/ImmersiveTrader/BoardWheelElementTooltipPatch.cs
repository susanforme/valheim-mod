using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using Valheim.UI;

namespace ImmersiveTrader;

[HarmonyPatch]
internal static class BoardWheelElementTooltipPatch
{
	private static readonly MethodInfo? Target = AccessTools.GetDeclaredMethods(typeof(ElementInfo)).FirstOrDefault((MethodInfo m) => m.Name == "Set" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(RadialMenuElement));

	private static readonly MethodInfo? SetItemElement = AccessTools.GetDeclaredMethods(typeof(RadialInventoryInfo)).FirstOrDefault((MethodInfo m) => m.Name == "SetElement" && m.GetParameters().Length == 2 && m.GetParameters()[0].ParameterType == typeof(ItemElement));

	private static bool Prepare()
	{
		if (Target == null)
		{
			Plugin.Log.LogWarning("Board wheel: ElementInfo.Set(element, animator) not found; contract tooltips stay as the game shows them.");
		}
		return Target != null;
	}

	private static MethodBase? TargetMethod()
	{
		return Target;
	}

	private static void Postfix(ElementInfo __instance, RadialMenuElement __0, object __1)
	{
		if (!BoardWheelTooltipPatch.BoardOpen || !(__0 is ItemElement itemElement) || !(BoardWheelTooltipPatch.InventoryInfo?.GetValue(__instance) is RadialInventoryInfo radialInventoryInfo) || radialInventoryInfo == null)
		{
			return;
		}
		BoardWheelTooltipPatch.HideCentre(__instance, hide: true);
		radialInventoryInfo.gameObject.SetActive(value: true);
		radialInventoryInfo.SetAlpha(1f);
		try
		{
			SetItemElement?.Invoke(radialInventoryInfo, new object[2] { itemElement, __1 });
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Board wheel tooltip failed: " + ex.Message);
		}
	}
}
