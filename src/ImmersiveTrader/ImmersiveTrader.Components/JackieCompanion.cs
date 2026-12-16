using System;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class JackieCompanion : MonoBehaviour
{
	public Transform? Home;

	public float CampRange = 12f;

	public float HardRadius = 40f;

	public float CheckInterval = 2f;

	public float PauseMin = 1.2f;

	public float PauseMax = 3.5f;

	public float StopNearPlayer;

	private ZNetView? _nview;

	private Vector3 _spawnHome;

	private float _nextCheck;

	private Character? _character;

	private Vector3 _waypoint;

	private bool _hasWaypoint;

	private float _waypointTimeout;

	private float _pauseUntil;

	private Vector3 _lastPos;

	private float _stuckFor;

	private float _dir = -1f;

	private int _stuckCount;

	private float _headCentreUntil;

	private float _onRoofFor;

	private float _nextDescentSearch;

	private Vector3 _descent;

	private bool _hasDescent;

	private static readonly MethodInfo? MoveToMethod = AccessTools.Method(typeof(BaseAI), "MoveTo", new Type[4]
	{
		typeof(float),
		typeof(Vector3),
		typeof(float),
		typeof(bool)
	});

	private static readonly MethodInfo? StopMethod = AccessTools.Method(typeof(BaseAI), "StopMoving");

	public float MaxRange => Mathf.Max(2f, CampRange - 0.5f);

	private Vector3 HomePosition
	{
		get
		{
			if (!(Home != null))
			{
				return _spawnHome;
			}
			return Home.position;
		}
	}

	private void Awake()
	{
		_nview = GetComponent<ZNetView>();
		_character = GetComponent<Character>();
		_spawnHome = transform.position;
		Tameable component = GetComponent<Tameable>();
		if (component != null)
		{
			UnityEngine.Object.Destroy(component);
		}
	}

	public void SetHomePosition(Vector3 home)
	{
		Home = null;
		_spawnHome = home;
	}

	public void SetHome(Transform home)
	{
		Home = home;
		_spawnHome = home.position;
	}

	private static Vector3 Flat(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	private void Update()
	{
		bool flag = _nview == null || !_nview.IsValid() || _nview.IsOwner();
		if (flag && _character != null && _character.GetHealth() < _character.GetMaxHealth())
		{
			_character.SetHealth(_character.GetMaxHealth());
		}
		if (Time.time < _nextCheck)
		{
			return;
		}
		_nextCheck = Time.time + CheckInterval;
		if (flag)
		{
			Vector3 homePosition = HomePosition;
			if (!(Vector3.Distance(transform.position, homePosition) <= HardRadius))
			{
				transform.position = homePosition + new Vector3(1.8f, 0.2f, 1.2f);
				_hasWaypoint = false;
			}
		}
	}

	internal void Drive(MonsterAI ai, float dt)
	{
		if (_nview != null && _nview.IsValid() && !_nview.IsOwner())
		{
			return;
		}
		GameObject activeNpc = NativeTraderWindow.ActiveNpc;
		if (activeNpc != null && (activeNpc == gameObject || activeNpc.transform.IsChildOf(transform) || transform.IsChildOf(activeNpc.transform)))
		{
			Stop(ai);
			return;
		}
		Vector3 homePosition = HomePosition;
		Vector3 position = transform.position;
		Vector3 away = Flat(position) - Flat(homePosition);
		if (StopNearPlayer > 0f && Player.GetClosestPlayer(position, StopNearPlayer) != null)
		{
			Stop(ai);
			_lastPos = position;
			_stuckFor = 0f;
		}
		else
		{
			if (ComeDown(ai, dt, homePosition, position))
			{
				return;
			}
			TrackStuck(ai, homePosition, position, dt);
			if (away.magnitude > MaxRange)
			{
				Vector3 vector = homePosition + (Flat(position) - Flat(homePosition)).normalized * (MaxRange * 0.7f);
				vector.y = Ground(vector);
				_hasWaypoint = false;
				MoveTo(ai, dt, vector, 0.6f);
				return;
			}
			if (Time.time < _pauseUntil)
			{
				Stop(ai);
				return;
			}
			if (Time.time < _headCentreUntil)
			{
				Vector3 vector2 = homePosition + (Flat(position) - Flat(homePosition)).normalized * (MaxRange * 0.25f);
				vector2.y = Ground(vector2);
				_hasWaypoint = false;
				MoveTo(ai, dt, vector2, 0.8f);
				return;
			}
			if (!_hasWaypoint || Time.time > _waypointTimeout)
			{
				NextWaypoint(homePosition, away);
			}
			if (MoveTo(ai, dt, _waypoint, 1f))
			{
				_hasWaypoint = false;
				_pauseUntil = Time.time + UnityEngine.Random.Range(PauseMin, PauseMax);
				Stop(ai);
			}
		}
	}

	private void NextWaypoint(Vector3 home, Vector3 away)
	{
		float num = ((away.sqrMagnitude < 0.01f) ? (UnityEngine.Random.value * MathF.PI * 2f) : Mathf.Atan2(away.z, away.x));
		float num2 = Mathf.Lerp(0.55f, 0.85f, Mathf.PerlinNoise(Time.time * 0.05f, 3.7f)) * MaxRange;
		float num3 = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 0f);
		for (int i = 0; i < 14; i++)
		{
			num += _dir * (0.7f + (float)i * 0.2f);
			Vector3 p = home + new Vector3(Mathf.Cos(num), 0f, Mathf.Sin(num)) * num2;
			float num4 = Ground(p);
			if (!(num4 < num3 + 0.8f) && OpenGround(new Vector3(p.x, num4, p.z)))
			{
				_waypoint = new Vector3(p.x, num4, p.z);
				_hasWaypoint = true;
				_waypointTimeout = Time.time + 16f;
				return;
			}
		}
		_waypoint = home;
		_hasWaypoint = true;
		_waypointTimeout = Time.time + 8f;
	}

	private void TrackStuck(MonsterAI ai, Vector3 home, Vector3 pos, float dt)
	{
		float magnitude = Flat(pos - _lastPos).magnitude;
		_lastPos = pos;
		bool flag = _hasWaypoint && Time.time >= _pauseUntil && Time.time >= _headCentreUntil;
		if (!flag || dt <= 0f || magnitude / dt > 0.25f)
		{
			_stuckFor = 0f;
			if (flag && magnitude / dt > 0.25f && _stuckCount > 0 && Time.time > _pauseUntil + 8f)
			{
				_stuckCount = 0;
			}
			return;
		}
		_stuckFor += dt;
		if (!(_stuckFor < 2.5f))
		{
			_stuckFor = 0f;
			_stuckCount++;
			_dir = 0f - _dir;
			_hasWaypoint = false;
			_pauseUntil = Time.time + 0.4f;
			if (_stuckCount >= 3)
			{
				_headCentreUntil = Time.time + 4f;
				_stuckCount = 0;
			}
		}
	}

	private static float Ground(Vector3 p)
	{
		if (!(ZoneSystem.instance != null))
		{
			return p.y;
		}
		return ZoneSystem.instance.GetGroundHeight(p);
	}

	private bool OpenGround(Vector3 ground)
	{
		return TraderNoticeBoard.SurfaceBelow(ground, ground.y + 8f, transform) - ground.y < 0.3f;
	}

	private bool ComeDown(MonsterAI ai, float dt, Vector3 home, Vector3 pos)
	{
		Collider collider = ((_character != null && _character.IsOnGround()) ? _character.GetLastGroundCollider() : null);
		if (!(collider != null) || !(collider.GetComponentInParent<Heightmap>() == null) || !(pos.y > Ground(pos) + 1f))
		{
			_onRoofFor = 0f;
			_hasDescent = false;
			return false;
		}
		_onRoofFor += dt;
		if (!_hasDescent || Time.time > _nextDescentSearch)
		{
			_nextDescentSearch = Time.time + 2f;
			_hasDescent = false;
			float num = ((ZoneSystem.instance != null) ? ZoneSystem.instance.m_waterLevel : 0f);
			float num2 = float.MaxValue;
			float[] array = new float[4] { 2.5f, 4f, 6f, 8f };
			foreach (float num3 in array)
			{
				for (int j = 0; j < 16; j++)
				{
					float f = (float)j * MathF.PI / 8f;
					Vector3 vector = pos + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * num3;
					vector.y = Ground(vector);
					if (!(vector.y < num + 0.8f) && !((Flat(vector) - Flat(home)).magnitude > MaxRange) && OpenGround(vector))
					{
						float sqrMagnitude = (Flat(vector) - Flat(pos)).sqrMagnitude;
						if (sqrMagnitude < num2)
						{
							num2 = sqrMagnitude;
							_descent = vector;
							_hasDescent = true;
						}
					}
				}
			}
		}
		if (!_hasDescent)
		{
			return false;
		}
		_hasWaypoint = false;
		if (_onRoofFor > 6f)
		{
			transform.position = _descent + Vector3.up * 0.25f;
			_onRoofFor = 0f;
			_hasDescent = false;
			Stop(ai);
			return true;
		}
		MoveTo(ai, dt, _descent, 0.6f);
		return true;
	}

	private bool MoveTo(MonsterAI ai, float dt, Vector3 point, float reach)
	{
		if (MoveToMethod == null)
		{
			return false;
		}
		return (bool)MoveToMethod.Invoke(ai, new object[4] { dt, point, reach, false });
	}

	private void Stop(MonsterAI ai)
	{
		StopMethod?.Invoke(ai, null);
	}
}
