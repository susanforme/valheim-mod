using System.Collections.Generic;
using UnityEngine;
using static AllInOne.RescueSettings;

namespace AllInOne;

internal static partial class TeamRevival
{
	private static bool reserved;
	private static readonly List<long> Expired = new();

	private static string DisplayName(ZDOID character, long id)
	{
		var p = Player.GetPlayer(id);
		string name = null;
		if (p && p.m_nview && p.m_nview.IsValid() && p.GetZDOID() == character)
			name = p.GetHoverName();
		else
			foreach (var info in ZNet.instance.GetPlayerList())
				if (info.m_characterID == character && !string.IsNullOrEmpty(info.m_name))
				{
					name = CensorShittyWords.FilterUGC(info.m_name, UGCType.CharacterName, character.UserID);
					break;
				}
		if (string.IsNullOrEmpty(name)) return Loc.T("rescue.ally");
		return name.Replace("<", "").Replace(">", "").Replace("\n", " ").Replace("\r", " ");
	}

	private static void Forget(long id)
	{
		StopFeedbackFor(id);
		if (!Views.TryGetValue(id, out var view)) return;
		view.Marker?.Dispose();
		Views.Remove(id);
	}

	// Use the same ray as Player.FindHoverObject. The vanilla upright capsule does
	// not cover a prone body, so test the horizontal silhouette instead.
	private static Player AimAtAlly(Player p, float now)
	{
		if (!GameCamera.instance) return null;
		var camera = GameCamera.instance.transform;
		var origin = camera.position;
		var direction = camera.forward;
		float nearest = float.PositiveInfinity;
		Player selected = null;
		foreach (var pair in Views)
		{
			var view = pair.Value;
			if (now - view.Seen > 1.5f) continue;
			var ally = Player.GetPlayer(pair.Key);
			if (!ally || ally == p || !ally.m_nview || !ally.m_nview.IsValid() || ally.GetZDOID() != view.Character ||
				ally.IsDead() || ally.IsPVPEnabled() || !Reachable(p.transform.position, ally.transform.position)) continue;

			var center = ally.transform.position + Vector3.up * .33f;
			var along = Vector3.ProjectOnPlane(ally.transform.forward, RescueMotion.Up(ally)).normalized;
			for (int i = -2; i <= 2; i++)
			{
				var delta = center + along * (i * .34f) - origin;
				float depth = Vector3.Dot(delta, direction);
				float miss = (delta - direction * depth).sqrMagnitude;
				if (!RescueAim.Hit(depth, miss, nearest)) continue;
				var point = origin + direction * Mathf.Max(0, depth - .15f);
				if (Physics.Linecast(origin, point, Obstacles, QueryTriggerInteraction.Ignore)) continue;
				nearest = depth;
				selected = ally;
			}
		}
		return selected;
	}

	internal static void LateTick()
	{
		if (Views.Count == 0 && !RescueMotion.Active)
		{
			RescueMarker.HideCenter();
			return;
		}
		if (!Settings.Ready || !PeerSession.Current || !owner || owner != Player.m_localPlayer ||
			!owner.m_nview || !owner.m_nview.IsValid() || owner.IsDead())
		{
			ResetClient();
			return;
		}
		var hud = Hud.instance;
		var cam = Utils.GetMainCamera();
		float now = Time.unscaledTime;
		long me = owner.GetPlayerID();
		RescueMarker.BeginFrame();
		var active = ActiveRescue(me, now);
		RescueMarker.DrawCenter(hud, active);
		foreach (var pair in Views)
		{
			var v = pair.Value;
			bool mine = me == pair.Key;
			if (!mine && (now - v.Seen > 1.5f || !TeamRescue.Value || owner.IsPVPEnabled() ||
				!WorldAccess.Within(owner.transform.position, v.Position, AllyRange.Value)))
			{
				Expired.Add(pair.Key);
				continue;
			}
			var ally = mine ? owner : Player.GetPlayer(pair.Key);
			bool loaded = ally && ally.m_nview && ally.m_nview.IsValid() && ally.GetZDOID() == v.Character;
			Vector3 at = loaded ? ally.transform.position : v.Position;
			if (loaded) RescueMotion.Show(ally, true, at);
			foreach (long helper in v.Rescuers)
			{
				if (helper == me) continue;
				var other = Player.GetPlayer(helper);
				if (other) RescueMotion.Show(other, false, at);
			}
			if (mine) continue;
			if (holding == pair.Key) RescueMotion.Show(owner, false, at);
			if (v.Name == Loc.T("rescue.ally") && loaded) v.Name = DisplayName(v.Character, pair.Key);
			v.Marker ??= new RescueMarker();
			v.Marker.Draw(hud, cam, at, v, Mathf.RoundToInt(Vector3.Distance(at, owner.transform.position)), v == active);
		}
		foreach (long id in Expired) Forget(id);
		Expired.Clear();
		RescueMotion.Animate();
	}
}
