using System.Globalization;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Abilities;

public static class AbilityCooldownSave
{
	[HarmonyPatch(typeof(Player), "Save")]
	public static class Player_Save_Patch
	{
		public static void Prefix(Player __instance)
		{
			Store(__instance);
		}
	}

	[HarmonyPatch(typeof(Player), "Load")]
	public static class Player_Load_Patch
	{
		public static void Postfix(Player __instance)
		{
			Restore(__instance);
		}
	}

	private static string SaveKey(string abilityID)
	{
		return "EpicLoot." + abilityID + ".CooldownRemaining";
	}

	private static void Store(Player player)
	{
		ZDO zDO = ((Character)player).m_nview?.GetZDO();
		if (ZNet.instance == null || zDO == null)
		{
			return;
		}
		float num = (float)ZNet.instance.GetTimeSeconds();
		foreach (string key in AbilityDefinitions.Abilities.Keys)
		{
			float num2 = zDO.GetFloat(Ability.CooldownEndKeyFor(key)) - num;
			if (num2 > 0f)
			{
				player.m_customData[SaveKey(key)] = num2.ToString(CultureInfo.InvariantCulture);
			}
			else
			{
				player.m_customData.Remove(SaveKey(key));
			}
		}
	}

	private static void Restore(Player player)
	{
		ZDO zDO = ((Character)player).m_nview?.GetZDO();
		if (ZNet.instance == null || zDO == null)
		{
			return;
		}
		float num = (float)ZNet.instance.GetTimeSeconds();
		foreach (AbilityDefinition value2 in AbilityDefinitions.Abilities.Values)
		{
			if (player.m_customData.TryGetValue(SaveKey(value2.ID), out var value) && float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				result = Mathf.Min(result, value2.Cooldown);
				if (result > 0f)
				{
					zDO.Set(Ability.CooldownEndKeyFor(value2.ID), num + result);
				}
			}
		}
	}
}
