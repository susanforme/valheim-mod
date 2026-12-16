using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Voxels;

internal static class MineRockSupport
{
	private const float Margin = 4f;

	private static readonly Collider[] Hits = new Collider[128];

	private static readonly HashSet<MineRock5> Seen = new();

	private static int _mask;

	private static Vector3 _lastPoint;

	private static int _lastFrame = -1;

	internal static int RockMask => Mask;

	private static int Mask
	{
		get
		{
			if (_mask == 0)
			{
				return _mask = LayerMask.GetMask("piece", "Default", "static_solid", "Default_small");
			}
			return _mask;
		}
	}

	public static void ShakeLoose(Vector3 point, float radius)
	{
		if (_lastFrame == Time.frameCount && (point - _lastPoint).sqrMagnitude < 0.01f)
		{
			return;
		}
		_lastFrame = Time.frameCount;
		_lastPoint = point;
		int num = Physics.OverlapSphereNonAlloc(point, radius + 4f, Hits, Mask, QueryTriggerInteraction.Ignore);
		if (num <= 0)
		{
			return;
		}
		Seen.Clear();
		for (int i = 0; i < num; i++)
		{
			Collider collider = Hits[i];
			if (!(collider == null))
			{
				MineRock5 componentInParent = collider.GetComponentInParent<MineRock5>();
				if (!(componentInParent == null) && componentInParent.m_supportCheck && Seen.Add(componentInParent))
				{
					componentInParent.CheckSupport();
				}
			}
		}
		Seen.Clear();
	}

	internal static void Reset()
	{
		System.Array.Clear(Hits, 0, Hits.Length); Seen.Clear(); _lastFrame = -1;
	}
}
