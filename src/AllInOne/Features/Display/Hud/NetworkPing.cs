using HarmonyLib;
using TMPro;
using UnityEngine;

namespace AllInOne.Display;

[HarmonyPatch(typeof(Hud), "Update")]
internal static class NetworkPing
{
	private static TextMeshProUGUI label;
	private static float next;
	private static ZNet session;

	[HarmonyPostfix]
	private static void AllInOne_UpdatePing(Hud __instance)
	{
		var net = ZNet.instance;
		if (session != net) { session = net; next = 0; }
		if (Time.unscaledTime < next) return;
		next = Time.unscaledTime + 1f;
		if (!net || net.HaveStopped || !Player.m_localPlayer || net.GetPeerConnections() == 0)
		{
			if (label) label.gameObject.SetActive(false);
			return;
		}
		if (!label)
		{
			if (!__instance.m_hoverName || !__instance.m_rootObject) return;
			label = new GameObject("AllInOnePing", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
			var rect = label.rectTransform;
			rect.SetParent(__instance.m_rootObject.transform, false);
			rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
			rect.anchoredPosition = new Vector2(16, -12);
			rect.sizeDelta = new Vector2(240, 32);
			label.font = __instance.m_hoverName.font;
			label.fontSharedMaterial = __instance.m_hoverName.fontSharedMaterial;
			label.fontSize = 20;
			label.alignment = TextAlignmentOptions.TopLeft;
			label.raycastTarget = false;
		}
		net.GetNetStats(out _, out _, out int ping, out _, out _);
		label.gameObject.SetActive(true);
		label.text = Loc.T("hud.ping", ping);
	}
}
