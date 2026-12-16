using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal sealed class IslandPlan
{
	internal sealed class SpawnSpot
	{
		internal string Prefab;

		internal Vector3 Local;

		internal float Yaw;

		internal float Low = float.NaN;

		internal float High = float.NaN;
	}

	internal sealed class ObjectSpot
	{
		internal string Prefab;

		internal Vector3 Local;

		internal float Yaw;

		internal float Low = float.NaN;

		internal float High = float.NaN;

		internal bool Exact;

		internal Quaternion Rot = Quaternion.identity;
	}

	internal readonly List<SpawnSpot> Creatures = new List<SpawnSpot>();

	internal readonly List<ObjectSpot> Chests = new List<ObjectSpot>();

	internal readonly List<ObjectSpot> Fixed = new List<ObjectSpot>();

	internal ObjectSpot Rite;

	internal List<StampPiece> Stamp;

	internal float Top;

	internal float StampTop;

	internal int Tier;

	internal bool Boss;

	internal float Protect;

	internal string Name = "";

	internal Land Ground;

	internal bool RealTerrain;

	internal readonly List<StampPiece> Real = new List<StampPiece>();

	internal bool Frozen;
}
