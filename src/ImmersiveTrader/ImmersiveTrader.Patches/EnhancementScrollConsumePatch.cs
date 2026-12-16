using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using HarmonyLib;

namespace ImmersiveTrader.Patches;

[HarmonyPatch]
internal static class EnhancementScrollConsumePatch
{
	private static IEnumerable<MethodBase> TargetMethods()
	{
		return from m in typeof(Player).GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
			where m.Name == "ConsumeItem" && m.ReturnType == typeof(bool) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(ItemDrop.ItemData)) && m.GetParameters().Any((ParameterInfo p) => p.ParameterType == typeof(Inventory))
			select m;
	}

	private static bool Prepare()
	{
		if (TargetMethods().Any())
		{
			return true;
		}
		Plugin.Log.LogWarning("Enhancement scrolls: Player.ConsumeItem not found; refresh/Rested handling disabled.");
		return false;
	}

	private static bool Prefix(Player __instance, object[] __args, ref bool __result)
	{
		try
		{
			if ((object)__instance != Player.m_localPlayer)
			{
				return true;
			}
			ItemDrop.ItemData itemData = __args.OfType<ItemDrop.ItemData>().FirstOrDefault();
			Inventory inventory = __args.OfType<Inventory>().FirstOrDefault();
			string text = EnhancementScrollItems.IdFor(itemData);
			if (text == null || itemData == null || inventory == null)
			{
				return true;
			}
			bool flag;
			if (EnhancementStatusRegistry.TryRefresh(__instance, text))
			{
				flag = true;
			}
			else
			{
				if (!(text == "rested"))
				{
					return true;
				}
				flag = EnhancementStatusRegistry.Apply(__instance, "rested", 1200f, out string _);
			}
			if (!flag)
			{
				__result = false;
				return false;
			}
			inventory.RemoveOneItem(itemData);
			__instance.Message(MessageHud.MessageType.TopLeft, Tr.F("{0}: {1} min", EnhancementStatusRegistry.DisplayName(text), (text == "rested") ? "20" : "30"));
			__result = true;
			return false;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Enhancement scroll consume handling failed, using vanilla: " + ex.Message);
			return true;
		}
	}
}
