using HarmonyLib;
using ImpactfulSkills.modules.Multiplant;

namespace ImpactfulSkills.patches;

[HarmonyPatch(typeof(Player), "Update")]
public static class AOEToggleHotkeyPatch
{
	private static void Postfix(Player __instance)
	{
		if (!(Player.m_localPlayer == null) && !(__instance != Player.m_localPlayer) && !IsUIOpen(__instance) && ValConfig.AOEToggleHotkey.Value.IsDown())
		{
			ValConfig.AOEFeaturesEnabled = !ValConfig.AOEFeaturesEnabled;
			PlantGrid.MultiplantDisabled = !ValConfig.AOEFeaturesEnabled;
			string msg = (ValConfig.AOEFeaturesEnabled ? Localization.instance.Localize("$aoe_features_enabled") : Localization.instance.Localize("$aoe_features_disabled"));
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
