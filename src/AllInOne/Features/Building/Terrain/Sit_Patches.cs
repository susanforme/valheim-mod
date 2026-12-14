using HarmonyLib;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal static class Sit_Patches
{
	[HarmonyPatch(typeof(Player), "StartEmote")]
	private static class Player_StartEmote_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		private static bool Prefix(Player __instance, string emote, ref bool __result)
		{
			if (emote == "sit" && __instance == Player.m_localPlayer && AltHeld() && HoldingHoe(__instance))
			{
				__result = false;
				return false;
			}
			return true;
		}
	}

	private const string HoePrefab = "DirtyHoe";

	private static bool AltHeld()
	{
		if (!ZInput.GetKey(KeyCode.LeftAlt, logWarning: false))
		{
			return ZInput.GetKey(KeyCode.RightAlt, logWarning: false);
		}
		return true;
	}

	private static bool HoldingHoe(Player player)
	{
		if (player == null)
		{
			return false;
		}
		ItemDrop.ItemData[] array = new ItemDrop.ItemData[2] { player.RightItem, player.LeftItem };
		foreach (ItemDrop.ItemData itemData in array)
		{
			if (itemData != null && itemData.m_dropPrefab != null && itemData.m_dropPrefab.name == "DirtyHoe")
			{
				return true;
			}
		}
		return false;
	}
}
