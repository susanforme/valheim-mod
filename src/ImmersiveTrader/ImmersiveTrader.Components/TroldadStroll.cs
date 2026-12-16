using System;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TroldadStroll : MonoBehaviour
{
	internal const float CampRange = 6f;

	internal const float PauseMin = 3f;

	internal const float PauseMax = 8f;

	internal const float StopNearPlayer = 4.5f;

	private const float MaxRange = 5.5f;

	private const float HardRadius = 40f;

	private const float Step = 0.6f;

	private const float Drop = 1.6f;

	private static int _solid;

	private ZNetView? _view;

	private CapsuleCollider? _body;

	private Vector3 _home;

	private bool _homeSet;

	private float _speed = 3f;

	private float _turnSpeed = 100f;

	private float _moveAngle = 10f;

	private Vector3 _waypoint;

	private bool _hasWaypoint;

	private float _waypointTimeout;

	private float _pauseUntil;

	private float _headCentreUntil;

	private float _stuckFor;

	private float _nextCheck;

	private float _dir = -1f;

	private int _stuckCount;

	public void SetHomePosition(Vector3 home)
	{
		_home = home;
		_homeSet = true;
	}

	private void Awake()
	{
		_view = GetComponent<ZNetView>();
		_body = GetComponent<CapsuleCollider>();
		if (!_homeSet)
		{
			_home = transform.position;
			_homeSet = true;
		}
		if (_solid == 0)
		{
			_solid = LayerMask.GetMask("Default", "static_solid", "Default_small", "piece", "character", "character_net", "vehicle");
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("Troll");
		Character character = ((prefab != null) ? prefab.GetComponent<Character>() : null);
		if (character != null)
		{
			_speed = character.m_speed;
			_turnSpeed = character.m_turnSpeed;
		}
		BaseAI baseAI = ((prefab != null) ? prefab.GetComponent<BaseAI>() : null);
		if (baseAI != null)
		{
			_moveAngle = Mathf.Max(1f, baseAI.m_moveMinAngle);
		}
	}

	private static Vector3 Flat(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	private static float Ground(Vector3 p)
	{
		if (!(ZoneSystem.instance != null))
		{
			return p.y;
		}
		return ZoneSystem.instance.GetGroundHeight(p);
	}

	private void Update()
	{
		if (_view != null && (!_view.IsValid() || !_view.IsOwner()))
		{
			return;
		}
		float deltaTime = Time.deltaTime;
		if (deltaTime <= 0f || ZoneSystem.instance == null)
		{
			return;
		}
		Vector3 position = transform.position;
		if (Time.time >= _nextCheck)
		{
			_nextCheck = Time.time + 2f;
			if (Vector3.Distance(position, _home) > 40f)
			{
				transform.position = _home + new Vector3(1.8f, 0.2f, 1.2f);
				_hasWaypoint = false;
				return;
			}
		}
		GameObject activeNpc = NativeTraderWindow.ActiveNpc;
		if (activeNpc != null && (activeNpc == gameObject || activeNpc.transform.IsChildOf(transform)))
		{
			_stuckFor = 0f;
			return;
		}
		if (Player.GetClosestPlayer(position, 4.5f) != null)
		{
			_stuckFor = 0f;
			return;
		}
		Vector3 away = Flat(position) - Flat(_home);
		if (away.magnitude > 5.5f)
		{
			Vector3 point = _home + away.normalized * 3.85f;
			_hasWaypoint = false;
			Walk(point, 0.6f, deltaTime);
		}
		else
		{
			if (Time.time < _pauseUntil)
			{
				return;
			}
			if (Time.time < _headCentreUntil)
			{
				Vector3 point2 = _home + away.normalized * 1.375f;
				_hasWaypoint = false;
				Walk(point2, 0.8f, deltaTime);
				return;
			}
			if (!_hasWaypoint || Time.time > _waypointTimeout)
			{
				NextWaypoint(away);
			}
			if (Walk(_waypoint, 1f, deltaTime))
			{
				_hasWaypoint = false;
				_pauseUntil = Time.time + UnityEngine.Random.Range(3f, 8f);
			}
		}
	}

	private bool Walk(Vector3 point, float reach, float dt)
	{
		Vector3 position = transform.position;
		Vector3 vector = Flat(point) - Flat(position);
		if (vector.magnitude < reach)
		{
			return true;
		}
		Vector3 normalized = vector.normalized;
		Quaternion to = Quaternion.LookRotation(normalized);
		transform.rotation = Quaternion.RotateTowards(transform.rotation, to, _turnSpeed * dt);
		float num = 1f - Mathf.Clamp01(Vector3.Angle(Flat(transform.forward), normalized) / _moveAngle);
		if (num <= 0f)
		{
			return false;
		}
		Vector3 normalized2 = Flat(transform.forward).normalized;
		float num2 = _speed * num * dt;
		Vector3 vector2 = position + normalized2 * num2;
		Vector3? vector3 = TraderLocationAnchor.SupportBelow(vector2, 1.6f);
		if (!vector3.HasValue || Something(position, normalized2, num2))
		{
			Blocked();
			return false;
		}
		vector2.y = vector3.Value.y;
		transform.position = vector2;
		_stuckFor = 0f;
		return false;
	}

	private bool Something(Vector3 pos, Vector3 forward, float step)
	{
		float num = ((_body != null) ? _body.radius : 0.42f);
		float num2 = ((_body != null) ? _body.height : 2.78f);
		Vector3 point = pos + Vector3.up * (0.6f + num);
		Vector3 point2 = pos + Vector3.up * Mathf.Max(0.6f + num, num2 - num);
		RaycastHit[] array = Physics.CapsuleCastAll(point, point2, num, forward, step + 0.1f, _solid, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < array.Length; i++)
		{
			RaycastHit raycastHit = array[i];
			if (!(raycastHit.distance <= 0f) || !(raycastHit.point == Vector3.zero))
			{
				Collider collider = raycastHit.collider;
				if (!(collider == null) && !collider.transform.IsChildOf(transform) && !(collider.GetComponentInParent<Heightmap>() != null) && !(collider.GetComponentInParent<ItemDrop>() != null))
				{
					return true;
				}
			}
		}
		return false;
	}

	private void Blocked()
	{
		_stuckFor += Time.deltaTime;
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

	private void NextWaypoint(Vector3 away)
	{
		float num = ((away.sqrMagnitude < 0.01f) ? (UnityEngine.Random.value * MathF.PI * 2f) : Mathf.Atan2(away.z, away.x));
		float num2 = Mathf.Lerp(0.55f, 0.85f, Mathf.PerlinNoise(Time.time * 0.05f, 3.7f)) * 5.5f;
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		for (int i = 0; i < 14; i++)
		{
			num += _dir * (0.7f + (float)i * 0.2f);
			Vector3 p = _home + new Vector3(Mathf.Cos(num), 0f, Mathf.Sin(num)) * num2;
			float num3 = Ground(p);
			if (!(num3 < waterLevel + 0.8f) && !(TraderNoticeBoard.SurfaceBelow(new Vector3(p.x, num3, p.z), num3 + 8f, transform) - num3 >= 0.3f))
			{
				_waypoint = new Vector3(p.x, num3, p.z);
				_hasWaypoint = true;
				_waypointTimeout = Time.time + 16f;
				return;
			}
		}
		_waypoint = _home;
		_hasWaypoint = true;
		_waypointTimeout = Time.time + 8f;
	}
}
