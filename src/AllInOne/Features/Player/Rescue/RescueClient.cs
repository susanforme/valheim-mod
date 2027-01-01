using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using static AllInOne.NetworkProtocol;
using static AllInOne.RescueSettings;

namespace AllInOne;

internal static partial class TeamRevival
{
	private sealed class View
	{
		internal long Serial;
		internal int Seconds, Progress;
		internal int Helpers => Rescuers.Count;
		internal readonly List<long> Rescuers = new();
		internal Vector3 Position;
		internal string Name;
		internal float PulseUntil;
		internal RescueMarker Marker;
		internal float Seen;
		internal ZDOID Character;
	}

	private static readonly Dictionary<long, View> Views = new();
	private static Player owner, nearby;
	private static bool synced, pending, downed, dying, released, hurry, warned;
	private static long holding, holdSerial, mySerial, fallAttempt;
	private static float nextSend, waitSince, protectedUntil, interruptUntil;
	private static string pose;

	internal static bool Held(Character p) => (pending || downed) && p && p == owner;
	internal static bool IsDown(Player player)
	{
		if (Down.Count == 0 && Views.Count == 0) return false;
		if (!player || !player.m_nview || !player.m_nview.IsValid()) return false;
		long id = player.GetPlayerID();
		return Down.ContainsKey(id) || Views.TryGetValue(id, out var view) &&
			view.Character == player.GetZDOID() && Time.unscaledTime - view.Seen < 2;
	}
	private static bool Busy => pending || downed || holding != 0;
	private static bool Pressed => ZInput.GetButton("Use") || ZInput.GetButton("JoyUse");
	private static bool InputAllowed => !Game.IsPaused() && !Menu.IsActive() && !TextInput.IsVisible() &&
		!Console.IsVisible() && !Minimap.IsOpen() && !StoreGui.IsVisible() && !InventoryGui.IsVisible() && !GameplayWindows.AnyOpen &&
		(!Chat.instance || !Chat.instance.HasFocus()) && !ZInput.VirtualKeyboardOpen && !ZCursor.IsRequested;

	private static bool InTrial()
	{
		if (!BepInEx.Bootstrap.Chainloader.PluginInfos.TryGetValue("ketanol.dreadrifts", out var plugin) ||
			!plugin.Instance) return false;
		var client = AccessTools.Field(plugin.Instance.GetType(), "Client")?.GetValue(plugin.Instance);
		return client != null && AccessTools.Property(client.GetType(), "InTrial")?.GetValue(client) is true;
	}

	private static void ResetClient()
	{
		SetPose(null);
		ResetFeedback();
		owner = nearby = null;
		synced = pending = downed = dying = released = hurry = warned = false;
		holding = holdSerial = mySerial = 0;
		nextSend = waitSince = protectedUntil = interruptUntil = 0;
		reserved = false;
		foreach (var view in Views.Values) view.Marker?.Dispose();
		Views.Clear();
		RescueMotion.Reset();
	}

	private static void SetPose(string value)
	{
		if (pose == value) return;
		if (owner && owner.m_nview && owner.m_nview.IsValid() && owner.m_nview.IsOwner() && owner.m_zanim)
		{
			if (pose == "crouching") owner.SetCrouch(false);
			else if (pose != null) owner.m_zanim.SetBool(pose, false);
			if (value != null) owner.m_zanim.SetBool(value, true);
		}
		pose = value;
	}

	private static void Apply(ZDOID character, long id, RescuePhase phase, long serial, int remaining, Vector3 position, int progress, List<long> helpers)
	{
		var p = Player.m_localPlayer;
		if (!p || !p.m_nview || !p.m_nview.IsValid() || p.IsDead()) return;
		bool mine = p.GetPlayerID() == id;
		if (mine && (p.GetZDOID() != character || owner != p || dying)) return;
		if (!mine && (p.IsPVPEnabled() || !WorldAccess.Within(p.transform.position, position, AllyRange.Value)))
		{
			Forget(id);
			return;
		}
		if (phase == RescuePhase.Call)
		{
			// Only the server echo plays the horn, including for a hosting caller.
			// A teammate entering range can receive Call before the next Down snapshot.
			Views.TryGetValue(id, out var caller);
			if (mine && (!downed || serial != mySerial) ||
				caller != null && (caller.Serial != serial || caller.Character != character)) return;
			PlayCall(p, id);
			if (mine) return;
			if (caller != null) caller.PulseUntil = Time.unscaledTime + 2.4f;
			p.Message(MessageHud.MessageType.Center, Loc.T("rescue.help", caller?.Name ?? DisplayName(character, id),
				Mathf.RoundToInt(Vector3.Distance(p.transform.position, position))));
			return;
		}
		if (phase == RescuePhase.Down)
		{
			if (!Views.TryGetValue(id, out var v)) Views[id] = v = new View();
			if (v.Serial != serial || v.Character != character || string.IsNullOrEmpty(v.Name))
			{
				v.Name = DisplayName(character, id);
				v.PulseUntil = 0;
				v.Rescuers.Clear();
			}
			v.Serial = serial;
			v.Rescuers.Clear();
			v.Rescuers.AddRange(helpers);
			v.Position = position;
			v.Seconds = (remaining + 999) / 1000;
			v.Progress = progress;
			v.Character = character;
			v.Seen = Time.unscaledTime;
		}
		else
		{
			Views.TryGetValue(id, out var prior);
			if (prior != null && serial != 0 && (prior.Serial != serial || prior.Character != character)) return;
			Forget(id);
			if (phase == RescuePhase.Revived && prior != null && prior.Serial == serial &&
				(mine || prior.Rescuers.Contains(p.GetPlayerID())))
			{
				RescueMarker.CompleteCenter(prior);
				PlayCompletion();
			}
		}
		if (!mine) return;
		synced = true;
		switch (phase)
		{
			case RescuePhase.Down:
				woundedUntil = 0;
				pending = false;
				mySerial = serial;
				if (downed) break;
				downed = true;
				released = hurry = false;
				nextSend = 0;
				// A reconnect loads non-positive saved health at full health. Restore the held
				// lethal hit directly without triggering a second equipment death-prevention roll.
				Zero(p);
				p.StopDoodadControl();
				p.AttachStop();
				p.m_currentAttack?.Stop();
				p.m_autoRun = false;
				p.SetCrouch(false);
				if (InventoryGui.IsVisible()) InventoryGui.instance.Hide();
				if (!RescueMotion.Supported(p)) SetPose("attach_bed");
				break;
			case RescuePhase.Revived:
				if (!downed || serial != mySerial) break;
				downed = pending = false;
				SetPose(null);
				p.SetHealth(Mathf.Max(1, p.GetMaxHealth() * ReviveHealthPercent.Value / 100f));
				p.m_stamina = p.GetMaxStamina() * ReviveStaminaPercent.Value / 100f;
				protectedUntil = Time.unscaledTime + ReviveProtectionSeconds.Value;
				goto case RescuePhase.Wounded;
			case RescuePhase.Wounded:
				woundedUntil = Time.unscaledTime + remaining * .001f;
				if (remaining > 0) p.Message(MessageHud.MessageType.Center, Loc.T("rescue.wound", (remaining + 999) / 1000));
				break;
			case RescuePhase.Clear:
				woundedUntil = 0;
				break;
			case RescuePhase.Dead:
				Die(p);
				break;
		}
	}

	private static void Zero(Player p)
	{
		p.m_lastHit ??= new HitData();
		p.m_lastHealth = 0;
		p.m_nview.GetZDO().Set(ZDOVars.s_health, 0f);
	}

	private static void Die(Player p)
	{
		StopRescueLoop();
		SetPose(null);
		downed = pending = false;
		dying = true;
		Zero(p);
		// Character.CheckDeath will run the normal player death path on the next physics tick.
	}

	private static void ClientTick()
	{
		var p = Player.m_localPlayer;
		if (!p || !p.m_nview || !p.m_nview.IsValid() || p.m_isLoading || p.GetPlayerID() == 0 || p.IsDead())
		{
			StopRescueLoop();
			return;
		}
		float now = Time.unscaledTime;
		if (owner != p)
		{
			ResetClient();
			owner = p;
			waitSince = now;
		}
		UpdateRescueLoop(p, now);
		if (dying) return;
		if (pending || !synced)
		{
			if (now >= nextSend)
			{
				nextSend = now + .35f;
				if (pending) Send(RescueAction.Fall, serial: fallAttempt);
				else Send(RescueAction.Sync);
			}
			if ((pending || !synced) && now - waitSince > 8)
			{
				if (!warned) p.Message(MessageHud.MessageType.Center, Loc.T("rescue.fail"));
				warned = true;
				if (pending) Die(p);
			}
			return;
		}
		if (downed)
		{
			if (!Views.TryGetValue(p.GetPlayerID(), out var self) || now - self.Seen > 8)
			{
				p.Message(MessageHud.MessageType.Center, Loc.T("rescue.fail"));
				Die(p);
				return;
			}
			if (!Pressed) released = true;
			bool fast = self.Helpers == 0 && released && Pressed && InputAllowed;
			if (fast != hurry || fast && now >= nextSend)
			{
				hurry = fast;
				nextSend = now + .15f;
				Send(fast ? RescueAction.Hurry : RescueAction.Release, p.GetPlayerID(), mySerial);
			}
			if (InputAllowed && ZInput.GetKeyDown(CallForHelpKey.Value, false))
				Send(RescueAction.Call, p.GetPlayerID(), mySerial);
		}
	}

	// Run after vanilla picks the hover object and before it dispatches Use.
	[HarmonyPostfix, HarmonyPriority(Priority.Last), HarmonyPatch(typeof(Player), "UpdateHover")]
	private static void AllInOne_RescueFocus(Player __instance)
	{
		var p = __instance;
		if (p != owner || p != Player.m_localPlayer || !p || !p.m_nview.IsValid()) return;
		nearby = null;
		if (Views.Count == 0 && !reserved && holding == 0 && !Held(p)) return;
		float now = Time.unscaledTime;
		bool pressed = Pressed;
		if (!pressed) reserved = false;
		if (!pending && !downed && !dying && synced && Settings.Ready && Views.Count != 0 &&
			TeamRescue.Value && !p.IsDead() && !p.IsPVPEnabled() && InputAllowed && !Hud.InRadial() &&
			!p.IsTeleporting() && !p.InAttack() && !p.InDodge() && !p.IsAttached() && !p.InPlaceMode() &&
			!p.IsBlocking() && !p.IsDrawingBow() && !p.InCutscene() && p.GetDoodadController() == null)
			nearby = AimAtAlly(p, now);
		if (nearby && pressed) reserved = true;
		if (nearby || reserved || Held(p))
		{
			p.m_hovering = null;
			p.m_hoveringCreature = null;
		}
		long target = nearby && pressed && now >= interruptUntil ? nearby.GetPlayerID() : 0;
		if (holding != 0 && (holding != target || !Views.TryGetValue(holding, out var active) ||
			holdSerial != active.Serial)) StopHelping();
		if (target == 0) return;
		if (holding == 0)
		{
			holding = target;
			holdSerial = Views[target].Serial;
			// Some character replacements only provide the standard crouch animation.
			bool fallback = !RescueMotion.Supported(p);
			bool kneel = fallback && System.Array.Exists(p.m_animator.parameters, parameter =>
				parameter.type == AnimatorControllerParameterType.Bool && parameter.name == "emote_kneel");
			if (kneel) SetPose("emote_kneel");
			else if (fallback && !p.m_crouchToggled)
			{
				p.SetCrouch(true);
				pose = "crouching";
			}
			nextSend = 0;
		}
		if (now < nextSend) return;
		nextSend = now + .15f;
		Send(RescueAction.Hold, holding, holdSerial);
	}

	private static void StopHelping()
	{
		if (holding == 0) return;
		if (!downed) StopRescueLoop();
		Send(RescueAction.Stop, holding, holdSerial);
		holding = 0;
		SetPose(null);
	}
}
