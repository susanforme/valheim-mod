using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal sealed class RiftGate : MonoBehaviour
{
	[HarmonyPatch(typeof(Door), "Interact")]
	private static class InteractPatch
	{
		private static bool Prefix(Door __instance, bool hold, ref bool __result)
		{
			RiftGate component = __instance.GetComponent<RiftGate>();
			if (!component)
			{
				return true;
			}
			if (!hold)
			{
				component.OpenMenu();
			}
			__result = !hold;
			return false;
		}
	}

	[HarmonyPatch(typeof(Door), "GetHoverText")]
	private static class HoverPatch
	{
		private static bool Prefix(Door __instance, ref string __result)
		{
			if (!__instance.GetComponent<RiftGate>())
			{
				return true;
			}
			__result = Localization.instance.Localize("⟦dr_text_222⟧");
			return false;
		}
	}

	[HarmonyPatch(typeof(Door), "UseItem")]
	private static class UseItemPatch
	{
		private static bool Prefix(Door __instance, ref bool __result)
		{
			if (!__instance.GetComponent<RiftGate>())
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	private ZNetView view;
	private float nextCheck;
	private float nextEntryCheck;
	private float nextAttempt;
	private float nextKeyWarning;
	private long warnedAt;
	private void Awake()
	{
		view = GetComponent<ZNetView>();
	}

	public static bool HasOpened(string gateId)
	{
		RiftGate riftGate = Object.FindObjectsByType<RiftGate>(FindObjectsSortMode.None).FirstOrDefault((RiftGate x) => (bool)x.view && x.view.IsValid() && RiftWire.GateIdentity(x.view.GetZDO()) == gateId);
		if (!riftGate)
		{
			return true;
		}
		Animator componentInChildren = riftGate.GetComponentInChildren<Animator>();
		if ((bool)componentInChildren && !componentInChildren.IsInTransition(0))
		{
			return componentInChildren.GetCurrentAnimatorStateInfo(0).IsTag("open");
		}
		return false;
	}

	private void Update()
	{
		if (Time.unscaledTime >= nextEntryCheck)
		{
			nextEntryCheck = Time.unscaledTime + 0.15f;
			CheckEntry();
		}
		if (Time.unscaledTime < nextCheck || !view || !view.IsValid() || !Player.m_localPlayer)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 5f;
		if (Vector3.Distance(Player.m_localPlayer.transform.position, transform.position) < 25f)
		{
			long num = view.GetZDO().GetLong("dr_guardian_at", 0L);
			if (num > RiftWire.Now && num != warnedAt)
			{
				warnedAt = num;
				RiftLocalization.Message(Player.m_localPlayer, MessageHud.MessageType.Center, "⟦dr_text_220⟧");
			}
			Plugin.Instance?.Wire.Request(new RiftRequest
			{
				Command = "gate_seen",
				GateId = RiftWire.GateIdentity(view.GetZDO())
			});
		}
	}

	internal static bool ContainsEntry(Vector3 local)
	{
		if (local.x >= -2.15f && local.x <= 2.15f && local.y >= -0.3f && local.y <= 3.2f && local.z <= -4.75f)
		{
			return local.z >= -5.95f;
		}
		return false;
	}

	private void CheckEntry()
	{
		Player localPlayer = Player.m_localPlayer;
		if (!view || !view.IsValid() || !localPlayer || localPlayer.IsDead() || localPlayer.IsTeleporting() || Plugin.Instance == null || Plugin.Instance.Client.InTrial || !ContainsEntry(transform.InverseTransformPoint(localPlayer.transform.position)))
		{
			return;
		}
		string gateId = RiftWire.GateIdentity(view.GetZDO());
		if (!HasOpened(gateId))
		{
			return;
		}
		if (!RiftAssets.HasKey(localPlayer, gateId))
		{
			if (Time.unscaledTime >= nextKeyWarning)
			{
				nextKeyWarning = Time.unscaledTime + 5f;
				RiftLocalization.Message(localPlayer, MessageHud.MessageType.Center, "⟦dr_text_221⟧");
			}
		}
		else if (!(Time.unscaledTime < nextAttempt) && PrivateArea.CheckAccess(transform.position))
		{
			nextAttempt = Time.unscaledTime + 3f;
			Plugin.Instance.Client.EnterInside(gateId);
		}
	}

	public void OpenMenu()
	{
		if ((bool)view && view.IsValid() && (bool)Player.m_localPlayer && PrivateArea.CheckAccess(transform.position))
		{
			Plugin.Instance.Client.OpenGate(RiftWire.GateIdentity(view.GetZDO()));
		}
	}
}
