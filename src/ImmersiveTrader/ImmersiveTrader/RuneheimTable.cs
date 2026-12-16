using System;
using System.Reflection;
using HarmonyLib;
using HypnoCode;
using HypnoCode.Crafting;

namespace ImmersiveTrader;

[HarmonyPatch(typeof(InventoryGui), "Show")]
internal static class RuneheimTable
{
	private static bool looked;

	private static MethodInfo? restore;

	private static MethodInfo? park;

	private static void Prefix()
	{
		if (looked)
		{
			return;
		}
		looked = true;
		Type type = Compat.FindType("RuneheimUI.VanillaHider");
		if (type == null)
		{
			return;
		}
		try
		{
			Type type2 = Compat.FindType("RuneheimUI.PovLook");
			Type type3 = Compat.FindType("RuneheimUI.CraftPanel");
			Type type4 = Compat.FindType("RuneheimUI.CraftingWindow");
			restore = AccessTools.Method(type, "Restore", new Type[1] { typeof(string) });
			park = AccessTools.Method(type, "ParkCrafting", new Type[3]
			{
				typeof(InventoryGui),
				typeof(bool),
				typeof(string)
			});
			MethodInfo methodInfo = ((type2 == null) ? null : AccessTools.Method(type2, "StandsDown"));
			MethodInfo methodInfo2 = ((type3 == null) ? null : AccessTools.DeclaredMethod(type3, "HideVanilla", new Type[1] { typeof(bool) }));
			MethodInfo methodInfo3 = ((type4 == null) ? null : AccessTools.DeclaredMethod(type4, "HideVanilla", new Type[1] { typeof(bool) }));
			if (restore == null || park == null || methodInfo == null || methodInfo2 == null || methodInfo3 == null)
			{
				Plugin.Log.LogWarning("RuneheimUI: its crafting panel was not found as expected; the tabs of the traders' table may not show with it.");
				return;
			}
			Harmony harmony = new Harmony("p0kahontazz.immersivetrader.runeheim");
			HarmonyMethod prefix = new HarmonyMethod(typeof(RuneheimTable), "HideVanillaPrefix");
			harmony.Patch(methodInfo2, prefix);
			harmony.Patch(methodInfo3, prefix);
			harmony.Patch(methodInfo, null, new HarmonyMethod(typeof(RuneheimTable), "StandsDownPostfix"));
			Plugin.Log.LogInfo("RuneheimUI: at the traders' table the game's crafting window is shown, with the table's tabs.");
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("RuneheimUI: the traders' table could not be set up for it: " + ex.Message);
		}
	}

	private static bool AtOurTable()
	{
		if (Stations.Ours(Player.m_localPlayer, out var def))
		{
			if (def.Pages.Length == 0)
			{
				return def.ExtraTab != null;
			}
			return true;
		}
		return false;
	}

	private static bool IsCraftingElement(object element)
	{
		string name = element.GetType().Name;
		if (!(name == "CraftPanel"))
		{
			return name == "CraftingWindow";
		}
		return true;
	}

	private static void StandsDownPostfix(object __0, ref bool __result)
	{
		if (!__result && __0 != null && IsCraftingElement(__0) && AtOurTable())
		{
			__result = true;
		}
	}

	private static bool HideVanillaPrefix(object __instance)
	{
		if (InventoryGui.instance == null || !AtOurTable())
		{
			return true;
		}
		restore.Invoke(null, new object[1] { "Vanilla crafting panel" });
		park.Invoke(null, new object[3]
		{
			InventoryGui.instance,
			false,
			(__instance.GetType().Name == "CraftPanel") ? "clean" : "window"
		});
		return false;
	}
}
