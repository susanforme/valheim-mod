using System;
using HarmonyLib;

namespace Hunter_Legacy;

[HarmonyPatch(typeof(Player), "UpdateAttackBowDraw")]
internal static class BSU_UpdateAttackBowDraw_Prefix
{
	private static bool _wasBlockingDraw;
	private static string _blockedPrefab = "";
	private static bool Prefix(Player __instance, ItemDrop.ItemData weapon)
	{
		try
		{
			if (__instance != Player.m_localPlayer)
			{
				return true;
			}
			if (weapon?.m_shared == null)
			{
				_wasBlockingDraw = false;
				_blockedPrefab = "";
				return true;
			}
			string prefabName = BSU_Util.GetPrefabName(weapon);
			if (!BSU_Whitelist.Match(prefabName))
			{
				_wasBlockingDraw = false;
				_blockedPrefab = "";
				return true;
			}
			bool flag = BSU_Util.IsInAttackStrict(__instance);
			bool flag2 = BSU_DrawTransitionLock.IsPending(__instance, prefabName);
			if (flag2 & flag)
			{
				BSU_DrawTransitionLock.Clear(__instance);
				flag2 = false;
			}
			if (!flag && !flag2)
			{
				if (_wasBlockingDraw)
				{
					BSU_Log.Info("Bow draw unlocked after attack | prefab=" + _blockedPrefab);
				}
				_wasBlockingDraw = false;
				_blockedPrefab = "";
				return true;
			}
			BSU_Util.ResetBowDrawState(__instance, weapon);
			if (!_wasBlockingDraw || !string.Equals(_blockedPrefab, prefabName, StringComparison.Ordinal))
			{
				_wasBlockingDraw = true;
				_blockedPrefab = prefabName ?? "";
				BSU_Log.Info("Bow draw locked while attack is active | prefab=" + prefabName);
			}
			return false;
		}
		catch (Exception ex)
		{
			BSU_Log.Err("UpdateAttackBowDraw error: " + ex.GetType().Name + ": " + ex.Message);
			_wasBlockingDraw = false;
			_blockedPrefab = "";
			return true;
		}
	}
}
