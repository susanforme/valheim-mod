using System.Collections.Generic;
using UnityEngine;

namespace AllInOne;

internal sealed class StationFooting
{
	private static readonly int Ground = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small", "terrain");
	private static readonly int Obstacles = LayerMask.GetMask("piece", "static_solid", "Default", "Default_small");
	private static readonly RaycastHit[] hits = new RaycastHit[16];
	private static readonly Collider[] nearby = new Collider[64];
	private readonly Vector3[] points;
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
		var bases = new List<Bounds>();
		float bottom = float.PositiveInfinity;
		foreach (var c in piece.GetComponentsInChildren<Collider>(true))
		{
			if (!c.enabled || c.isTrigger || c.attachedRigidbody) continue;
			if (!c.gameObject.activeSelf && c.gameObject != piece.gameObject) continue;
			body.Add(c);
			if (!TryBounds(c, piece.transform, out var box)) continue;
			bases.Add(box);
			bottom = Mathf.Min(bottom, box.min.y);
		}
		solids = body.ToArray();
		var source = template ? template : piece;
		var feet = WorksAutomation.Footprint?.Invoke(source) ?? default;
		var samples = new List<Vector3>();
		// The campfire's decorative stones extend below the terrain pivot.
		if (Utils.GetPrefabName(source.gameObject) == "fire_pit")
			Grid(samples, Vector3.zero, .28f, .28f);
		else if (feet.x > 0 && feet.y > 0)
			Grid(samples, Vector3.zero, feet.x, feet.y);
		else
		{
			// Probe the feet, not the overhanging top or the empty space between legs.
			foreach (var box in bases)
			{
				if (box.min.y > bottom + .08f) continue;
				var center = new Vector3(box.center.x, source.m_clipEverything || source.m_clipGround ? 0 : bottom, box.center.z);
				Grid(samples, center, box.extents.x * .8f, box.extents.z * .8f);
			}
			if (samples.Count == 0) samples.Add(Vector3.zero);
		}
		points = samples.ToArray();
	}

	private static void Grid(List<Vector3> samples, Vector3 center, float x, float z)
	{
		int width = x > .16f ? 1 : 0, depth = z > .16f ? 1 : 0;
		for (int i = -width; i <= width; i++)
		for (int j = -depth; j <= depth; j++)
			samples.Add(center + new Vector3(i * x, 0, j * z));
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

	internal bool CanPlace(Piece piece)
	{
		var root = piece.transform;
		if (root.up.y < .999f) return false;
		foreach (var point in points)
			if (!Grounded(root, point)) return false;

		foreach (var c in solids)
		{
			if (!c || !c.enabled || !c.gameObject.activeInHierarchy) continue;
			var bounds = c.bounds;
			int count = Physics.OverlapBoxNonAlloc(bounds.center, bounds.extents, nearby,
				Quaternion.identity, Obstacles, QueryTriggerInteraction.Ignore);
			if (count == nearby.Length) return false;
			for (int i = 0; i < count; i++)
			{
				var other = nearby[i];
				if (other.transform.IsChildOf(root)) continue;
				if (Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, other,
					other.transform.position, other.transform.rotation, out var direction, out var depth) &&
					depth > (direction.y > .98f ? .08f : .025f))
					return false;
			}
		}
		return true;
	}

	// A new placement needs the full footprint. For an existing station, only
	// sustained loss of all ground contacts can trigger structural destruction.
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
		foreach (var point in points)
		{
			if (!Grounded(piece.transform, point)) continue;
			HadGround = true;
			missingSince = -1;
			return standing = true;
		}
		if (missingSince < 0) missingSince = Time.time;
		return standing = Time.time - missingSince < 3f;
	}

	private static bool Grounded(Transform root, Vector3 local)
	{
		var origin = root.TransformPoint(local) + Vector3.up * .22f;
		// A ray exactly on a mesh seam can miss both tiles. Require support
		// on both sides of the seam so a single edge cannot bridge a hole.
		if (Probe(root, origin, out bool missed)) return true;
		if (!missed) return false;
		return Probe(root, origin + new Vector3(.025f, 0, .025f), out _) &&
			Probe(root, origin + new Vector3(-.025f, 0, -.025f), out _);
	}

	private static bool Probe(Transform root, Vector3 origin, out bool missed)
	{
		int count = Physics.RaycastNonAlloc(origin, Vector3.down, hits, .34f, Ground, QueryTriggerInteraction.Ignore);
		float nearest = float.PositiveInfinity;
		int index = -1;
		for (int i = 0; i < count; i++)
		{
			if (hits[i].distance >= nearest || hits[i].collider.transform.IsChildOf(root)) continue;
			index = i;
			nearest = hits[i].distance;
		}
		missed = index < 0;
		if (missed || hits[index].normal.y < .8f || hits[index].rigidbody) return false;
		var surface = hits[index].collider;
		var floor = surface.GetComponentInParent<WearNTear>();
		if (floor && !floor.m_supports) return false;
		var piece = floor ? floor.m_piece : surface.GetComponentInParent<Piece>();
		return !piece || !piece.TryGetComponent<PlanBuild.Plans.PlanPiece>(out _) && StationGround.For(piece) == null;
	}
}
