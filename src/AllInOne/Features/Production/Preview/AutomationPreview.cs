using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal static class AutomationPreview
{
	private readonly struct Source
	{
		internal readonly Piece Piece;
		internal readonly Component Station;
		internal readonly Vector3 Origin;
		internal readonly float Radius;
		internal readonly bool Outlet;
		internal readonly string Kind;

		internal Source(Piece piece, Component station, Vector3 origin, float radius, bool outlet)
		{
			Piece = piece;
			Station = station;
			Origin = origin;
			Radius = radius;
			Outlet = outlet;
			Kind = station is Smelter s ? s.m_name : station is CookingStation c ? c.m_name : piece.m_name;
		}

		internal Color Tint(float alpha)
		{
			// Muted straw, copper, sage and blue-grey. The outlet is a lighter secondary edge.
			if (Outlet) return new Color(1f, .83f, .56f, alpha * .72f);
			if (Station is Fermenter or SapCollector) return new Color(.69f, .83f, .57f, alpha);
			if (Kind is "$piece_spinningwheel" or "$piece_windmill") return new Color(.64f, .81f, .84f, alpha);
			if (Station is Fireplace or CookingStation) return new Color(.97f, .62f, .41f, alpha);
			return new Color(.98f, .79f, .46f, alpha);
		}
	}

	private static readonly List<Piece> Pieces = new();
	private static Dictionary<Piece, Component> known = new(), found = new();
	private static List<Source> sources = new(), pending = new();
	private static readonly List<RangeCircle> Circles = new();
	private static readonly List<(float From, float To)> Hidden = new(), Visible = new();
	private static RangeDrawing drawing;
	private static bool manual, active;
	private static GameObject lastGhost, lastHover;
	private static Transform ghostChest, hoverChest;
	private static Piece hovered, focus;
	private static float nextScan, nextDraw, slice;

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!AllInOnePlugin.ShowAutomationRanges.Value || !PeerSession.Current || !Settings.Ready ||
			!player || player.IsDead() || player.IsTeleporting())
		{
			manual = false;
			Hide();
			return;
		}
		if (Input.GetKeyDown(KeyCode.F9) && !Modified() && player.TakeInput() &&
			!GameplayWindows.AnyOpen && !ConfigActions.ManagerOpen && !Hud.IsPieceSelectionVisible())
			manual = !manual;

		var ghost = player.InPlaceMode() ? player.m_placementGhost : null;
		if (!ReferenceEquals(ghost, lastGhost))
		{
			lastGhost = ghost;
			ghostChest = null;
			// Placement ghosts can have their gameplay scripts stripped. Inspect the
			// selected prefab and use the live ghost transform for the proposed pivot.
			if (ghost && player.GetSelectedPiece() is { } piece && ChestSizes.IsChest(piece.GetComponent<Container>()))
				ghostChest = ghost.transform;
		}
		bool placing = ghostChest && ghost.activeInHierarchy && !Hud.IsPieceSelectionVisible();
		if (!manual && !placing)
		{
			Hide();
			return;
		}
		if (drawing == null)
		{
			var shader = Shader.Find("Sprites/Default");
			if (!shader) return;
			drawing = new RangeDrawing(shader);
		}
		var hover = placing ? null : player.GetHoverObject();
		if (!ReferenceEquals(lastHover, hover))
		{
			lastHover = hover;
			hovered = hover ? hover.GetComponentInParent<Piece>() : null;
			hoverChest = hovered && ChestSizes.IsChest(hovered.GetComponent<Container>()) ? hovered.transform : null;
		}
		Transform chest = placing ? ghostChest : hoverChest;
		var point = chest ? chest.position : player.transform.position;
		float now = Time.unscaledTime;
		bool dirty = !active;
		if (dirty || now >= nextScan)
		{
			nextScan = now + .65f;
			dirty |= Scan(player.transform.position);
		}
		Piece target = hovered && known.TryGetValue(hovered, out var station) && station ? hovered : null;
		if (dirty || now >= nextDraw && (focus != target || Mathf.Abs(slice - point.y) > .02f))
		{
			active = true;
			nextDraw = now + .1f;
			focus = target;
			slice = point.y;
			Rebuild();
		}
		drawing.FitFloor();
		if (chest) Guides(point);
		drawing.EndGuides();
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
			if (!known.TryGetValue(piece, out var station)) station = PreviewRules.Station(piece);
			found[piece] = station;
			if (!station || !station.gameObject.activeInHierarchy || !station.TryGetComponent(out ZNetView view) ||
				!view.IsValid() || StationState.Paused(view.GetZDO()) || station.GetComponentInParent<PlanBuild.Plans.PlanPiece>()) continue;
			float radius = PreviewRules.Radius(station, out var outlet);
			if (!(radius > 0)) continue;
			pending.Add(new Source(piece, station, station.transform.position, radius, false));
			if (outlet) pending.Add(new Source(piece, station, outlet.position, radius, true));
		}
		Pieces.Clear();
		(known, found) = (found, known);
		found.Clear();
		(sources, pending) = (pending, sources);
		bool changed = pending.Count != sources.Count;
		for (int i = 0; !changed && i < sources.Count; ++i)
		{
			var a = sources[i];
			var b = pending[i];
			changed = a.Piece != b.Piece || a.Origin != b.Origin || a.Radius != b.Radius || a.Outlet != b.Outlet;
		}
		pending.Clear();
		return changed;
	}

	private static void Rebuild()
	{
		drawing.Begin();
		Circles.Clear();
		foreach (var s in sources)
			Circles.Add(new RangeCircle(s.Origin.x, s.Origin.z, s.Radius, slice - s.Origin.y));
		for (int i = 0; i < sources.Count; ++i)
		{
			var s = sources[i];
			var circle = Circles[i];
			if (!s.Piece || circle.Radius < .1f) continue;
			bool selected = s.Piece == focus;
			Hidden.Clear();
			bool covered = false;
			for (int j = 0; j < sources.Count; ++j)
			{
				var other = sources[j];
				// Keep the kiln intake visible even when its outlet reaches further.
				if (i == j || s.Kind != other.Kind || !s.Outlet && other.Outlet ||
					selected && other.Piece != focus || Circles[j].Radius < .1f) continue;
				if (circle.CoveredBy(Circles[j], j < i, Hidden)) { covered = true; break; }
			}
			if (covered) continue;
			RangeCircle.Visible(Hidden, Visible);
			var color = s.Tint(selected ? .42f : focus ? .11f : .22f);
			foreach (var arc in Visible)
				drawing.Arc(circle, slice, arc.From, arc.To, color);
		}
		drawing.Commit();
	}

	private static void Guides(Vector3 chest)
	{
		int count = 0;
		for (int i = 0; i < sources.Count && count < 6; ++i)
		{
			var s = sources[i];
			if (!s.Piece || (s.Origin - chest).sqrMagnitude > s.Radius * s.Radius) continue;
			if (s.Outlet && (sources[i - 1].Origin - chest).sqrMagnitude <= s.Radius * s.Radius) continue;
			drawing.Guide(chest, s.Origin, s.Tint(.28f));
			count++;
		}
	}

	private static void Hide()
	{
		if (!active) return;
		active = false;
		drawing.Hide();
		known.Clear();
		sources.Clear();
		lastHover = null;
		focus = hovered = null;
		hoverChest = null;
	}

	internal static void Reset()
	{
		Hide();
		manual = false;
		lastGhost = null;
		ghostChest = null;
		drawing?.Destroy();
		drawing = null;
	}
}
