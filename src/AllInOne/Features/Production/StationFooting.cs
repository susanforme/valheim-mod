using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal sealed class StationFooting
{
	private static readonly int Ground = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
	private static readonly int Obstacles = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
	private static readonly RaycastHit[] hits = new RaycastHit[16];
	private static readonly Collider[] nearby = new Collider[64];
	private readonly Vector3[][] bases;
	private readonly bool clipGround, clipEverything;
	private readonly float bottom;
	private readonly Collider[] solids;
	private float missingSince = -1;
	private ushort revision;
	private int checkedFrame = -1;
	private bool standing;
	internal bool HadGround { get; private set; }

	internal StationFooting() { } // cached negative classification
	internal StationFooting(Piece piece, Piece template = null)
	{
		var body = new List<Collider>();
		var bounds = new List<Bounds>();
		bottom = float.PositiveInfinity;
		foreach (var c in piece.GetComponentsInChildren<Collider>(true))
		{
			if (!c.enabled || c.isTrigger || c.attachedRigidbody) continue;
			if (piece.gameObject.activeInHierarchy ? !c.gameObject.activeInHierarchy :
				!c.gameObject.activeSelf && c.gameObject != piece.gameObject) continue;
			body.Add(c);
			if (!TryBounds(c, piece.transform, out var box)) continue;
			bounds.Add(box);
			bottom = Mathf.Min(bottom, box.min.y);
		}
		solids = body.ToArray();
		var source = template ? template : piece;
		var feet = WorksAutomation.Footprint?.Invoke(source) ?? default;
		var grids = new List<Vector3[]>();
		var prefab = Utils.GetPrefabName(source.gameObject);
		bool fire = prefab is "fire_pit" or "bonfire" or "hearth";
		clipGround = fire || source.m_groundPiece || source.m_clipGround;
		clipEverything = !fire && !source.m_groundPiece && source.m_clipEverything;
		if (bounds.Count == 0) bottom = 0;
		if (prefab == "fire_pit")
			grids.Add(Grid(new Vector3(0, bottom, 0), .28f, .28f));
		else if (feet.x > 0 && feet.y > 0)
			grids.Add(Grid(Vector3.zero, feet.x, feet.y));
		else
		{
			// Preserve each separate foot. An overhanging top cannot support a machine.
			foreach (var box in bounds)
			{
				if (box.min.y > bottom + .08f) continue;
				var center = new Vector3(box.center.x, bottom, box.center.z);
				grids.Add(Grid(center, box.extents.x * .8f, box.extents.z * .8f));
			}
			if (grids.Count == 0) grids.Add(new[] { Vector3.zero });
		}
		bases = grids.ToArray();
	}

	private static Vector3[] Grid(Vector3 center, float x, float z)
	{
		int width = x > .16f ? 1 : 0, depth = z > .16f ? 1 : 0;
		var samples = new Vector3[(2 * width + 1) * (2 * depth + 1)];
		samples[0] = center;
		int index = 1;
		for (int i = -width; i <= width; i++)
		for (int j = -depth; j <= depth; j++)
			if (i != 0 || j != 0) samples[index++] = center + new Vector3(i * x, 0, j * z);
		return samples;
	}

	// Local bounds keep the same footprint after snapping, rotation and save reload.
	private static bool TryBounds(Collider c, Transform root, out Bounds box)
	{
		Bounds local;
		switch (c)
		{
			case BoxCollider b: local = new Bounds(b.center, b.size); break;
			case MeshCollider m when m.sharedMesh: local = m.sharedMesh.bounds; break;
			case SphereCollider s: local = new Bounds(s.center, Vector3.one * (2 * s.radius)); break;
			case CapsuleCollider k:
				var size = Vector3.one * (2 * k.radius);
				size[k.direction] = Mathf.Max(k.height, size[k.direction]);
				local = new Bounds(k.center, size);
				break;
			default: box = default; return false;
		}
		var matrix = root.worldToLocalMatrix * c.transform.localToWorldMatrix;
		box = new Bounds(matrix.MultiplyPoint3x4(local.center), Vector3.zero);
		for (int i = 0; i < 8; i++)
		{
			var corner = new Vector3((i & 1) == 0 ? local.min.x : local.max.x,
				(i & 2) == 0 ? local.min.y : local.max.y, (i & 4) == 0 ? local.min.z : local.max.z);
			box.Encapsulate(matrix.MultiplyPoint3x4(corner));
		}
		return true;
	}

	// Project existing colliders into the proposed pose without moving a live
	// network object. The owner repeats this test immediately before committing.
	internal bool CanMoveTo(Piece piece, Vector3 target, Quaternion rotation)
	{
		var root = piece.transform;
		return Check(root, target, rotation * Quaternion.Inverse(root.rotation));
	}

	internal bool CanPlace(Piece piece) => CanPlaceAt(piece, piece.transform.position);

	internal bool CanPlaceAt(Piece piece, Vector3 target) => Check(piece.transform, target, Quaternion.identity);

	private bool Check(Transform root, Vector3 target, Quaternion delta)
	{
		if ((delta * root.up).y < .999f) return false;
		var offset = target - delta * root.position;
		var surface = default(Surface);
		foreach (var grid in bases)
		{
			// Keep the centre of every foot and at least seven of nine contacts.
			// A missing strip, an entire leg or a centre over a hole still fails.
			int allowance = grid.Length == 9 ? 2 : 0;
			for (int i = 0; i < grid.Length; i++)
			{
				var contact = offset + delta * root.TransformPoint(grid[i]);
				if (!Grounded(root, contact, target.y, ref surface) && (i == 0 || --allowance < 0)) return false;
			}
		}

		foreach (var c in solids)
		{
			if (!c || !c.enabled || !c.gameObject.activeInHierarchy) continue;
			var bounds = c.bounds;
			int count = Physics.OverlapBoxNonAlloc(offset + delta * bounds.center, bounds.extents, nearby,
				delta, Obstacles, QueryTriggerInteraction.Ignore);
			if (count == nearby.Length) return false;
			for (int i = 0; i < count; i++)
			{
				var other = nearby[i];
				if (other.transform.IsChildOf(root)) continue;
				if (!Physics.ComputePenetration(c, offset + delta * c.transform.position, delta * c.transform.rotation,
					other, other.transform.position, other.transform.rotation, out var direction, out var depth)) continue;
				// Allow slight trim overlap. Fixtures that deliberately embed their
				// base in a floor may use their own inset, never a side-wall exemption.
				float limit = direction.y > .98f ? .08f : .04f;
				if (direction.y > .98f && clipEverything && bottom < 0)
					limit += Mathf.Min(-bottom * root.lossyScale.y, .12f);
				if (depth > limit) return false;
			}
		}
		return true;
	}

	// Only sustained loss of all contacts can destroy an existing station.
	internal bool StillStanding(Piece piece, ushort ownerRevision)
	{
		if (revision != ownerRevision)
		{
			revision = ownerRevision;
			missingSince = -1;
			checkedFrame = -1;
		}
		if (checkedFrame == Time.frameCount) return standing;
		checkedFrame = Time.frameCount;
		var surface = default(Surface);
		var root = piece.transform;
		foreach (var grid in bases)
		foreach (var point in grid)
		{
			if (!Grounded(root, root.TransformPoint(point), root.position.y, ref surface)) continue;
			HadGround = true;
			missingSince = -1;
			return standing = true;
		}
		if (missingSince < 0) missingSince = Time.time;
		return standing = Time.time - missingSince < 3f;
	}

	private bool Grounded(Transform root, Vector3 contact, float pivot, ref Surface surface)
	{
		// Vanilla seats the lowest collider on a floor, even for clipGround.
		// On terrain it can instead embed the base at the prefab pivot. Cast
		// across both planes, then test the gap to the applicable plane only.
		bool embedded = clipGround || clipEverything;
		float high = embedded ? Mathf.Max(contact.y, pivot) : contact.y;
		float low = embedded ? Mathf.Min(contact.y, pivot) : contact.y;
		var origin = new Vector3(contact.x, high + .22f, contact.z);
		float reach = high - low + .34f;
		if (Probe(root, origin, reach, contact.y, pivot, ref surface, out bool missed)) return true;
		if (!missed) return false;
		// A single diagonal can run exactly along a rotated plank seam.
		// Keep these world-aligned for identical checks before and after a move.
		var seam = new Vector3(.04f, 0, .04f);
		if (Probe(root, origin + seam, reach, contact.y, pivot, ref surface, out _) &&
			Probe(root, origin - seam, reach, contact.y, pivot, ref surface, out _)) return true;
		seam = new Vector3(seam.z, 0, -seam.x);
		return Probe(root, origin + seam, reach, contact.y, pivot, ref surface, out _) && surface.Floor &&
			Probe(root, origin - seam, reach, contact.y, pivot, ref surface, out _) && surface.Floor;
	}

	// Adjacent probes often hit the same tile. Cache its classification only
	// for this check, so a demolished or replaced floor is never carried over.
	private struct Surface
	{
		private Collider last;
		internal bool Supports, Floor;

		internal void Read(Collider collider)
		{
			if (ReferenceEquals(last, collider)) return;
			last = collider;
			var wear = collider.GetComponentInParent<WearNTear>();
			var piece = wear ? wear.m_piece : collider.GetComponentInParent<Piece>();
			Floor = piece && (piece.m_usage & Piece.UsageTagFlags.Floor) != 0;
			Supports = (!wear || wear.m_supports) && (!piece ||
				!piece.TryGetComponent<PlanBuild.Plans.PlanPiece>(out _) && (Floor || StationGround.For(piece) == null));
		}
	}

	private bool Probe(Transform root, Vector3 origin, float reach, float baseY, float pivot, ref Surface surface, out bool missed)
	{
		int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, reach, Ground, QueryTriggerInteraction.Ignore);
		int index = -1;
		for (int i = 0; i < count; i++)
		{
			if (index >= 0 && hits[i].distance >= hits[index].distance || hits[i].collider.transform.IsChildOf(root)) continue;
			index = i;
		}
		missed = index < 0;
		if (missed || hits[index].rigidbody) return false;
		var hit = hits[index];
		float y = origin.y - hit.distance;
		bool onBase = Touches(baseY - y);
		bool onPivot = Touches(pivot - y);
		if (hit.normal.y >= .8f && (onBase || clipEverything && onPivot || clipGround && onPivot && hit.collider.GetComponent<Heightmap>()))
		{
			surface.Read(hit.collider);
			return surface.Supports;
		}

		// A small ridge of uneven terrain can poke through a floor. Only a
		// genuine level tile directly underneath may substitute for that hit.
		// Never search down through a wall, a station or an entire storey.
		if (count < 2 || !hit.collider.GetComponent<Heightmap>()) return false;
		for (int i = 0; i < count; i++)
		{
			var tile = hits[i];
			if (i == index || tile.distance > hit.distance + .08f || tile.normal.y < .98f || tile.rigidbody ||
				tile.collider.transform.IsChildOf(root)) continue;
			float tileY = origin.y - tile.distance;
			if (!Touches(baseY - tileY) && !(clipEverything && Touches(pivot - tileY))) continue;
			surface.Read(tile.collider);
			if (surface.Floor && surface.Supports) return true;
		}
		return false;
	}

	private static bool Touches(float gap) => gap >= -.221f && gap <= .121f;
}
