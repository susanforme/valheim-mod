using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static AllInOne.NetworkProtocol;
using static AllInOne.RescueSettings;

namespace AllInOne;

internal static partial class TeamRevival
{
	private sealed class Connection { internal long NextQuery = 0, LastFall; }

	private readonly struct Actor
	{
		internal readonly ZNetPeer Peer;
		internal readonly long Id;
		internal readonly ZDOID Character;
		internal readonly Vector3 Position;
		internal readonly float Health;
		internal readonly bool Pvp, Dead;

		internal Actor(ZNetPeer peer, long id, Vector3 position, ZDO zdo)
		{
			Peer = peer;
			Id = id;
			Character = zdo.m_uid;
			Position = position;
			Health = zdo.GetFloat(ZDOVars.s_health, 1);
			Pvp = zdo.GetBool(ZDOVars.s_pvp);
			Dead = zdo.GetBool(ZDOVars.s_dead);
		}

		internal bool CanHelp => !Dead && !Pvp && Health > 0 && !Down.ContainsKey(Id);
	}

	private sealed class Fall
	{
		internal long Serial, NextCall, AloneSince;
		internal ZDOID Character;
		internal RescueTimer Timer;

		internal void Bind(ZDOID character)
		{
			if (Character == character) return;
			Character = character;
			Serial = ++sequence;
			AloneSince = 0;
			Timer.Clear();
		}
	}

	private static readonly Dictionary<long, Fall> Down = new();
	private static readonly Dictionary<long, long> Wounds = new();
	private static readonly Dictionary<long, Actor> Online = new();
	private static readonly List<long> Keys = new();
	private static string ledger;
	private static bool deadlineChanged;
	private static long nextTick, nextSave, sequence;

	private static bool Resolve(ZNetPeer peer, out Actor actor)
	{
		actor = default;
		if (peer == null)
		{
			if (Settings.Dedicated) return false;
			var p = Player.m_localPlayer;
			if (!p || !p.m_nview || !p.m_nview.IsValid() || !p.m_nview.IsOwner()) return false;
			actor = new Actor(null, p.GetPlayerID(), p.transform.position, p.m_nview.GetZDO());
		}
		else
		{
			if (!WorldAccess.RescueCharacter(peer, out long id, out var position, out var character)) return false;
			actor = new Actor(peer, id, position, character);
		}
		return actor.Id != 0;
	}

	private static void RefreshActors()
	{
		Online.Clear();
		if (Resolve(null, out var host)) Online[host.Id] = host;
		foreach (var peer in ZNet.instance.GetPeers())
			if (Resolve(peer, out var actor)) Online[actor.Id] = actor;
	}

	// Rescue visibility does not depend on (or change) the vanilla shared position flag.
	private static bool VisibleTo(Actor target, Actor viewer) =>
		target.Id == viewer.Id || !viewer.Dead && !viewer.Pvp && !target.Pvp &&
		WorldAccess.Within(viewer.Position, target.Position, AllyRange.Value);

	private static bool HasAlly(Actor target)
	{
		foreach (var other in Online.Values)
			if (other.Id != target.Id && other.CanHelp && VisibleTo(target, other)) return true;
		return false;
	}

	private static void Request(ZNetPeer peer, ZDOID character, RescueAction action, long id, long serial)
	{
		if (!Resolve(peer, out var actor) || actor.Character != character) return;
		long now = Now;
		LoadLedger(now);
		if (action == RescueAction.Died)
		{
			if (actor.Dead && (Down.Remove(actor.Id) | Wounds.Remove(actor.Id))) SaveLedger();
			return;
		}
		if (actor.Dead) return;
		if (action is RescueAction.Sync or RescueAction.Fall)
		{
			if (Down.TryGetValue(actor.Id, out var current))
			{
				deadlineChanged |= current.Timer.Advance(now, BleedoutMultiplier.Value, RescueContributionPercent.Value);
				current.Bind(actor.Character);
				Show(actor, current, now);
				return;
			}
			bool wounded = Wounds.TryGetValue(actor.Id, out long until) && until > now;
			if (action == RescueAction.Sync)
			{
				Publish(actor, wounded ? RescuePhase.Wounded : RescuePhase.Clear, 0, wounded ? (int)(until - now) : 0);
				return;
			}
			// An intent can arrive before its character ZDO. The owner retries until zero is observable.
			if (actor.Health != 0) return;
			// A retry can also arrive after revival but before the owner's health update.
			// Only consume the attempt once the lethal hit is visible to the server.
			if (peer != null)
			{
				var connection = Channel[peer.m_rpc];
				if (serial <= connection.LastFall) return;
				connection.LastFall = serial;
			}
			RefreshActors();
			if (!TeamRescue.Value || actor.Pvp || wounded || !HasAlly(actor))
			{
				Publish(actor, RescuePhase.Dead, 0);
				return;
			}
			var fall = new Fall { Timer = new RescueTimer(now, now + BleedoutSeconds.Value * 1000L) };
			fall.Bind(actor.Character);
			Down.Add(actor.Id, fall);
			SaveLedger();
			Show(actor, fall, now);
			return;
		}

		if (!TeamRescue.Value || !Down.TryGetValue(id, out var f) || serial != f.Serial) return;
		var timer = f.Timer;
		deadlineChanged |= timer.Advance(now, BleedoutMultiplier.Value, RescueContributionPercent.Value);
		if (timer.Deadline <= now) return;
		if (id == actor.Id)
		{
			if (action is RescueAction.Hurry or RescueAction.Release) timer.Hurry(now, action == RescueAction.Hurry);
			if (action == RescueAction.Call && now >= f.NextCall && !actor.Pvp && actor.Character == f.Character)
			{
				f.NextCall = now + 5000;
				// Use current positions and PvP flags even between progress broadcasts.
				RefreshActors();
				Publish(actor, RescuePhase.Call, serial, broadcast: true);
			}
			return;
		}
		if (action == RescueAction.Stop) timer.Stop(actor.Id);
		if (action != RescueAction.Hold || !actor.CanHelp || !Online.TryGetValue(id, out var victim) ||
			victim.Character != f.Character || victim.Health != 0 || victim.Dead || victim.Pvp ||
			!Reachable(actor.Position, victim.Position)) return;
		foreach (var other in Down.Values)
		{
			if (other == f || other.Timer.Helpers.Count == 0) continue;
			deadlineChanged |= other.Timer.Advance(now, BleedoutMultiplier.Value, RescueContributionPercent.Value);
			other.Timer.Stop(actor.Id);
		}
		timer.Pulse(actor.Id, actor.Character, actor.Health, now);
	}

	private static void Show(Actor actor, Fall f, long now)
	{
		var t = f.Timer;
		int progress = (int)Math.Min(100, t.Work / (10 * RescueSeconds.Value));
		Publish(actor, RescuePhase.Down, f.Serial, (int)Math.Max(0, t.Deadline - now), progress, true);
	}

	private static void ServerTick()
	{
		long now = Now;
		if (now < nextTick || Down.Count == 0 && Wounds.Count == 0) return;
		nextTick = now + 150;
		RefreshActors();
		Keys.Clear();
		foreach (var pair in Wounds)
			if (now >= pair.Value || Online.TryGetValue(pair.Key, out var p) && p.Dead) Keys.Add(pair.Key);
		bool changed = Keys.Count != 0;
		foreach (long id in Keys) Wounds.Remove(id);
		Keys.Clear();
		Keys.AddRange(Down.Keys);
		foreach (long id in Keys)
		{
			var f = Down[id];
			var t = f.Timer;
			deadlineChanged |= t.Advance(now, BleedoutMultiplier.Value, RescueContributionPercent.Value);
			if (!Online.TryGetValue(id, out var target))
			{
				t.Clear();
				continue;
			}
			if (target.Dead)
			{
				Down.Remove(id);
				changed = true;
				continue;
			}
			f.Bind(target.Character);
			if (HasAlly(target)) f.AloneSince = 0;
			else if (f.AloneSince == 0) f.AloneSince = now;
			if (!TeamRescue.Value || target.Pvp || now >= t.Deadline || f.AloneSince != 0 && now - f.AloneSince >= 1500)
			{
				if (t.Deadline > now) { t.Deadline = now; changed = true; }
				// Retain the death until observed. Disconnecting before delivery cannot cancel it.
				Publish(target, RescuePhase.Dead, f.Serial, broadcast: true);
				continue;
			}
			for (int i = t.Helpers.Count - 1; i >= 0; --i)
			{
				var hold = t.Helpers[i];
				if (!Online.TryGetValue(hold.Player, out var helper) || !helper.CanHelp ||
					helper.Character != hold.Character || !Reachable(helper.Position, target.Position) ||
					InterruptOnDamage.Value && helper.Health < hold.Health) t.Stop(hold.Player);
				else hold.Health = helper.Health;
			}
			if (!t.Finished(now, RescueSeconds.Value))
			{
				Show(target, f, now);
				continue;
			}
			Down.Remove(id);
			int duration = WoundedSeconds.Value * 1000;
			Wounds[id] = now + duration;
			changed = true;
			Publish(target, RescuePhase.Revived, f.Serial, duration, broadcast: true);
		}
		if (changed || deadlineChanged && now >= nextSave) SaveLedger();
	}

	// A character is a new network object after reconnecting. Persist by world and player,
	// never by transport ID. Positive deadlines mean downed, negative ones mean wounded.
	private static void LoadLedger(long now)
	{
		if (ledger != null) return;
		ledger = Path.Combine(Utils.GetSaveDataPath(FileHelpers.FileSource.Local),
			SaveKeys.RescueLedger + ZNet.instance.GetWorldUID());
		sequence = now;
		try
		{
			if (!File.Exists(ledger)) return;
			foreach (string line in File.ReadAllLines(ledger))
			{
				var parts = line.Split(' ');
				if (parts.Length != 2 || !long.TryParse(parts[0], out long id) || !long.TryParse(parts[1], out long end)) continue;
				if (end > 0) Down[id] = new Fall { Timer = new RescueTimer(now, end) };
				else if (-end > now) Wounds[id] = -end;
			}
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogError("Cannot read rescue state: " + ex.Message); }
	}

	private static void SaveLedger()
	{
		nextSave = Now + 2000;
		try
		{
			var lines = new List<string>();
			foreach (var pair in Down) lines.Add(pair.Key + " " + pair.Value.Timer.Deadline);
			foreach (var pair in Wounds) lines.Add(pair.Key + " " + -pair.Value);
			File.WriteAllLines(ledger + ".tmp", lines);
			if (File.Exists(ledger)) File.Replace(ledger + ".tmp", ledger, null);
			else File.Move(ledger + ".tmp", ledger);
			deadlineChanged = false;
		}
		catch (Exception ex) { AllInOnePlugin.Log.LogError("Cannot save rescue state: " + ex.Message); }
	}

	private static void ResetServer()
	{
		if (ledger != null && Down.Count > 0) SaveLedger();
		ledger = null;
		deadlineChanged = false;
		nextTick = nextSave = 0;
		Online.Clear();
		Down.Clear();
		Wounds.Clear();
		Keys.Clear();
	}
}
