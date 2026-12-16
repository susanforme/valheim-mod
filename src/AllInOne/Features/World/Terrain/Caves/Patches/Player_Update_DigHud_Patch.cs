using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Voxels;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Player), "Update")]
internal static class Player_Update_DigHud_Patch
{
	private static float _nextPrewarm;
	internal static void Reset() => _nextPrewarm = 0f;

	private static void Postfix(Player __instance)
	{
		if (__instance == Player.m_localPlayer && Settings.Ready)
		{
			DigHud.Update(__instance);
			RePrewarm(__instance);
		}
	}

	private static void RePrewarm(Player player)
	{
		if (!player.InAttack() || Time.time < _nextPrewarm || !CaveSettings.DiggingEnabled)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon != null && DigSettings.IsDigTool(currentWeapon))
		{
			_nextPrewarm = Time.time + 0.1f;
			if (MeleeAim.Predict(player, currentWeapon, out var point, out var _))
			{
				VoxelWorld.Prewarm(point, ToolLimits.Swing(currentWeapon).Radius);
			}
		}
	}
}
