using EpicLoot.Compendium;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(TextsDialog), "UpdateTextsList")]
internal static class TextsDialog_UpdateTextsList_Patch
{
	private static void Postfix(TextsDialog __instance)
	{
		if ((bool)Player.m_localPlayer && __instance.TryGetComponent<MagicPages>(out var component) && component.IsReady)
		{
			int num = ((!EpicLoot.HasAuga) ? 2 : 0);
			__instance.m_texts.Insert(num, component.MagicEffectsPage);
			__instance.m_texts.Insert(num + 1, component.ExplainPage);
			__instance.m_texts.Insert(num + 2, component.TreasureBountyPage);
			__instance.m_texts.Insert(num + 3, component.SetInfos);
			__instance.m_texts.Insert(num + 4, component.ShardStonePage);
		}
	}
}
