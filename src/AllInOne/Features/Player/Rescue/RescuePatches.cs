using HarmonyLib;
using UnityEngine;
using static AllInOne.NetworkProtocol;
using static AllInOne.RescueSettings;

namespace AllInOne;

[HarmonyPatch]
internal static partial class TeamRevival
{
	private static bool Excluded(HitData hit) => hit == null || hit.m_hitType is
		HitData.HitType.PlayerHit or HitData.HitType.Drowning or HitData.HitType.EdgeOfWorld or
		HitData.HitType.Self or HitData.HitType.AshlandsOcean or HitData.HitType.Incinerator or
		HitData.HitType.AshlandsLava;

	// Equipment such as Undying has already handled SetHealth. Hold the original
	// lethal hit before CheckDeath sets m_isDead or the equipment slots stage a grave.
	[HarmonyPrefix, HarmonyPriority(900), HarmonyPatch(typeof(Character), "CheckDeath")]
	private static bool AllInOne_CheckRescue(Character __instance)
	{
		if (__instance is not Player p || p != Player.m_localPlayer || p.IsDead()) return true;
		if (Held(p)) return false;
		if (p.GetHealth() > 0 || dying || !Settings.Ready || !TeamRescue.Value ||
			!PeerSession.Current || p.IsTeleporting() || p.InCutscene() || p.IsPVPEnabled() ||
			p.InLava() || Excluded(p.m_lastHit) || InTrial() ||
			ZNet.instance.IsServer() && ZNet.instance.GetPeers().Count == 0) return true;
		StopHelping();
		owner = p;
		++fallAttempt;
		pending = true;
		waitSince = Time.unscaledTime;
		nextSend = 0;
		return false;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Player), "OnDeath")]
	private static void AllInOne_EndRescue(Player __instance)
	{
		if (__instance != owner || !__instance.IsDead()) return;
		Send(RescueAction.Died, __instance.GetPlayerID(), mySerial);
		ResetClient();
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Character), "SetHealth")]
	private static bool AllInOne_BlockRecovery(Character __instance) => !Held(__instance) && !(dying && __instance == owner);

	[HarmonyPrefix, HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static bool AllInOne_BlockIncoming(Character __instance, HitData hit) =>
		__instance != owner || !owner || !Held(owner) && (Time.unscaledTime >= protectedUntil || Excluded(hit));

	[HarmonyPrefix, HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static bool AllInOne_ProtectRescue(Character __instance, HitData hit, out float __state)
	{
		__state = holding != 0 && __instance == owner && InterruptOnDamage.Value && hit?.HaveAttacker() == true
			? __instance.GetHealth() : 0f;
		return AllInOne_BlockIncoming(__instance, hit);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static void AllInOne_InterruptRescue(Character __instance, float __state)
	{
		// A blocked attack or a cancelled damage prefix still runs Harmony postfixes.
		if (__state <= 0 || holding == 0 || __instance != owner || __instance.GetHealth() >= __state) return;
		StopHelping();
		interruptUntil = Time.unscaledTime + .4f;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "TakeInput")]
	private static bool AllInOne_RestrictActions(Player __instance) => __instance != owner || !Busy;

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "Interact")]
	private static bool AllInOne_ReserveInteraction(Player __instance) =>
		__instance != owner || !Busy && !reserved && !nearby;

	[HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "UseItem")]
	private static bool AllInOne_BlockItems(Humanoid __instance) => !Held(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(Humanoid), "StartAttack")]
	private static bool AllInOne_BlockAttacks(Humanoid __instance) => !Held(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "TeleportTo")]
	private static bool AllInOne_BlockTeleport(Player __instance) => !Held(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "AttachStart")]
	private static bool AllInOne_BlockAttachment(Player __instance) => !Held(__instance);

	[HarmonyPrefix, HarmonyPatch(typeof(InventoryGui), "Show")]
	private static bool AllInOne_BlockInventory() => !Held(Player.m_localPlayer);

	[HarmonyPrefix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Player), "SetControls")]
	private static void AllInOne_RescueControls(Player __instance, ref Vector3 movedir, ref bool attack,
		ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block,
		ref bool blockHold, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun, ref bool dodge)
	{
		if (!Busy || __instance != owner) return;
		if (holding != 0)
		{
			if (attack || secondaryAttack || dodge || jump || block || crouch)
			{
				StopHelping();
				interruptUntil = Time.unscaledTime + .4f;
			}
			return;
		}
		attack = attackHold = secondaryAttack = secondaryAttackHold = block = blockHold = false;
		jump = crouch = run = autoRun = dodge = false;
		__instance.m_autoRun = false;
		__instance.m_walk = false;
		if (!downed || !InputAllowed || __instance.IsSwimming() || CrawlSpeed.Value <= 0) movedir = Vector3.zero;
	}

	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Player), "GetJogSpeedFactor")]
	private static void AllInOne_Crawl(Player __instance, ref float __result)
	{
		if (Held(__instance)) __result = CrawlSpeed.Value / Mathf.Max(.1f, __instance.m_speed);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(Hud), "UpdateCrosshair")]
	private static void AllInOne_RescuePrompt(Hud __instance, Player player)
	{
		if (!owner || player != owner || !__instance.m_hoverName || dying) return;
		if (pending) { __instance.m_hoverName.text = Loc.T("rescue.wait"); return; }
		if (!downed && !nearby) return;
		var ally = downed ? player : nearby;
		if (!Views.TryGetValue(ally.GetPlayerID(), out var view)) return;
		if (view == ActiveRescue(player.GetPlayerID(), Time.unscaledTime))
		{
			// The centered meter owns the prompt while a rescue is in progress.
			__instance.m_hoverName.text = string.Empty;
			return;
		}
		if (__instance.m_crosshair) __instance.m_crosshair.color = Color.yellow;
		string key = ZInput.instance.GetBoundKeyString(ZInput.IsGamepadActive() ? "JoyUse" : "Use");
		if (!downed)
			__instance.m_hoverName.text = Loc.T("rescue.other", view.Name, view.Seconds) + "\n" + Loc.T("rescue.hold", key);
		else if (view.Helpers != 0)
			__instance.m_hoverName.text = Loc.T("rescue.paused", CallForHelpKey.Value);
		else
			__instance.m_hoverName.text = Loc.T("rescue.down", view.Seconds, key, BleedoutMultiplier.Value, CallForHelpKey.Value);
	}
}

[HarmonyPatch]
internal static class RescueEnemies
{
	// Runs on the AI owner, including on a dedicated server.
	[HarmonyPostfix, HarmonyPatch(typeof(BaseAI), "IsEnemy", typeof(Character), typeof(Character))]
	private static void AllInOne_IgnoreDowned(Character __0, Character __1, ref bool __result)
	{
		if (__result && __0 is not Player && __1 is Player p && TeamRevival.IsDown(p)) __result = false;
	}
}
