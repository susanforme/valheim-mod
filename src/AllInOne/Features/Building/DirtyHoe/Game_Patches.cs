using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.DirtyHoe;

internal class Game_Patches
{
	[HarmonyPatch(typeof(ZInput), "GetMouseScrollWheel")]
	public static class ZInput_GetMouseScrollWheel_Patch
	{
		private static bool Prepare() => !Settings.Dedicated;

		public static bool Prefix(ref float __result)
		{
			if (!MyDirtyHoeMod.Enabled || !Selection_Patches.IsUsingHoe(Player.m_localPlayer) || Hud.IsPieceSelectionVisible() || !MainConfig.useScrollWheel.Value || (MainConfig.scrollModKey.Value != KeyCode.None && !Input.GetKey(MainConfig.scrollModKey.Value)))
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
			MyDirtyHoeMod.ApplyHoeStatusEffect(PrefabManager.Instance.GetPrefab("DirtyHoe"));
			MyDirtyHoeMod.ApplyHoeStatusEffect(__instance);
		}
	}
}
