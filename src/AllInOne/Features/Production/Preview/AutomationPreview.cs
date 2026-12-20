using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class AutomationPreview
{
	private readonly struct Source
	{
		internal readonly Piece Piece;
		private readonly Color tint;
		internal readonly Vector3 Origin;
		internal readonly float Radius;
		internal readonly RangeCircle Circle;
		internal readonly bool Outlet, Paused;
		internal readonly string Kind;

		internal Source(Piece piece, Component station, float radius, bool paused, Transform outlet = null)
		{
			Piece = piece;
			var pivot = station.transform.position;
			Origin = outlet ? outlet.position : pivot;
			Radius = radius;
			Outlet = outlet;
			Paused = paused;
			Circle = new RangeCircle(Origin.x, Origin.z, radius, pivot.y, Origin.y - pivot.y);
			Kind = station is Smelter s ? s.m_name : station is CookingStation c ? c.m_name : piece.m_name;
			tint = paused ? new Color(.74f, .74f, .74f) : StationColor(station, Kind);
		}

		private static Color32 StationColor(Component station, string kind) => station switch
		{
			Fermenter => new(0x9B, 0xBC, 0x83, 255),
			Beehive => new(0xF0, 0xD8, 0x95, 255),
			SapCollector => new(0x70, 0xC5, 0xA5, 255),
			CookingStation => new(0xDF, 0xA0, 0x82, 255),
			Fireplace => new(0xDE, 0xD6, 0xBF, 255),
			_ => kind switch
			{
				"$vw_foundry" => new(0xE0, 0x93, 0x58, 255),
				"$vw_kettle" => new(0xF4, 0xBC, 0x48, 255),
				"$vw_kneader" => new(0xE8, 0xD4, 0xAC, 255),
				"$vw_prep" => new(0xB2, 0xD5, 0x86, 255),
				"$vw_fish" => new(0x6F, 0xCD, 0xDE, 255),
				"$piece_charcoalkiln" => new(0xE8, 0x9B, 0x52, 255),
				"$piece_smelter" => new(0xE8, 0xCC, 0x72, 255),
				"$piece_blastfurnace" => new(0xD9, 0x78, 0x68, 255),
				"$piece_windmill" => new(0x8C, 0xBE, 0xD6, 255),
				"$piece_spinningwheel" => new(0x82, 0x98, 0xCE, 255),
				"$piece_eitrrefinery" => new(0xBB, 0x91, 0xDC, 255),
				_ => new(0xFA, 0xC9, 0x75, 255)
			}
		};

		internal bool Reaches(Vector3 point) => (Origin - point).sqrMagnitude <= Radius * Radius;

		internal Color Tint(float alpha)
		{
			var color = tint;
			color.a = alpha;
			return color;
		}
	}

	private static readonly List<Piece> Pieces = new();
	private static Dictionary<Piece, Component> known = new(), found = new();
	private static List<Source> sources = new(), pending = new();
	private static List<(Piece Piece, Vector3 Position)> chests = new(), pendingChests = new();
	private static readonly List<(float From, float To)> Hidden = new(), Visible = new();
	private static RangeDrawing drawing;
	private static List<(Piece From, Piece To)> links = new(), pendingLinks = new();
	private static readonly Dictionary<string, int> named = new(System.StringComparer.OrdinalIgnoreCase);
	private static readonly List<(Piece Piece, ZDO Record, int Next)> receivers = new();
	private static readonly Dictionary<ZDOID, (Piece Piece, ZDO Record)> endpoints = new();
	private static bool visible, active;
	private static GameObject lastHover;
	private static Piece hovered, focus;
	private static float nextScan, nextDraw;

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!PeerSession.Current || !Settings.Ready ||
			!player || player.IsDead() || player.IsTeleporting())
		{
			visible = false;
			Hide();
			return;
		}
		bool toggle = Input.GetKeyDown(KeyCode.F9) && !Modified() && player.TakeInput() &&
			!GameplayWindows.AnyOpen && !Hud.IsPieceSelectionVisible();
		if (!AllInOnePlugin.ShowAutomationRanges.Value)
		{
			if (toggle) player.Message(MessageHud.MessageType.TopLeft, Loc.T("production.ranges.disabled"));
			visible = false;
			Hide();
			return;
		}
		if (toggle) visible = !visible;

		if (!visible)
		{
			if (toggle) player.Message(MessageHud.MessageType.TopLeft, Loc.T("production.ranges.off"));
			Hide();
			return;
		}
		if (drawing == null || !drawing.Valid)
		{
			var shader = Shader.Find("Sprites/Default");
			if (!shader) shader = Shader.Find("Hidden/Internal-Colored");
			if (!shader)
			{
				visible = false;
				player.Message(MessageHud.MessageType.Center, Loc.T("production.ranges.unavailable"));
				return;
			}
			drawing?.Destroy();
			active = false;
			drawing = new RangeDrawing(shader);
		}
		var hover = player.GetHoverObject();
		if (!ReferenceEquals(lastHover, hover))
		{
			lastHover = hover;
			hovered = hover ? hover.GetComponentInParent<Piece>() : null;
		}
		var aimed = hovered ? hovered : player.GetHoveringPiece();
		float now = Time.unscaledTime;
		bool dirty = !active;
		if (dirty || now >= nextScan)
		{
			nextScan = now + .65f;
			var centre = player.transform.position;
			if (!player.IsOnGround() && !player.IsSwimming() && player.GetLastGroundCollider())
				centre.y = player.m_lastGroundPoint.y;
			dirty |= Scan(centre);
			if (toggle) player.Message(MessageHud.MessageType.TopLeft, sources.Count == 0
				? Loc.T("production.ranges.empty") : Loc.T("production.ranges.on"));
		}
		Piece target = aimed && known.TryGetValue(aimed, out var component) && component ? aimed : null;
		if (dirty || now >= nextDraw && focus != target)
		{
			active = true;
			nextDraw = now + .1f;
			focus = target;
			Rebuild();
		}
		drawing.FitFloor();
	}

	private static bool Modified() => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) ||
		Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift) ||
		Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);

	private static bool Scan(Vector3 centre)
	{
		// Cache negative component lookups too. Rotating the dictionaries releases
		// unloaded pieces without tracking every building's creation/destruction.
		Piece.GetAllPiecesInRadius(centre, 25f, Pieces);
		foreach (var piece in Pieces)
		{
			if (!piece) continue;
			if (!known.TryGetValue(piece, out var station))
			{
				station = PreviewRules.Station(piece);
				if (!station && piece.TryGetComponent(out Container box) && ChestSizes.IsChest(box))
					station = box;
			}
			found[piece] = station;
			if (!station || !station.gameObject.activeInHierarchy || !station.TryGetComponent(out ZNetView view) ||
				!view.IsValid() || station.GetComponentInParent<PlanBuild.Plans.PlanPiece>()) continue;
			if (station is Container)
			{
				pendingChests.Add((piece, station.transform.position));
				continue;
			}
			// Distance is independent of line readiness. Withhold active links,
			// not the physical radius, while paused or awaiting a snapshot.
			bool paused = StationState.Paused(view.GetZDO());
			float radius = PreviewRules.Radius(station, out var outlet);
			if (!(radius > 0)) continue;
			pending.Add(new Source(piece, station, radius, paused));
			if (outlet) pending.Add(new Source(piece, station, radius, paused, outlet));
		}
		Pieces.Clear();
		(known, found) = (found, known);
		found.Clear();
		(sources, pending) = (pending, sources);
		(chests, pendingChests) = (pendingChests, chests);
		bool changed = pending.Count != sources.Count || pendingChests.Count != chests.Count;
		for (int i = 0; !changed && i < chests.Count; ++i)
			changed = chests[i] != pendingChests[i];
		pendingChests.Clear();
		for (int i = 0; !changed && i < sources.Count; ++i)
		{
			var a = sources[i];
			var b = pending[i];
			changed = a.Piece != b.Piece || a.Origin != b.Origin || a.Radius != b.Radius || a.Outlet != b.Outlet || a.Paused != b.Paused;
		}
		pending.Clear();
		return ScanLinks(centre) || changed;
	}

	private static bool ScanLinks(Vector3 centre)
	{
		BaseCoverage area = null;
		if (LineSettings.Active && LineNetwork.Ready && LineSettings.Show.Value)
		{
			if (LineGraph.Plans.Count > 0)
			{
				area = BaseDetection.MembershipAt(centre);
				foreach (var chest in chests)
				{
					if (!area.Contains(chest.Position) || !chest.Piece.TryGetComponent(out Container box) ||
						!Logistics.LogisticsModule.Access(box, Player.m_localPlayer)) continue;
					var z = box.m_nview.GetZDO();
					if (LineGraph.IsBox(z.m_uid)) endpoints[z.m_uid] = (chest.Piece, z);
				}
			}
			foreach (var s in sources)
			{
				if (s.Outlet || s.Paused) continue;
				var record = s.Piece.GetComponent<ZNetView>().GetZDO();
				var name = record.GetString(SaveKeys.StationName);
				if (name.Length == 0 && LineGraph.At(record.m_uid).Count == 0) continue;
				area ??= BaseDetection.MembershipAt(centre);
				if (!area.Contains(s.Origin) || !PrivateArea.CheckAccess(s.Origin, 0f, false)) continue;
				if (LineGraph.At(record.m_uid).Count != 0) endpoints[record.m_uid] = (s.Piece, record);
				if (name.Length == 0) continue;
				int next = named.TryGetValue(name, out int head) ? head : -1;
				named[name] = receivers.Count;
				receivers.Add((s.Piece, record, next));
			}
			foreach (var source in endpoints)
			{
				var ids = LineGraph.Targets(source.Key);
				for (int j = 0; j < ids.Count; ++j)
					if (endpoints.TryGetValue(ids[j], out var target) &&
						LineDispatch.SameBase(source.Value.Record, target.Record, area))
						pendingLinks.Add((source.Value.Piece, target.Piece));
			}
			endpoints.Clear();
			if (named.Count > 0)
			foreach (var s in sources)
			{
				if (s.Outlet || s.Paused) continue;
				var from = s.Piece.GetComponent<ZNetView>().GetZDO();
				if (LineGraph.HasOutputs(from.m_uid) || !named.TryGetValue(from.GetString(SaveKeys.StationTarget), out int i) ||
					!area.Contains(s.Origin) || !PrivateArea.CheckAccess(s.Origin, 0f, false)) continue;
				var station = LinePorts.Station(from);
				for (; i >= 0; i = receivers[i].Next)
				{
					var to = receivers[i];
					if (LineDispatch.SameBase(from, to.Record, area) &&
						LinePorts.Compatible(station, from, LinePorts.Station(to.Record), to.Record))
						pendingLinks.Add((s.Piece, to.Piece));
				}
			}
			named.Clear();
			receivers.Clear();
		}
		(links, pendingLinks) = (pendingLinks, links);
		bool changed = links.Count != pendingLinks.Count;
		for (int i = 0; !changed && i < links.Count; ++i) changed = links[i] != pendingLinks[i];
		pendingLinks.Clear();
		return changed;
	}

	private static void Rebuild()
	{
		drawing.Begin();
		bool stationFocus = false;
		if (focus)
			foreach (var s in sources)
				if (s.Piece == focus && s.Circle.Radius >= .1f) { stationFocus = true; break; }
		for (int i = 0; i < sources.Count; ++i)
		{
			var s = sources[i];
			var circle = s.Circle;
			if (!s.Piece || circle.Radius < .1f) continue;
			bool selected = s.Piece == focus;
			Hidden.Clear();
			bool covered = false;
			for (int j = 0; j < sources.Count; ++j)
			{
				var other = sources[j];
				// Keep the kiln intake visible even when its outlet reaches further.
				if (i == j || s.Paused != other.Paused || s.Kind != other.Kind || !s.Outlet && other.Outlet ||
					selected && other.Piece != focus || other.Circle.Radius < .1f) continue;
				if (circle.CoveredBy(other.Circle, j < i, Hidden)) { covered = true; break; }
			}
			if (covered) continue;
			RangeCircle.Visible(Hidden, Visible);
			var color = s.Tint(selected ? .85f : stationFocus ? .20f : .45f);
			foreach (var arc in Visible)
				drawing.Arc(circle, arc.From, arc.To, color, s.Outlet);
		}
		bool chestFocus = focus && known.TryGetValue(focus, out var component) && component is Container;
		foreach (var chest in chests)
		{
			for (int i = 0; i < sources.Count; ++i)
			{
				var s = sources[i];
				if (s.Paused || !s.Piece || !s.Reaches(chest.Position)) continue;
				// The kiln origin and outlet form one search area per chest.
				if (s.Outlet && sources[i - 1].Reaches(chest.Position)) continue;
				bool selected = focus == s.Piece || focus == chest.Piece;
				float alpha = selected ? .85f : stationFocus || chestFocus ? .10f : .46f;
				drawing.Guide(chest.Position, s.Origin, s.Tint(alpha));
			}
		}
		foreach (var (from, to) in links)
		{
			if (!from || !to) continue;
			float alpha = !focus || focus == from || focus == to ? .94f : .16f;
			drawing.Guide(from.transform.position, to.transform.position, new Color(1f, .79f, .29f, alpha), arrow: true);
		}
		drawing.Commit();
	}

	private static void Hide()
	{
		if (!active) return;
		active = false;
		drawing.Hide();
		known.Clear();
		sources.Clear();
		chests.Clear();
		links.Clear();
		lastHover = null;
		focus = hovered = null;
	}

	internal static void Reset()
	{
		Hide();
		visible = false;
		drawing?.Destroy();
		drawing = null;
	}
}
