using System;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using Valheim.UI;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(ElementInfo), "Set", new Type[]
{
	typeof(IRadialConfig),
	typeof(bool)
})]
internal static class BoardWheelTooltipPatch
{
	internal static readonly FieldInfo? InventoryInfo = AccessTools.Field(typeof(ElementInfo), "m_inventoryInfo");

	private static readonly string[] ArmorFields = new string[3] { "m_armorBG", "m_armorIcon", "m_armorText" };

	internal static bool BoardOpen;

	private static bool _centreHidden;

	private static readonly FieldInfo?[] CentreFields = new string[3] { "m_icon", "m_title", "m_subTitle" }.Select((string n) => AccessTools.Field(typeof(ElementInfo), n)).ToArray();

	internal static void HideCentre(ElementInfo info, bool hide)
	{
		if (!hide && !_centreHidden)
		{
			return;
		}
		_centreHidden = hide;
		FieldInfo[] centreFields = CentreFields;
		for (int i = 0; i < centreFields.Length; i++)
		{
			if (centreFields[i]?.GetValue(info) is Behaviour behaviour && behaviour != null)
			{
				behaviour.enabled = !hide;
			}
		}
	}

	private static void Postfix(ElementInfo __instance, IRadialConfig config)
	{
		BoardOpen = config is BoardRootConfig;
		if (!(InventoryInfo?.GetValue(__instance) is RadialInventoryInfo radialInventoryInfo) || radialInventoryInfo == null)
		{
			return;
		}
		if (BoardOpen)
		{
			radialInventoryInfo.gameObject.SetActive(value: true);
			radialInventoryInfo.SetAlpha(1f);
		}
		HideCentre(__instance, BoardOpen);
		string[] armorFields = ArmorFields;
		foreach (string name in armorFields)
		{
			if (AccessTools.Field(typeof(RadialInventoryInfo), name)?.GetValue(radialInventoryInfo) is Component component && component != null)
			{
				component.gameObject.SetActive(!BoardOpen);
			}
		}
	}
}
