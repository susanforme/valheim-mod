using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
public static class TooltipColor
{
	private class StatusEffectTextColorDef
	{
		public readonly string StatusEffectPrefabName;
		public readonly string TooltipColor;
		public StatusEffectTextColorDef(string statusEffectPrefabName, string tooltipColor)
		{
			StatusEffectPrefabName = statusEffectPrefabName;
			TooltipColor = tooltipColor;
		}
	}

	[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
	private static class SE_Stats_GetTooltipString_TooltipColorPatch
	{
		private static void Postfix(SE_Stats __instance, ref string __result)
		{
			try
			{
				if (!(__instance == null) && !string.IsNullOrEmpty(__result))
				{
					StatusEffectTextColorDef statusEffectTextColorDef = GetStatusEffectTextColorDef(Utils.GetPrefabName(__instance.name));
					if (statusEffectTextColorDef != null && !string.IsNullOrEmpty(statusEffectTextColorDef.TooltipColor))
					{
						ApplyTooltipDescriptionColor(__instance, statusEffectTextColorDef.TooltipColor, ref __result);
					}
				}
			}
			catch (Exception ex)
			{
				Debug.LogError("[TooltipColor] ERROR: " + ex);
			}
		}
	}

	private static readonly List<StatusEffectTextColorDef> StatusEffectTextColorDefs = new List<StatusEffectTextColorDef>
	{
		new StatusEffectTextColorDef("SE_MushroomcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_TotemcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_DeathcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_FrostcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_FirecallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_StonecallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_WindcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_LightcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_StormcallerArmor_DO", "#f0bdff"),
		new StatusEffectTextColorDef("SE_BloodcallerArmor_DO", "#f0bdff")
	};
	private static void ApplyTooltipDescriptionColor(SE_Stats se, string color, ref string result)
	{
		if (se == null || string.IsNullOrEmpty(color))
		{
			return;
		}
		string tooltip = se.m_tooltip;
		if (!string.IsNullOrEmpty(tooltip))
		{
			if (result.StartsWith(tooltip + "\n\n"))
			{
				result = Colorize(tooltip, color) + result.Substring(tooltip.Length);
			}
			else if (result.StartsWith(tooltip + "\n"))
			{
				result = Colorize(tooltip, color) + result.Substring(tooltip.Length);
			}
			else if (result == tooltip)
			{
				result = Colorize(tooltip, color);
			}
		}
	}

	private static StatusEffectTextColorDef GetStatusEffectTextColorDef(string sePrefabName)
	{
		if (string.IsNullOrEmpty(sePrefabName))
		{
			return null;
		}
		foreach (StatusEffectTextColorDef statusEffectTextColorDef in StatusEffectTextColorDefs)
		{
			if (statusEffectTextColorDef != null && statusEffectTextColorDef.StatusEffectPrefabName == sePrefabName)
			{
				return statusEffectTextColorDef;
			}
		}
		return null;
	}

	private static string Colorize(string text, string color)
	{
		if (string.IsNullOrEmpty(text))
		{
			return "";
		}
		if (string.IsNullOrEmpty(color))
		{
			return text;
		}
		return "<color=" + color + ">" + text + "</color>";
	}
}
