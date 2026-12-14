using AllInOne.SkillFeatures.Grid;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

[HarmonyPatch(typeof(Player), "Update")]
public static class AOEToggleHotkeyPatch
{
	private static void Postfix(Player __instance)
	{
		if (!(Player.m_localPlayer == null) && !(__instance != Player.m_localPlayer) && !IsUIOpen(__instance) && PerkConfig.AOEToggleHotkey.Value.IsDown())
		{
			PerkConfig.AOEFeaturesEnabled = !PerkConfig.AOEFeaturesEnabled;
			PlantGrid.MultiplantDisabled = !PerkConfig.AOEFeaturesEnabled;
			string msg = (PerkConfig.AOEFeaturesEnabled ? Localization.instance.Localize("$aoe_features_enabled") : Localization.instance.Localize("$aoe_features_disabled"));
			Player.m_localPlayer.Message(MessageHud.MessageType.TopLeft, msg);
		}
	}

	private static bool IsUIOpen(Player player)
	{
		if (!player.TakeInput())
		{
			return true;
		}
		if (Hud.IsPieceSelectionVisible())
		{
			return true;
		}
		return ZCursor.IsRequested;
	}
}
