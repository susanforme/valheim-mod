// Adapted from SpikeHimself/XPortal 1.2.26.
using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.PortalList;

// Leave ZDOMan's native connection restoration intact. Once all ZDOs are available the
// directory restores one-way links by their previous IDs and keeps duplicate labels separate.
[HarmonyPatch(typeof(Game), "ConnectPortals")]
internal static class SkipTagPairing
{
	private static bool Prefix() => !PortalListModule.Enabled;
}

[HarmonyPatch(typeof(Game), "ConnectPortalsCoroutine")]
internal static class SkipTagPairingCoroutine
{
	private static bool Prefix(ref IEnumerator __result)
	{
		if (!PortalListModule.Enabled) return true;
		__result = Empty();
		return false;
	}

	private static IEnumerator Empty() { yield break; }
}

[HarmonyPatch(typeof(WearNTear), "OnPlaced")]
internal static class ConnectNewPortal
{
	private static bool Prepare() => !Settings.Dedicated;

	private static void Postfix(WearNTear __instance)
	{
		if (!Settings.Dedicated && PortalListModule.Enabled && __instance.TryGetComponent(out TeleportWorld _) &&
			__instance.TryGetComponent(out ZNetView view) && view.IsValid())
			PortalDirectory.Placed(view.GetZDO());
	}
}

[HarmonyPatch(typeof(TeleportWorld), "GetHoverText")]
internal static class DescribePortal
{
	private static bool Prepare() => !Settings.Dedicated;

	private static bool Prefix(ZNetView ___m_nview, ref string __result)
	{
		if (Settings.Dedicated || !PortalListModule.Enabled || !___m_nview || !___m_nview.IsValid()) return true;
		if (!PortalDirectory.Find(___m_nview.GetZDO().m_uid, out var portal))
		{
			PortalDirectory.Refresh();
			return true;
		}
		var text = PortalText.Current;
		var target = PortalDirectory.Find(portal.Target, out var entry) ? entry.Label : text.None;
		string key = Localization.instance.Localize("[<color=yellow><b>$KEY_Use</b></color>]");
		__result = $"{text.Name}: {portal.FriendlyName}\n{text.Target}: {target}\n{key} {text.Configure}";
		return false;
	}
}

[HarmonyPatch(typeof(TextInput), "RequestText")]
internal static class ConfigurePortal
{
	private static bool Prepare() => !Settings.Dedicated;

	private static bool Prefix(TextReceiver __0)
	{
		if (Settings.Dedicated || !(__0 is TeleportWorld portal)) return true;
		if (!Settings.Ready) return false;
		if (!PortalListModule.Enabled) return true;
		if (!PortalMap.Active && portal.TryGetComponent(out ZNetView view) && view.IsValid())
			PortalDialog.Open(view.GetZDO().m_uid);
		return false;
	}
}

[HarmonyPatch(typeof(Menu), "Show")]
internal static class ClosePortalBeforeMenu
{
	private static bool Prepare() => !Settings.Dedicated;

	private static bool Prefix() => !PortalDialog.IsOpen && Time.frameCount != PortalDialog.ClosedFrame;
}

// Other gameplay shortcuts (including those in third-party mods) must not consume
// text while the player edits a portal's name.
[HarmonyPatch(typeof(TextInput), "IsVisible")]
internal static class PortalInputActive
{
	private static bool Prepare() => !Settings.Dedicated;

	private static void Postfix(ref bool __result)
	{
		if (PortalDialog.IsOpen) __result = true;
	}
}
