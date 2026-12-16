using System;
using System.Collections;
using System.Collections.Generic;
using ImmersiveTrader.Quests;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderWalk : MonoBehaviour
{
	private enum Trip
	{
		None,
		Bench,
		Cauldron,
		Fire
	}

	internal const float StopNearPlayer = 3f;

	internal const float PauseMin = 3f;

	internal const float PauseMax = 8f;

	internal const float UseStayMin = 5f;

	internal const float UseStayMax = 10f;

	internal const float EveryMin = 120f;

	internal const float EveryMax = 240f;

	internal const float SitFor = 30f;

	private const int CauldronUse = 3;

	private const int Sitting = 10;

	private const float FloorTolerance = 0.35f;

	private const float Below = 1.6f;

	private const float StepUp = 0.65f;

	private const float Clearance = 0.1f;

	private const float UseReach = 1.4f;

	private const float UseGap = 0.35f;

	private const float SeatReach = 1.6f;

	private const float FireReach = 2.5f;

	private const float HardRadius = 40f;

	private const float MapEvery = 90f;

	private const string PoseKey = "IT_walk_pose";

	private const string TalkRpc = "IT_WalkTalk";

	public bool GoesOut;

	private static int _solid;

	private static int _solidAndBodies;

	private static int _ground;

	private ZNetView? _view;

	private Vector3 _home;

	private bool _homeSet;

	private float _speed = 1.6f;

	private float _turnSpeed = 300f;

	private float _radius = 0.4f;

	private float _height = 1.85f;

	private float _cell = 1f;

	private float _reach = 16f;

	private int _side;

	private float[]? _spot;

	private float[]? _top;

	private bool[]? _inside;

	private bool[]? _east;

	private bool[]? _north;

	private bool[]? _ne;

	private bool[]? _nw;

	private bool _mapping;

	private float _nextMap;

	private int _mapMark;

	private bool _mapEmpty;

	private readonly List<Vector3> _path = new List<Vector3>();

	private readonly List<float> _lift = new List<float>();

	private int _leg;

	private Trip _trip;

	private Vector3 _stationAt;

	private Vector3 _useSpot;

	private Vector3 _backTo;

	private bool _stepIn;

	private bool _stepBack;

	private TraderSeatMarker? _seat;

	private TraderSeatMarker? _goalSeat;

	private Vector3 _standAt;

	private float _pauseUntil;

	private float _nextBench;

	private float _nextCauldron;

	private float _nextFire;

	private float _nextCheck;

	private float _faceUntil;

	private float _useAt;

	private float _sitUntil;

	private int _usePose;

	private Vector3 _face;

	private bool _held;

	private bool _walkOff;

	private bool _wasOwner;

	private int _lost;

	private readonly HashSet<string> _said = new HashSet<string>();

	private int _homeVersion;

	private Animator? _animator;

	private AnimationEffect? _effect;

	private bool _hasSpeed;

	private bool _hasGround;

	private bool _hasCrafting;

	private float _nextFind;

	private float _shown;

	private float _talkSince;

	private float _nextSeatLook;

	private int _shownPose;

	private string _sitAnimation = string.Empty;

	private Vector3 _last;

	private static readonly Vector3[] Sides = new Vector3[4]
	{
		Vector3.right,
		Vector3.left,
		Vector3.forward,
		Vector3.back
	};

	private static readonly int[] Dx = new int[8] { 1, -1, 0, 0, 1, -1, 1, -1 };

	private static readonly int[] Dz = new int[8] { 0, 0, 1, -1, 1, 1, -1, -1 };

	private TraderCampBlueprint? _camp;

	internal bool IsSitting => Pose == 10;

	internal bool IsMoving => _shown > 0.2f;

	private ZDO? Zdo
	{
		get
		{
			if (!(_view != null) || !_view.IsValid())
			{
				return null;
			}
			return _view.GetZDO();
		}
	}

	private int Pose => Zdo?.GetInt("IT_walk_pose") ?? 0;

	private void SetPose(int pose)
	{
		if (!(_view == null) && _view.IsValid() && _view.IsOwner() && Pose != pose)
		{
			_view.GetZDO().Set("IT_walk_pose", pose);
		}
	}

	public void SetHomePosition(Vector3 home)
	{
		if (!_homeSet || !((home - _home).sqrMagnitude < 0.01f))
		{
			_home = home;
			_homeSet = true;
			_homeVersion++;
			_spot = null;
			_nextMap = 0f;
			Drop();
		}
	}

	private void Drop()
	{
		_path.Clear();
		_lift.Clear();
		_leg = 0;
		_trip = Trip.None;
		_seat = null;
		_goalSeat = null;
		_useAt = 0f;
		_faceUntil = 0f;
		_held = false;
		_walkOff = false;
		_stepIn = false;
		_stepBack = false;
		SetPose(0);
	}

	private void Awake()
	{
		_view = GetComponent<ZNetView>();
		if (_solid == 0)
		{
			_solid = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "vehicle");
			_solidAndBodies = _solid | LayerMask.GetMask("character", "character_net");
			_ground = _solid | LayerMask.GetMask("terrain");
		}
		if (GoesOut)
		{
			_cell = 0.5f;
			_reach = 20f;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Player");
		Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character != null)
		{
			_speed = character.m_walkSpeed;
			_turnSpeed = character.m_turnSpeed;
		}
		CapsuleCollider capsuleCollider = ((prefab != null) ? prefab.GetComponent<CapsuleCollider>() : null);
		if (capsuleCollider != null)
		{
			_radius = capsuleCollider.radius;
			_height = capsuleCollider.height;
		}
		_last = transform.position;
		_nextBench = Time.time + UnityEngine.Random.Range(120f, 240f);
		_nextCauldron = Time.time + UnityEngine.Random.Range(120f, 240f);
		_nextFire = Time.time + UnityEngine.Random.Range(120f, 240f);
	}

	private void Start()
	{
		if (GoesOut && _view != null && _view.GetZDO() != null)
		{
			_view.Register<bool>("IT_WalkTalk", RPC_Talk);
		}
	}

	private static Vector3 Flat(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	private void Update()
	{
		Look();
		if (_view != null && (!_view.IsValid() || !_view.IsOwner()))
		{
			_wasOwner = false;
			return;
		}
		if (!_wasOwner)
		{
			_wasOwner = true;
			Drop();
		}
		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f || !_homeSet)
		{
			return;
		}
		Vector3 position = transform.position;
		if (Time.time >= _nextCheck)
		{
			_nextCheck = Time.time + 2f;
			if (Vector3.Distance(position, _home) > 40f)
			{
				transform.position = _home;
				Drop();
				return;
			}
		}
		if (!_mapping && (_spot == null || Time.time >= _nextMap))
		{
			if (_spot != null && !_mapEmpty && Mark() == _mapMark)
			{
				_nextMap = Time.time + 90f;
			}
			else
			{
				StartCoroutine(MakeMap());
			}
		}
		if (_seat != null)
		{
			if (Time.time >= _sitUntil || _seat.Point == null)
			{
				StandUp();
				_pauseUntil = Time.time + 1.5f;
			}
			return;
		}
		if (_held)
		{
			if (Player.GetClosestPlayer(position, 8f) != null)
			{
				return;
			}
			_held = false;
			_walkOff = true;
		}
		bool flag = Player.GetClosestPlayer(position, 3f) != null;
		if (_walkOff && !flag)
		{
			_walkOff = false;
		}
		if (!_walkOff)
		{
			GameObject activeNpc = NativeTraderWindow.ActiveNpc;
			if (flag || (activeNpc != null && (activeNpc == gameObject || activeNpc.transform.IsChildOf(transform))))
			{
				_useAt = 0f;
				SetPose(0);
				return;
			}
		}
		if (Time.time < _faceUntil)
		{
			Vector3 vector = Flat(_face) - Flat(position);
			if (vector.sqrMagnitude > 0.01f)
			{
				transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vector.normalized), _turnSpeed * deltaTime);
			}
		}
		if (_useAt > 0f && Time.time >= _useAt)
		{
			_useAt = 0f;
			SetPose(_usePose);
		}
		if (Time.time < _pauseUntil)
		{
			return;
		}
		if (Pose != 0)
		{
			SetPose(0);
			_pauseUntil = Time.time + 0.8f;
		}
		else if (_stepIn)
		{
			if (Glide(_useSpot, deltaTime))
			{
				_stepIn = false;
				_stepBack = true;
				_face = _stationAt;
				_faceUntil = Time.time + 1.5f;
				_useAt = Time.time + 0.7f;
				_pauseUntil = _useAt + UnityEngine.Random.Range(5f, 10f);
			}
		}
		else if (_stepBack)
		{
			if (Glide(_backTo, deltaTime))
			{
				_stepBack = false;
			}
		}
		else
		{
			if (_spot == null)
			{
				return;
			}
			if (_leg >= _path.Count)
			{
				_path.Clear();
				_lift.Clear();
				_leg = 0;
				_trip = Trip.None;
				if (!_walkOff)
				{
					PickTrip(position);
				}
				if (_trip == Trip.None && !PathToAnySpot(position))
				{
					_pauseUntil = Time.time + 2f;
					if (GoesOut && !FloorAt(position, out var _) && ++_lost >= 10)
					{
						_lost = 0;
						transform.position = _home;
					}
					return;
				}
				_lost = 0;
			}
			if (!Walk(_path[_leg], _lift[_leg], deltaTime, out var blocked))
			{
				if (blocked)
				{
					_path.Clear();
					_lift.Clear();
					_leg = 0;
					_trip = Trip.None;
					_pauseUntil = Time.time + 1f;
				}
			}
			else
			{
				if (++_leg < _path.Count)
				{
					return;
				}
				switch (_trip)
				{
				case Trip.Bench:
				case Trip.Cauldron:
					_usePose = ((_trip == Trip.Bench) ? 2 : 3);
					_backTo = transform.position;
					_stepIn = true;
					break;
				case Trip.Fire:
					if (_goalSeat != null && _goalSeat.Point != null)
					{
						SitDown(_goalSeat);
					}
					break;
				default:
					_pauseUntil = Time.time + UnityEngine.Random.Range(3f, 8f);
					break;
				}
				_trip = Trip.None;
			}
		}
	}

	private void PickTrip(Vector3 pos)
	{
		Trip trip = Trip.None;
		float num = Time.time;
		if (_nextBench <= num)
		{
			num = _nextBench;
			trip = Trip.Bench;
		}
		if (GoesOut && _nextCauldron <= num)
		{
			num = _nextCauldron;
			trip = Trip.Cauldron;
		}
		if (GoesOut && _nextFire <= num)
		{
			trip = Trip.Fire;
		}
		bool flag = false;
		switch (trip)
		{
		case Trip.Bench:
			_nextBench = Time.time + UnityEngine.Random.Range(120f, 240f);
			flag = PathToStation(pos, "IT_BlacksmithTailorTable", "Traders bench");
			break;
		case Trip.Cauldron:
			_nextCauldron = Time.time + UnityEngine.Random.Range(120f, 240f);
			flag = PathToStation(pos, "piece_cauldron", "cauldron");
			break;
		case Trip.Fire:
			_nextFire = Time.time + UnityEngine.Random.Range(120f, 240f);
			flag = PathToFire(pos);
			break;
		}
		if (flag)
		{
			_trip = trip;
		}
	}

	private bool Walk(Vector3 point, float lift, float dt, out bool blocked)
	{
		blocked = false;
		Vector3 position = transform.position;
		Vector3 vector = Flat(point) - Flat(position);
		float magnitude = vector.magnitude;
		if (magnitude < 0.08f)
		{
			return true;
		}
		Vector3 vector2 = vector / magnitude;
		transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vector2), _turnSpeed * dt);
		float num = 1f - Mathf.Clamp01(Vector3.Angle(Flat(transform.forward), vector2) / 45f);
		if (num <= 0f)
		{
			return false;
		}
		float num2 = Mathf.Min(magnitude, _speed * num * dt);
		Vector3 vector3 = position + vector2 * num2;
		Vector3 feet = new Vector3(position.x, GoesOut ? Mathf.Max(position.y, lift) : position.y, position.z);
		if (!Surface(vector3, out var y) || Mathf.Abs(y - position.y) > 0.84999996f || Hit(feet, vector2, num2 + 0.1f, _radius, _solidAndBodies))
		{
			blocked = true;
			return false;
		}
		vector3.y = (GoesOut ? Mathf.MoveTowards(position.y, y, 2.5f * dt) : y);
		transform.position = vector3;
		return magnitude - num2 < 0.08f;
	}

	private bool Glide(Vector3 point, float dt)
	{
		Vector3 position = transform.position;
		Vector3 vector = Flat(point) - Flat(position);
		float magnitude = vector.magnitude;
		if (magnitude < 0.04f)
		{
			return true;
		}
		Vector3 vector2 = vector / magnitude;
		transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(vector2), _turnSpeed * dt);
		if (Vector3.Angle(Flat(transform.forward), vector2) > 45f)
		{
			return false;
		}
		float num = Mathf.Min(magnitude, _speed * dt);
		Vector3 position2 = position + vector2 * num;
		position2.y = Mathf.MoveTowards(position.y, point.y, 2.5f * dt);
		transform.position = position2;
		return magnitude - num < 0.04f;
	}

	private void SitDown(TraderSeatMarker seat)
	{
		_standAt = transform.position;
		_seat = seat;
		_sitUntil = Time.time + 30f;
		Ignore(Whole(seat));
		SetPose(10);
		Say("sat", "sits down on the chair by the campfire");
	}

	private void StandUp()
	{
		_seat = null;
		SetPose(0);
		transform.position = _standAt;
		Rigidbody component = GetComponent<Rigidbody>();
		if (component != null)
		{
			component.position = _standAt;
			component.linearVelocity = Vector3.zero;
		}
	}

	private void LateUpdate()
	{
		if (!(_seat == null) && !(_seat.Point == null) && !(_view == null) && _view.IsValid() && _view.IsOwner())
		{
			transform.SetPositionAndRotation(_seat.Point.position, _seat.Point.rotation);
			Rigidbody component = GetComponent<Rigidbody>();
			if (component != null)
			{
				component.position = _seat.Point.position;
				component.linearVelocity = Vector3.zero;
			}
		}
	}

	private static Component Whole(TraderSeatMarker seat)
	{
		CampEditablePiece componentInParent = seat.GetComponentInParent<CampEditablePiece>();
		if (!(componentInParent != null))
		{
			return seat;
		}
		return componentInParent;
	}

	private void Ignore(Component thing)
	{
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		Collider[] componentsInChildren2 = thing.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren2)
		{
			Collider[] array = componentsInChildren;
			foreach (Collider collider2 in array)
			{
				if (collider != null && collider2 != null)
				{
					Physics.IgnoreCollision(collider2, collider, ignore: true);
				}
			}
		}
	}

	internal void AskedUp()
	{
		if (GoesOut && !(_view == null) && _view.IsValid())
		{
			if (IsSitting || _talkSince > 0f)
			{
				_talkSince = Time.time;
			}
			_view.InvokeRPC("IT_WalkTalk", true);
		}
	}

	private void RPC_Talk(long sender, bool talking)
	{
		if (_view == null || !_view.IsValid() || !_view.IsOwner())
		{
			return;
		}
		if (talking)
		{
			_walkOff = false;
			if (!(_seat == null))
			{
				StandUp();
				_held = true;
			}
		}
		else if (_held)
		{
			_held = false;
			_walkOff = true;
			_path.Clear();
			_lift.Clear();
			_leg = 0;
			_trip = Trip.None;
			_pauseUntil = Time.time + 0.5f;
		}
	}

	private static string Kind(Collider c)
	{
		CampEditablePiece componentInParent = c.GetComponentInParent<CampEditablePiece>();
		if (!(componentInParent != null))
		{
			return string.Empty;
		}
		return componentInParent.Prefab;
	}

	private static bool Named(string prefab, string word)
	{
		return prefab.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0;
	}

	private static bool FloorKind(string prefab)
	{
		if (!Named(prefab, "floor") && !Named(prefab, "rug"))
		{
			return Named(prefab, "carpet");
		}
		return true;
	}

	private bool Passed(Collider c)
	{
		if (!(c == null) && !c.transform.IsChildOf(transform))
		{
			return c.GetComponentInParent<ItemDrop>() != null;
		}
		return true;
	}

	private Collider? FirstUnder(Vector3 p, float length, int mask, out float at)
	{
		Vector3 origin = new Vector3(p.x, _home.y + 0.9f, p.z);
		Collider result = null;
		float num = float.MaxValue;
		at = 0f;
		RaycastHit[] array = Physics.RaycastAll(origin, Vector3.down, length, mask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!Passed(raycastHit.collider) && !(raycastHit.distance >= num))
			{
				num = raycastHit.distance;
				result = raycastHit.collider;
				at = raycastHit.point.y;
			}
		}
		return result;
	}

	private bool FloorAt(Vector3 p, out float y)
	{
		y = 0f;
		Collider collider = FirstUnder(p, 1.6f, _solid, out var at);
		if (collider == null || !FloorKind(Kind(collider)) || Mathf.Abs(at - _home.y) > 0.35f)
		{
			return false;
		}
		y = at + 0.02f;
		return true;
	}

	private bool Surface(Vector3 p, out float y)
	{
		if (FloorAt(p, out y))
		{
			return true;
		}
		if (!GoesOut)
		{
			return false;
		}
		Collider collider = FirstUnder(p, 2.6f, _ground, out var at);
		if (collider == null || at > _home.y + 0.35f || at < _home.y - 1.6f)
		{
			return false;
		}
		bool flag = collider.GetComponentInParent<Heightmap>() != null;
		string prefab = Kind(collider);
		if (!flag && !FloorKind(prefab) && !Named(prefab, "stair"))
		{
			return false;
		}
		y = at + (flag ? QuestSnow.Over(p.x, p.z) : 0.02f);
		return true;
	}

	private bool InWay(Collider c, float feet)
	{
		if (Passed(c) || c.GetComponentInParent<Heightmap>() != null)
		{
			return false;
		}
		string prefab = Kind(c);
		if (GoesOut && Named(prefab, "stair"))
		{
			return false;
		}
		if (FloorKind(prefab))
		{
			return !(c.bounds.max.y < feet + 0.25f);
		}
		return true;
	}

	private bool Hit(Vector3 feet, Vector3 dir, float length, float radius, int mask)
	{
		Vector3 point = feet + Vector3.up * (radius + 0.08f);
		Vector3 point2 = feet + Vector3.up * Mathf.Max(radius + 0.1f, _height - radius);
		RaycastHit[] array = Physics.CapsuleCastAll(point, point2, radius, dir, length, mask, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if ((!(raycastHit.distance <= 0f) || !(raycastHit.point == Vector3.zero)) && InWay(raycastHit.collider, feet.y))
			{
				return true;
			}
		}
		return false;
	}

	private bool Fits(Vector3 p, out float y, out float top, out bool inside)
	{
		float num = _radius + 0.1f;
		top = 0f;
		inside = FloorAt(p, out y);
		if (inside)
		{
			Vector3[] sides = Sides;
			foreach (Vector3 vector in sides)
			{
				if (!FloorAt(p + vector * num, out var _))
				{
					inside = false;
					break;
				}
			}
		}
		if (inside)
		{
			top = y;
		}
		else
		{
			if (!GoesOut || !Surface(p, out y))
			{
				return false;
			}
			top = y;
			Vector3[] sides = Sides;
			foreach (Vector3 vector2 in sides)
			{
				if (!Surface(p + vector2 * num, out var y3) || Mathf.Abs(y3 - y) > 0.65f)
				{
					return false;
				}
				top = Mathf.Max(top, y3);
			}
		}
		Vector3 point = new Vector3(p.x, top + num + 0.08f, p.z);
		Vector3 point2 = new Vector3(p.x, Mathf.Max(top + num + 0.1f, y + _height - num), p.z);
		Collider[] array = Physics.OverlapCapsule(point, point2, num, _solid, QueryTriggerInteraction.Ignore);
		foreach (Collider c in array)
		{
			if (InWay(c, top))
			{
				return false;
			}
		}
		return true;
	}

	private bool Free(Vector3 a, Vector3 b, float lift, bool floorOnly)
	{
		Vector3 vector = Flat(b) - Flat(a);
		float magnitude = vector.magnitude;
		if (magnitude < 0.01f)
		{
			return true;
		}
		Vector3 vector2 = vector / magnitude;
		float num = a.y;
		float num2 = (GoesOut ? 0.25f : 0.35f);
		for (float num3 = num2; num3 < magnitude; num3 += num2)
		{
			if (floorOnly)
			{
				if (!FloorAt(a + vector2 * num3, out var _))
				{
					return false;
				}
				continue;
			}
			if (!Surface(a + vector2 * num3, out var y2) || Mathf.Abs(y2 - num) > 0.65f)
			{
				return false;
			}
			num = y2;
		}
		return !Hit(new Vector3(a.x, lift, a.z), vector2, magnitude, _radius, _solid);
	}

	private Vector3 SpotAt(int x, int z, float y)
	{
		return new Vector3(_home.x + (float)(x - _side / 2) * _cell, y, _home.z + (float)(z - _side / 2) * _cell);
	}

	private Vector3 SpotOf(int i)
	{
		return SpotAt(i % _side, i / _side, _spot[i]);
	}

	private int Mark()
	{
		int num = 0;
		Collider[] array = Physics.OverlapSphere(_home, _reach, _solid, QueryTriggerInteraction.Ignore);
		foreach (Collider collider in array)
		{
			if (!collider.transform.IsChildOf(transform))
			{
				Vector3 center = collider.bounds.center;
				num += (Mathf.RoundToInt(center.x * 10f) * 73856093) ^ (Mathf.RoundToInt(center.y * 10f) * 19349663) ^ (Mathf.RoundToInt(center.z * 10f) * 83492791);
			}
		}
		int num2 = Mathf.RoundToInt(_reach);
		int num3 = 0;
		for (int j = -num2; j <= num2; j++)
		{
			for (int k = -num2; k <= num2; k++)
			{
				num3++;
				if (Heightmap.GetHeight(_home + new Vector3(k, 0f, j), out var height))
				{
					num += Mathf.RoundToInt(height * 10f) * num3;
				}
			}
		}
		return num;
	}

	private IEnumerator MakeMap()
	{
		_mapping = true;
		int version = _homeVersion;
		if (_spot == null)
		{
			yield return new WaitForSeconds(6f);
		}
		int mark = Mark();
		int side = Mathf.RoundToInt(_reach * 2f / _cell) + 1;
		float[] spot = new float[side * side];
		float[] top = new float[side * side];
		bool[] inside = new bool[side * side];
		bool[] east = new bool[side * side];
		bool[] north = new bool[side * side];
		bool[] ne = new bool[side * side];
		bool[] nw = new bool[side * side];
		int work = 0;
		int spots = 0;
		int floor = 0;
		float half = (float)(side / 2) * _cell;
		for (int z = 0; z < side; z++)
		{
			for (int x = 0; x < side; x++)
			{
				int num = z * side + x;
				Vector3 vector = new Vector3(_home.x - half + (float)x * _cell, _home.y, _home.z - half + (float)z * _cell);
				spot[num] = float.NaN;
				if (Flat(vector - _home).magnitude > _reach)
				{
					continue;
				}
				if (Fits(vector, out var y, out var top2, out var inside2))
				{
					spot[num] = y;
					top[num] = top2;
					inside[num] = inside2;
					spots++;
					if (inside2)
					{
						floor++;
					}
				}
				int num2 = work + 1;
				work = num2;
				if (num2 % 30 == 0)
				{
					yield return null;
				}
			}
		}
		_side = side;
		for (int z = 0; z < side; z++)
		{
			for (int x = 0; x < side; x++)
			{
				int i = z * side + x;
				Vector3 a;
				if (!float.IsNaN(spot[i]))
				{
					a = SpotAt(x, z, spot[i]);
					if (x + 1 < side)
					{
						east[i] = Way(i + 1, x + 1, z);
					}
					if (z + 1 < side)
					{
						north[i] = Way(i + side, x, z + 1);
					}
					if (x + 1 < side && z + 1 < side)
					{
						ne[i] = Way(i + side + 1, x + 1, z + 1);
					}
					if (x > 0 && z + 1 < side)
					{
						nw[i] = Way(i + side - 1, x - 1, z + 1);
					}
					int num2 = work + 1;
					work = num2;
					if (num2 % 12 == 0)
					{
						yield return null;
					}
				}
				bool Way(int n, int nx, int nz)
				{
					if (!float.IsNaN(spot[n]))
					{
						return Free(a, SpotAt(nx, nz, spot[n]), Mathf.Max(top[i], top[n]), inside[i] && inside[n]);
					}
					return false;
				}
			}
		}
		_mapping = false;
		if (version == _homeVersion)
		{
			_spot = spot;
			_top = top;
			_inside = inside;
			_east = east;
			_north = north;
			_ne = ne;
			_nw = nw;
			_mapMark = mark;
			_mapEmpty = spots == 0;
			_nextMap = Time.time + ((spots == 0) ? 10f : 90f);
			if (spots > 0)
			{
				Say("map", $"{floor} spot(s) on the ground floor and {spots - floor} out of it within {_reach:0} m of the place ({_home.x:0.0}, {_home.y:0.0}, {_home.z:0.0})");
			}
		}
	}

	private bool Linked(int i, int dx, int dz)
	{
		if (_east == null || _north == null || _ne == null || _nw == null)
		{
			return false;
		}
		if (dz == 0)
		{
			if (dx <= 0)
			{
				return _east[i - 1];
			}
			return _east[i];
		}
		if (dx == 0)
		{
			if (dz <= 0)
			{
				return _north[i - _side];
			}
			return _north[i];
		}
		if (dz > 0)
		{
			if (dx <= 0)
			{
				return _nw[i];
			}
			return _ne[i];
		}
		if (dx <= 0)
		{
			return _ne[i - _side - 1];
		}
		return _nw[i - _side + 1];
	}

	private bool Spread(Vector3 pos, bool @out, out Dictionary<int, int> from, out List<int> order)
	{
		from = new Dictionary<int, int>();
		order = new List<int>();
		if (_spot == null || _top == null || _inside == null)
		{
			return false;
		}
		int num = Mathf.RoundToInt((pos.x - _home.x) / _cell) + _side / 2;
		int num2 = Mathf.RoundToInt((pos.z - _home.z) / _cell) + _side / 2;
		int num3 = -1;
		float num4 = float.MaxValue;
		int num5 = (GoesOut ? 3 : 2);
		for (int i = num2 - num5; i <= num2 + num5; i++)
		{
			for (int j = num - num5; j <= num + num5; j++)
			{
				if (j < 0 || i < 0 || j >= _side || i >= _side)
				{
					continue;
				}
				int num6 = i * _side + j;
				if (!float.IsNaN(_spot[num6]) && (@out || _inside[num6]))
				{
					Vector3 vector = SpotAt(j, i, _spot[num6]);
					float sqrMagnitude = Flat(vector - pos).sqrMagnitude;
					if (!(sqrMagnitude >= num4) && (!(sqrMagnitude > 0.02f) || Free(new Vector3(pos.x, GoesOut ? pos.y : _spot[num6], pos.z), vector, GoesOut ? Mathf.Max(pos.y, _top[num6]) : _spot[num6], !@out)))
					{
						num4 = sqrMagnitude;
						num3 = num6;
					}
				}
			}
		}
		if (num3 < 0)
		{
			return false;
		}
		Queue<int> queue = new Queue<int>();
		queue.Enqueue(num3);
		from[num3] = -1;
		while (queue.Count > 0)
		{
			int num7 = queue.Dequeue();
			order.Add(num7);
			int num8 = num7 % _side;
			int num9 = num7 / _side;
			for (int k = 0; k < 8; k++)
			{
				int num10 = num8 + Dx[k];
				int num11 = num9 + Dz[k];
				if (num10 >= 0 && num11 >= 0 && num10 < _side && num11 < _side)
				{
					int num12 = num11 * _side + num10;
					if (!from.ContainsKey(num12) && !float.IsNaN(_spot[num12]) && (@out || _inside[num12]) && Linked(num7, Dx[k], Dz[k]))
					{
						from[num12] = num7;
						queue.Enqueue(num12);
					}
				}
			}
		}
		return true;
	}

	private void SetPath(Vector3 pos, Dictionary<int, int> from, int goal, bool @out)
	{
		List<int> list = new List<int>();
		for (int num = goal; num >= 0; num = from[num])
		{
			list.Add(num);
		}
		list.Reverse();
		_path.Clear();
		_lift.Clear();
		_leg = 0;
		Vector3 a = new Vector3(pos.x, GoesOut ? pos.y : _spot[list[0]], pos.z);
		float a2 = (GoesOut ? pos.y : _spot[list[0]]);
		int num2 = 0;
		while (num2 < list.Count)
		{
			int num3 = num2;
			for (int num4 = list.Count - 1; num4 > num2; num4--)
			{
				int num5 = list[num4];
				if (Free(a, SpotOf(num5), Mathf.Max(a2, _top[num5]), !@out))
				{
					num3 = num4;
					break;
				}
			}
			int num6 = list[num3];
			_path.Add(SpotOf(num6));
			_lift.Add(Mathf.Max(a2, _top[num6]));
			a = SpotOf(num6);
			a2 = _top[num6];
			num2 = num3 + 1;
		}
	}

	private bool PathToAnySpot(Vector3 pos)
	{
		if (!GoesOut)
		{
			return PathToFloorSpot(pos, @out: false);
		}
		if (FloorAt(pos, out var _) && PathToFloorSpot(pos, @out: false))
		{
			return true;
		}
		return PathToFloorSpot(pos, @out: true);
	}

	private bool PathToFloorSpot(Vector3 pos, bool @out)
	{
		if (!Spread(pos, @out, out Dictionary<int, int> from, out List<int> order))
		{
			return false;
		}
		List<int> list = order.FindAll((int i) => _inside[i] && from[i] >= 0);
		if (list.Count == 0)
		{
			return false;
		}
		for (int num = 0; num < 12; num++)
		{
			int num2 = list[UnityEngine.Random.Range(0, list.Count)];
			if (!(Flat(SpotOf(num2) - pos).magnitude < 2f) || num >= 11)
			{
				SetPath(pos, from, num2, @out);
				return _path.Count > 0;
			}
		}
		return false;
	}

	private bool PathTo(Vector3 pos, Dictionary<int, int> from, int goal)
	{
		Vector3 vector = SpotOf(goal);
		if (from[goal] < 0 && Flat(vector - pos).magnitude < 0.1f)
		{
			_path.Clear();
			_lift.Clear();
			_leg = 0;
			_path.Add(vector);
			_lift.Add(_top[goal]);
			return true;
		}
		SetPath(pos, from, goal, GoesOut);
		return _path.Count > 0;
	}

	private static Bounds Body(Component piece)
	{
		bool flag = false;
		Bounds result = new Bounds(piece.transform.position, Vector3.zero);
		Collider[] componentsInChildren = piece.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				if (!flag)
				{
					result = collider.bounds;
					flag = true;
				}
				else
				{
					result.Encapsulate(collider.bounds);
				}
			}
		}
		return result;
	}

	private static bool WallBetween(Vector3 a, Vector3 b)
	{
		RaycastHit[] array = Physics.RaycastAll(a, (b - a).normalized, Vector3.Distance(a, b), _solid, QueryTriggerInteraction.Ignore);
		foreach (RaycastHit raycastHit in array)
		{
			if (Named(Kind(raycastHit.collider), "wall"))
			{
				return true;
			}
		}
		return false;
	}

	private bool PathToStation(Vector3 pos, string prefab, string what)
	{
		CampEditablePiece campEditablePiece = null;
		float num = float.MaxValue;
		CampEditablePiece[] array = CampPieces();
		foreach (CampEditablePiece campEditablePiece2 in array)
		{
			if (campEditablePiece2 == null || !campEditablePiece2.gameObject.activeInHierarchy || campEditablePiece2.Prefab != prefab)
			{
				continue;
			}
			Vector3 position = campEditablePiece2.transform.position;
			if (!(Mathf.Abs(position.y - _home.y) > 1.5f))
			{
				float sqrMagnitude = Flat(position - _home).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					campEditablePiece = campEditablePiece2;
				}
			}
		}
		if (campEditablePiece == null || num > (_reach + 2f) * (_reach + 2f))
		{
			Say("no " + what, "does not go to the " + what + ": none stands on the ground floor of the house");
			return false;
		}
		if (!Spread(pos, GoesOut, out Dictionary<int, int> from, out List<int> order))
		{
			return false;
		}
		Bounds bounds = Body(campEditablePiece);
		Collider[] solid = Array.FindAll(campEditablePiece.GetComponentsInChildren<Collider>(), (Collider c) => !c.isTrigger);
		int num2 = -1;
		int num3 = 0;
		float num4 = float.MaxValue;
		float num5 = 0f;
		foreach (int item in order)
		{
			bool flag = _inside[item];
			if (!flag && (!GoesOut || Mathf.Abs(_spot[item] - _home.y) > 0.8f))
			{
				continue;
			}
			Vector3 vector = SpotOf(item);
			if (!(Flat(bounds.ClosestPoint(new Vector3(vector.x, bounds.center.y, vector.z)) - vector).magnitude > 1.4f) && (flag || !WallBetween(vector + Vector3.up * 1.2f, bounds.center + Vector3.up * 0.4f)) && Approach(campEditablePiece, solid, vector, bounds.center, out var spot, out var at, out var lacking, out var slant))
			{
				float num6 = lacking * 20f + slant / 45f + (flag ? 0f : 0.5f) + (float)num3 * 0.005f;
				if (num6 < num4)
				{
					num4 = num6;
					num2 = item;
					_useSpot = spot;
					_stationAt = at;
					num5 = lacking;
				}
				if (++num3 >= 60)
				{
					break;
				}
			}
		}
		if (num2 < 0)
		{
			Say("way " + what, "does not go to the " + what + ": no free spot beside it can be walked to");
			return false;
		}
		if (num5 > 0.1f)
		{
			Say("far " + what, $"stands {0.35f + num5:0.00} m from the {what}: something is in the way of coming nearer");
		}
		Ignore(campEditablePiece);
		return PathTo(pos, from, num2);
	}

	private bool Approach(CampEditablePiece station, Collider[] solid, Vector3 from, Vector3 centre, out Vector3 spot, out Vector3 at, out float lacking, out float slant)
	{
		spot = from;
		at = centre;
		lacking = 0f;
		slant = 0f;
		Vector3 vector = Flat(centre - from);
		if (vector.sqrMagnitude < 0.0001f)
		{
			return false;
		}
		vector.Normalize();
		float num = float.MaxValue;
		Vector3 vector2 = vector;
		for (int i = -4; i <= 4; i++)
		{
			Vector3 vector3 = Quaternion.Euler(0f, (float)i * 15f, 0f) * vector;
			for (float num2 = 0.2f; num2 <= 1.3f; num2 += 0.1f)
			{
				Ray ray = new Ray(from + Vector3.up * num2, vector3);
				for (int j = 0; j < solid.Length; j++)
				{
					if (solid[j].Raycast(ray, out var hitInfo, 3f) && hitInfo.distance < num)
					{
						num = hitInfo.distance;
						vector2 = vector3;
					}
				}
			}
		}
		if (num == float.MaxValue)
		{
			return false;
		}
		float num3 = Mathf.Max(0f, num - 0.35f);
		float num4 = num3;
		Vector3 point = from + Vector3.up * 0.28f;
		Vector3 point2 = from + Vector3.up * (_height - 0.2f);
		RaycastHit[] array = Physics.CapsuleCastAll(point, point2, 0.2f, vector2, num3, _solid, QueryTriggerInteraction.Ignore);
		for (int j = 0; j < array.Length; j++)
		{
			RaycastHit raycastHit = array[j];
			if ((!(raycastHit.distance <= 0f) || !(raycastHit.point == Vector3.zero)) && !raycastHit.collider.transform.IsChildOf(station.transform) && InWay(raycastHit.collider, from.y))
			{
				num4 = Mathf.Min(num4, raycastHit.distance);
			}
		}
		float num5 = from.y;
		for (float num6 = 0.1f; num6 < num4 + 0.1f; num6 += 0.1f)
		{
			float num7 = Mathf.Min(num6, num4);
			if (!Surface(from + vector2 * num7, out var y) || Mathf.Abs(y - num5) > 0.3f)
			{
				num4 = Mathf.Max(0f, num7 - 0.1f);
				break;
			}
			num5 = y;
		}
		spot = from + vector2 * num4;
		spot.y = num5;
		at = from + vector2 * num;
		lacking = num3 - num4;
		slant = Vector3.Angle(vector2, vector);
		return true;
	}

	private bool PathToFire(Vector3 pos)
	{
		List<Vector3> list = new List<Vector3>();
		CampEditablePiece[] array = CampPieces();
		foreach (CampEditablePiece campEditablePiece in array)
		{
			if (campEditablePiece != null && campEditablePiece.gameObject.activeInHierarchy && campEditablePiece.Prefab == "fire_pit" && campEditablePiece.transform.position.y < _home.y + 0.2f && Flat(campEditablePiece.transform.position - _home).magnitude <= _reach)
			{
				list.Add(campEditablePiece.transform.position);
			}
		}
		List<TraderSeatMarker> list2 = new List<TraderSeatMarker>();
		TraderSeatMarker[] array2 = CampSeats();
		foreach (TraderSeatMarker seat in array2)
		{
			if (seat != null && seat.gameObject.activeInHierarchy && seat.Point != null && Named(seat.Prefab, "chair") && list.Exists((Vector3 f) => Flat(f - seat.Point.position).magnitude <= 2.5f))
			{
				list2.Add(seat);
			}
		}
		if (list2.Count == 0)
		{
			Say("no chair", "does not go to the fire: no chair stands by a campfire near the house");
			return false;
		}
		if (!Spread(pos, @out: true, out Dictionary<int, int> from, out List<int> order))
		{
			return false;
		}
		while (list2.Count > 0)
		{
			int index = UnityEngine.Random.Range(0, list2.Count);
			TraderSeatMarker traderSeatMarker = list2[index];
			list2.RemoveAt(index);
			Vector3 position = traderSeatMarker.Point.position;
			foreach (int item in order)
			{
				if (!(Mathf.Abs(_spot[item] - position.y) > 0.9f) && !(Flat(SpotOf(item) - position).magnitude > 1.6f))
				{
					_goalSeat = traderSeatMarker;
					return PathTo(pos, from, item);
				}
			}
		}
		Say("way chair", "does not go to the fire: no free spot beside the chair can be walked to");
		return false;
	}

	private void Say(string key, string what)
	{
		if (_said.Add(key))
		{
			TraderNpc component = GetComponent<TraderNpc>();
			Plugin.Log.Check("Trader walk " + ((component != null) ? component.TraderId : name) + ": " + what + ".");
		}
	}

	private void Look()
	{
		if (_talkSince > 0f && Time.time - _talkSince > 0.6f && !TraderNpc.TalkOpen())
		{
			_talkSince = 0f;
			if (_view != null && _view.IsValid())
			{
				_view.InvokeRPC("IT_WalkTalk", false);
			}
		}
		if (_animator == null)
		{
			if (Time.time < _nextFind)
			{
				return;
			}
			_nextFind = Time.time + 1f;
			Transform transform = base.transform.Find("ImmersiveTrader_PlayerVisual");
			_animator = ((transform != null) ? transform.GetComponentInChildren<Animator>(includeInactive: true) : null);
			if (_animator == null)
			{
				return;
			}
			_animator.applyRootMotion = false;
			_animator.fireEvents = false;
			AnimatorControllerParameter[] parameters = _animator.parameters;
			foreach (AnimatorControllerParameter animatorControllerParameter in parameters)
			{
				if (animatorControllerParameter.name == "forward_speed")
				{
					_hasSpeed = true;
				}
				else if (animatorControllerParameter.name == "onGround")
				{
					_hasGround = true;
				}
				else if (animatorControllerParameter.name == "crafting")
				{
					_hasCrafting = true;
				}
			}
			_effect = null;
			_shownPose = 0;
			_last = base.transform.position;
		}
		if (Time.deltaTime <= 0f)
		{
			return;
		}
		Vector3 vector = base.transform.position - _last;
		_last = base.transform.position;
		vector.y = 0f;
		float b = ((vector.magnitude > 1f) ? 0f : (vector.magnitude / Time.deltaTime));
		_shown = Mathf.Lerp(_shown, b, Mathf.Clamp01(Time.deltaTime * 8f));
		int pose = Pose;
		if (pose == 10)
		{
			_shown = 0f;
		}
		if (_hasSpeed)
		{
			_animator.SetFloat("forward_speed", _shown);
		}
		if (_hasGround)
		{
			_animator.SetBool("onGround", value: true);
		}
		if (pose != _shownPose)
		{
			Show(pose);
		}
		if (pose == 10 && Time.time >= _nextSeatLook)
		{
			_nextSeatLook = Time.time + 1f;
			TraderSeatMarker traderSeatMarker = NearestSeat(1.5f);
			if (traderSeatMarker != null)
			{
				Ignore(Whole(traderSeatMarker));
			}
		}
	}

	private TraderCampBlueprint? Camp()
	{
		if (_camp != null && _camp.isActiveAndEnabled)
		{
			return _camp;
		}
		TraderNpc component = GetComponent<TraderNpc>();
		_camp = ((component != null) ? TraderCampBlueprint.Of(component.TraderId, transform.position) : null);
		return _camp;
	}

	private CampEditablePiece[] CampPieces()
	{
		TraderCampBlueprint traderCampBlueprint = Camp();
		if (!(traderCampBlueprint != null))
		{
			return Array.Empty<CampEditablePiece>();
		}
		return traderCampBlueprint.Pieces();
	}

	private TraderSeatMarker[] CampSeats()
	{
		TraderCampBlueprint traderCampBlueprint = Camp();
		if (!(traderCampBlueprint != null))
		{
			return Array.Empty<TraderSeatMarker>();
		}
		return traderCampBlueprint.Seats();
	}

	private TraderSeatMarker? NearestSeat(float within)
	{
		TraderSeatMarker result = null;
		float num = within * within;
		TraderSeatMarker[] array = CampSeats();
		foreach (TraderSeatMarker traderSeatMarker in array)
		{
			if (!(traderSeatMarker == null) && traderSeatMarker.gameObject.activeInHierarchy && !(traderSeatMarker.Point == null))
			{
				float sqrMagnitude = (traderSeatMarker.Point.position - transform.position).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					result = traderSeatMarker;
				}
			}
		}
		return result;
	}

	private void Show(int pose)
	{
		bool flag = pose == 2 || pose == 3;
		if (pose == 2)
		{
			if (_effect == null)
			{
				_effect = _animator.gameObject.AddComponent<AnimationEffect>();
			}
			_animator.fireEvents = true;
		}
		else if (_shownPose == 2)
		{
			_animator.fireEvents = false;
			if (_effect != null)
			{
				_effect.RemoveAttachments();
			}
		}
		if (_hasCrafting)
		{
			_animator.SetInteger("crafting", flag ? pose : 0);
		}
		if (flag)
		{
			string text = ((pose == 3) ? "piece_cauldron" : "IT_BlacksmithTailorTable");
			CampEditablePiece[] array = CampPieces();
			foreach (CampEditablePiece campEditablePiece in array)
			{
				if (campEditablePiece != null && campEditablePiece.gameObject.activeInHierarchy && campEditablePiece.Prefab == text && Vector3.Distance(campEditablePiece.transform.position, transform.position) < 3f)
				{
					Ignore(campEditablePiece);
				}
			}
		}
		if (pose == 10)
		{
			TraderSeatMarker traderSeatMarker = NearestSeat(2.5f);
			_sitAnimation = ((traderSeatMarker != null && traderSeatMarker.Animation.Length > 0) ? traderSeatMarker.Animation : "attach_chair");
			_animator.SetBool(_sitAnimation, value: true);
		}
		else if (_sitAnimation.Length > 0)
		{
			_animator.SetBool(_sitAnimation, value: false);
			_sitAnimation = string.Empty;
		}
		PlayerLikeNpcVisual component = GetComponent<PlayerLikeNpcVisual>();
		if (component != null)
		{
			component.StowHands(flag);
		}
		_shownPose = pose;
	}

	internal static void ShapeShell(GameObject shell)
	{
		if (shell.GetComponent<ZSyncTransform>() == null)
		{
			shell.AddComponent<ZSyncTransform>();
		}
		TraderLookAt component = shell.GetComponent<TraderLookAt>();
		if (component != null)
		{
			component.Range = 3f;
		}
	}
}
