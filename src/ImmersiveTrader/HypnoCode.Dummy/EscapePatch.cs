using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dummy;

[HarmonyPatch(typeof(Menu), "Update")]
internal static class EscapePatch
{
	private static bool Prefix()
	{
		if (!TrainingWindow.IsOpen)
		{
			return true;
		}
		if (ZInput.GetKeyDown(KeyCode.Escape))
		{
			TrainingWindow.Close();
			return false;
		}
		return true;
	}
}
