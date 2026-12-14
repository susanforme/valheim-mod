using System;
using Jotunn;
using Jotunn.Managers;
using UnityEngine;

namespace AllInOne.TerrainTools;

internal sealed class PondFish : MonoBehaviour
{
	private const string BundleName = "mm_pond_fish";

	private const string PrefabName = "mm_pond_fish_swimming";

	internal const int Count = 3;

	private const float RangeFraction = 0.75f;

	private const float Clearance = 0.2f;

	private const int PointTries = 8;

	private const float SwimDepth = 0.3f;

	private const float LegTime = 6f;

	private const float WiggleAngle = 8f;

	private const float WiggleRate = 9f;

	private const float BobHeight = 0.05f;

	private static readonly Quaternion ModelForward = Quaternion.Euler(0f, 90f, 0f);

	private static readonly int TerrainMask = LayerMask.GetMask("terrain");

	private static GameObject _prefab;

	private PondWater _pond;

	private int _seed;

	private double _start;

	private float _height;

	private float _offset;

	private float _heading;

	private int _leg = int.MinValue;

	private readonly Vector3[] _points = new Vector3[4];

	private static double Now
	{
		get
		{
			if (!(ZNet.instance != null))
			{
				return Time.timeAsDouble;
			}
			return ZNet.instance.GetTimeSeconds();
		}
	}

	internal static GameObject Prefab()
	{
		if (_prefab != null)
		{
			return _prefab;
		}
		GameObject gameObject = ((LandscapeTools.dirtyhoe != null) ? LandscapeTools.dirtyhoe.LoadAsset<GameObject>("mm_pond_fish") : null);
		if (gameObject == null)
		{
			AllInOnePlugin.Log.LogWarning("Could not find the fish \"mm_pond_fish\" in the asset bundle; ponds will have no fish.");
			return null;
		}
		_prefab = PrefabManager.Instance.CreateClonedPrefab("mm_pond_fish_swimming", gameObject);
		if (_prefab == null)
		{
			return null;
		}
		WearNTear[] componentsInChildren = _prefab.GetComponentsInChildren<WearNTear>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren[i]);
		}
		Piece[] componentsInChildren2 = _prefab.GetComponentsInChildren<Piece>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren2[i]);
		}
		ZNetView[] componentsInChildren3 = _prefab.GetComponentsInChildren<ZNetView>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren3[i]);
		}
		Collider[] componentsInChildren4 = _prefab.GetComponentsInChildren<Collider>(includeInactive: true);
		for (int i = 0; i < componentsInChildren4.Length; i++)
		{
			UnityEngine.Object.DestroyImmediate(componentsInChildren4[i]);
		}
		return _prefab;
	}

	internal static void Spawn(PondWater pond, float level, float floor, int seed, double start)
	{
		GameObject gameObject = Prefab();
		if (!(gameObject == null))
		{
			float num = Mathf.Max(level - 0.3f, Mathf.Lerp(floor, level, 0.5f));
			Vector3 position = pond.transform.position;
			for (int i = 0; i < 3; i++)
			{
				PondFish pondFish = UnityEngine.Object.Instantiate(gameObject, new Vector3(position.x, num, position.z), ModelForward, pond.transform).AddComponent<PondFish>();
				pondFish._pond = pond;
				pondFish._seed = seed * 31 + i * 7919;
				pondFish._start = start;
				pondFish._height = num;
				pondFish._offset = (float)i * 2.1f;
				pondFish._heading = Hash01(pondFish._seed, 0, 0) * 360f;
				pondFish.Swim();
			}
		}
	}

	private static float Hash01(int seed, int leg, int salt)
	{
		int num = (seed * -1640531535) ^ (leg * -2048144777) ^ (salt * -1028477379);
		int num2 = (num ^ (num >>> 15)) * 739982445;
		int num3 = (num2 ^ (num2 >>> 12)) * 695872825;
		return (float)(uint)((num3 ^ (num3 >>> 15)) & 0xFFFFFF) / 16777216f;
	}

	private Vector3 Point(int leg)
	{
		Vector3 position = _pond.transform.position;
		if (leg <= 0)
		{
			return position;
		}
		for (int i = 0; i < 8; i++)
		{
			float f = Hash01(_seed, leg, i * 2) * (float)Math.PI * 2f;
			Vector3 vector = new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f));
			Vector3 result = position + vector * (Mathf.Lerp(0.2f, 1f, Hash01(_seed, leg, i * 2 + 1)) * _pond.InnerEdge(vector) * 0.75f);
			if (!Physics.Raycast(new Vector3(result.x, _height + 5f, result.z), Vector3.down, out var hitInfo, 20f, TerrainMask) || hitInfo.point.y <= _height - 0.2f)
			{
				return result;
			}
		}
		return position;
	}

	private static Vector3 CatmullRom(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
	{
		return 0.5f * (2f * p1 + (p2 - p0) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (t * t) + (3f * p1 - p0 - 3f * p2 + p3) * (t * t * t));
	}

	private static Vector3 CatmullRomSlope(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
	{
		return 0.5f * (p2 - p0 + (2f * p0 - 5f * p1 + 4f * p2 - p3) * (2f * t) + (3f * p1 - p0 - 3f * p2 + p3) * (3f * t * t));
	}

	private void Update()
	{
		Swim();
	}

	private void Swim()
	{
		if (_pond == null)
		{
			return;
		}
		double num = Math.Max(0.0, Now - _start);
		int num2 = (int)Math.Floor(num / 6.0);
		float t = (float)(num / 6.0 - (double)num2);
		if (num2 != _leg)
		{
			_leg = num2;
			for (int i = 0; i < _points.Length; i++)
			{
				_points[i] = Point(num2 - 1 + i);
			}
		}
		Vector3 vector = CatmullRom(_points[0], _points[1], _points[2], _points[3], t);
		Vector3 vector2 = CatmullRomSlope(_points[0], _points[1], _points[2], _points[3], t);
		vector2.y = 0f;
		if (vector2.sqrMagnitude > 0.0001f)
		{
			_heading = Mathf.Atan2(vector2.x, vector2.z) * 57.29578f;
		}
		Vector3 position = _pond.transform.position;
		Vector3 offset = new Vector3(vector.x - position.x, 0f, vector.z - position.z);
		float num3 = _pond.InnerEdge(offset) * 0.75f;
		if (offset.magnitude > num3)
		{
			offset = offset.normalized * num3;
		}
		double num4 = (num + (double)_offset) * 9.0;
		float num5 = Mathf.Sin((float)(num4 % (Math.PI * 2.0)));
		float num6 = Mathf.Sin((float)(num4 * 0.13 % (Math.PI * 2.0)));
		base.transform.position = new Vector3(position.x + offset.x, _height + num6 * 0.05f, position.z + offset.z);
		base.transform.rotation = Quaternion.Euler(0f, _heading + num5 * 8f, 0f) * ModelForward;
	}
}
