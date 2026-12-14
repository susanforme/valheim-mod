// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class FoodTimer
{
	private static AccessTools.FieldRef<Player, float> _timerRef;

	internal static float Rate
	{
		get
		{
			if (!Settings.Ready || AllInOnePlugin.FoodTimerSpeed == null)
			{
				return 1f;
			}
			return Mathf.Clamp01(AllInOnePlugin.FoodTimerSpeed.Value / 100f);
		}
	}

	internal static bool Slowed => Rate < 0.999f;

	internal static void BeforeTick(Player player, float dt, bool forceUpdate)
	{
		if (!Slowed || player == null)
		{
			return;
		}
		if (_timerRef == null)
		{
			_timerRef = AccessTools.FieldRefAccess<Player, float>("m_foodUpdateTimer");
		}
		if (!forceUpdate && _timerRef(player) + dt * Game.m_foodRate < 1f)
		{
			return;
		}
		List<Player.Food> foods = player.GetFoods();
		if (foods == null)
		{
			return;
		}
		float num = 1f - Rate;
		for (int i = 0; i < foods.Count; i++)
		{
			if (foods[i] != null)
			{
				foods[i].m_time += num;
			}
		}
	}

	internal static void AllowSwap(Player player, ItemDrop.ItemData item, ref bool result)
	{
		if (result || !Slowed || player == null || item == null || item.m_shared == null || item.m_shared.m_foodBurnTime <= 0f)
		{
			return;
		}
		List<Player.Food> foods = player.GetFoods();
		if (foods == null || foods.Count < 3)
		{
			return;
		}
		for (int i = 0; i < foods.Count; i++)
		{
			if (foods[i] != null && foods[i].m_item != null && foods[i].m_item.m_shared.m_name == item.m_shared.m_name)
			{
				return;
			}
		}
		result = true;
	}

	internal static void LeastLeft(Player player, ref Player.Food result)
	{
		if (result != null || !Slowed || player == null)
		{
			return;
		}
		List<Player.Food> foods = player.GetFoods();
		if (foods == null)
		{
			return;
		}
		for (int i = 0; i < foods.Count; i++)
		{
			if (foods[i] != null && (result == null || foods[i].m_time < result.m_time))
			{
				result = foods[i];
			}
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdateFood")]
internal static class Patch_Player_UpdateFood_Timer
{
	private static void Prefix(Player __instance, float dt, bool forceUpdate, bool __runOriginal)
	{
		if (__runOriginal) FoodTimer.BeforeTick(__instance, dt, forceUpdate);
	}
}

[HarmonyPatch(typeof(Player), "CanEat")]
internal static class Patch_Player_CanEat_Swap
{
	private static void Postfix(Player __instance, ItemDrop.ItemData item, ref bool __result)
	{
		FoodTimer.AllowSwap(__instance, item, ref __result);
	}
}

[HarmonyPatch(typeof(Player), "GetMostDepletedFood")]
internal static class Patch_Player_GetMostDepletedFood_Swap
{
	private static void Postfix(Player __instance, ref Player.Food __result)
	{
		FoodTimer.LeastLeft(__instance, ref __result);
	}
}
