// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class FoodDecay
{
	internal static bool Enabled
	{
		get
		{
			if (Settings.Ready && AllInOnePlugin.NoFoodDecay != null)
			{
				return AllInOnePlugin.NoFoodDecay.Value;
			}
			return false;
		}
	}

	internal static float Floor
	{
		get
		{
			if (AllInOnePlugin.FoodMinStrength == null)
			{
				return 1f;
			}
			return Mathf.Clamp01(AllInOnePlugin.FoodMinStrength.Value / 100f);
		}
	}

	internal static void Restore(Player player, ref float hp, ref float stamina, ref float eitr)
	{
		if (!Enabled || player == null)
		{
			return;
		}
		float floor = Floor;
		if (floor <= 0f)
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
			Player.Food food = foods[i];
			if (food != null && food.m_item != null)
			{
				ItemDrop.ItemData.SharedData shared = food.m_item.m_shared;
				if (shared != null)
				{
					Add(shared.m_food * floor, food.m_health, ref hp);
					Add(shared.m_foodStamina * floor, food.m_stamina, ref stamina);
					Add(shared.m_foodEitr * floor, food.m_eitr, ref eitr);
				}
			}
		}
	}

	private static void Add(float target, float current, ref float total)
	{
		if (target > current)
		{
			total += target - current;
		}
	}
}

[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
internal static class Patch_Player_GetTotalFoodValue_NoDecay
{
	private static void Postfix(Player __instance, ref float hp, ref float stamina, ref float eitr)
	{
		FoodDecay.Restore(__instance, ref hp, ref stamina, ref eitr);
	}
}
