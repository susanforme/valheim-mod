using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal class Game_Patches
{
	[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
	public static class ZInput_GetMouseScrollWheel_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		public static bool Prefix(ref float __result)
		{
			if (!LandscapeTools.Enabled || !Selection_Patches.IsUsingHoe(Player.m_localPlayer) || Hud.IsPieceSelectionVisible() || !LandscapeSettings.useScrollWheel.Value || (LandscapeSettings.scrollModKey.Value != KeyCode.None && !Input.GetKey(LandscapeSettings.scrollModKey.Value)))
			{
				return true;
			}
			__result = 0f;
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
	public static class Humanoid_UpdateEquipmentStatusEffects_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		public static void Prefix(Humanoid __instance)
		{
			LandscapeTools.ApplyHoeStatusEffect(PrefabManager.Instance.GetPrefab("DirtyHoe"));
			LandscapeTools.ApplyHoeStatusEffect(__instance);
		}
	}
}
