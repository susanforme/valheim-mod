using System;
using System.Diagnostics;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class NativeProfileSave
{
	[HarmonyPatch(typeof(PlayerProfile), "Save")]
	internal static class SaveResult
	{
		private static void Postfix(PlayerProfile __instance, bool __result)
		{
			if (__instance == expected)
			{
				observed = true;
				returnedSuccess = __result;
			}
		}
	}

	[ThreadStatic]
	private static PlayerProfile expected;
	[ThreadStatic]
	private static bool observed;
	[ThreadStatic]
	private static bool returnedSuccess;
	private static float nextSlowSaveLog;
	public static bool TrySave(Player player, out string error)
	{
		error = "";
		if (!player || player != Player.m_localPlayer || !Game.instance || expected != null)
		{
			error = "⟦dr_error_101⟧";
			return false;
		}
		Stopwatch stopwatch = Stopwatch.StartNew();
		try
		{
			expected = Game.instance.GetPlayerProfile();
			observed = (returnedSuccess = false);
			if (SaveSystem.HasSessionFlag(SaveSystemSessionFlags.DontSaveCharacter))
			{
				error = "⟦dr_error_102⟧";
				return false;
			}
			expected.SavePlayerData(player);
			expected.Save();
			if (!observed || !returnedSuccess)
			{
				error = "⟦dr_error_102⟧";
				return false;
			}
			return true;
		}
		catch (Exception ex)
		{
			error = ex.Message;
			return false;
		}
		finally
		{
			if (stopwatch.ElapsedMilliseconds >= 150 && Time.unscaledTime >= nextSlowSaveLog)
			{
				nextSlowSaveLog = Time.unscaledTime + 30f;
				Plugin.Instance?.LogInfo("Warehouse character checkpoint: " + stopwatch.ElapsedMilliseconds + " ms; storage=" + (expected?.m_fileSource).ToString());
			}
			expected = null;
		}
	}
}
