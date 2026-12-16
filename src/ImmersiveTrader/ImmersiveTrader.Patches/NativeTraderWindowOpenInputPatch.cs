using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(StoreGui), "Update")]
internal static class NativeTraderWindowOpenInputPatch
{
	private static void Prefix()
	{
		NativeTraderWindow.KeepHelperAtNpc();
		if (NativeTraderWindow.HasActiveHelper && Time.frameCount - NativeTraderWindow.OpeningFrame <= 2)
		{
			ZInput.ResetButtonStatus("Use");
		}
	}
}
