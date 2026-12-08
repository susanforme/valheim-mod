using System;
using HarmonyLib;

namespace ValheimCN;

internal static class MarsarahUI
{
	[HarmonyPatch(typeof(Hud), "Awake")]
	internal static class HudAwakePatch
	{
		private static void Postfix()
		{
			_currentTip = null;
		}
	}

	[HarmonyPatch(typeof(Hud), "UpdateBlackScreen")]
	internal static class HudLoadingTipPatch
	{
		private static void Postfix(Hud __instance)
		{
			try
			{
				if (__instance == null || __instance.m_loadingTip == null || ValheimCNPlugin.CfgLoadingTips == null || !ValheimCNPlugin.CfgLoadingTips.Value || !LocEngine.ShouldTranslate() || !LocEngine.IsPluginLoaded("Marsarah.MarsarahUI"))
				{
					return;
				}
				ModDictionary modDictionary = LocEngine.Get("Marsarah.MarsarahUI");
				if ((modDictionary != null && !modDictionary.Active) || modDictionary == null || modDictionary.LoadingTips.Count == 0)
				{
					return;
				}
				if (string.IsNullOrEmpty(_currentTip))
				{
					lock (Rng)
					{
						_currentTip = modDictionary.GetLoadingTip(Rng);
					}
				}
				if (!string.IsNullOrEmpty(_currentTip))
				{
					__instance.m_loadingTip.text = _currentTip;
				}
			}
			catch (Exception)
			{
			}
		}
	}

	internal const string Guid = "Marsarah.MarsarahUI";

	private static string _currentTip;

	private static readonly Random Rng = new Random();
}
