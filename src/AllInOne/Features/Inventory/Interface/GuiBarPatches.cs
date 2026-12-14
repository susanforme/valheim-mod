using AdventureBackpacks.Extensions;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.InventoryFeatures.Interface;

public class GuiBarPatches
{
	[HarmonyPatch(typeof(GuiBar), "Awake")]
	public static class GuiBarAwakePatch
	{
		public const string eaqsGUID = "randyknapp.mods.equipmentandquickslots";

		[HarmonyPrepare]
		private static bool Prepare()
		{
			return !PlayerExtensions.IsDedicatedOrHeadless();
		}

		private static bool Prefix(GuiBar __instance)
		{
			if (!Chainloader.PluginInfos.ContainsKey("randyknapp.mods.equipmentandquickslots") && __instance.name == "durability" && __instance.m_bar.sizeDelta.x != 54f)
			{
				__instance.m_bar.sizeDelta = new Vector2(54f, 0f);
			}
			return true;
		}
	}
}
