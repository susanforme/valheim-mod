using System;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class NpcStayOnLand : MonoBehaviour
{
	public float LeashRadius = 10f;

	public bool DisableDistanceTeleport;

	public bool HoldAtHome;

	private Vector3 _home;

	private bool _homeSet;

	private float _next;

	private Character? _character;

	private ZNetView? _view;

	private Rigidbody? _body;

	private Vector3 _shopPosition;

	private bool _shopHeld;

	public void SetHome(Vector3 home)
	{
		_home = home;
		_homeSet = true;
	}

	private void Start()
	{
		_character = GetComponent<Character>();
		_view = GetComponent<ZNetView>();
		_body = GetComponent<Rigidbody>();
		if (!_homeSet)
		{
			SetHome(transform.position);
		}
		_next = Time.time + 0.5f;
	}

	private void Update()
	{
		if (_view != null && _view.IsValid() && !_view.IsOwner())
		{
			return;
		}
		if (HoldAtHome && _homeSet)
		{
			HoldAt(_home);
			return;
		}
		GameObject activeNpc = NativeTraderWindow.ActiveNpc;
		int num;
		object obj;
		if (activeNpc != null)
		{
			if (!(activeNpc == gameObject) && !activeNpc.transform.IsChildOf(transform))
			{
				num = (transform.IsChildOf(activeNpc.transform) ? 1 : 0);
				if (num == 0)
				{
					goto IL_0090;
				}
			}
			else
			{
				num = 1;
			}
			obj = GetComponent<TraderWalk>();
			goto IL_0099;
		}
		num = 0;
		goto IL_0090;
		IL_0090:
		obj = null;
		goto IL_0099;
		IL_0099:
		TraderWalk traderWalk = (TraderWalk)obj;
		if (num != 0 && (traderWalk == null || !traderWalk.GoesOut))
		{
			if (!_shopHeld)
			{
				_shopPosition = transform.position;
				_shopHeld = true;
			}
			HoldAt(_shopPosition);
			return;
		}
		_shopHeld = false;
		if (Time.time < _next)
		{
			return;
		}
		_next = Time.time + 0.5f;
		if (ZoneSystem.instance == null)
		{
			return;
		}
		float waterLevel = ZoneSystem.instance.m_waterLevel;
		if (IsWet(_home, waterLevel) && TryFindDry(_home, waterLevel, out var result))
		{
			_home = result;
		}
		Vector3 position = transform.position;
		Vector3 vector = Flat(position) - Flat(_home);
		float magnitude = vector.magnitude;
		bool flag = (_character != null && _character.InWater()) || position.y < waterLevel + 0.2f;
		if ((!DisableDistanceTeleport || flag) && (flag || !(magnitude <= LeashRadius)))
		{
			Vector3 target;
			if (flag || magnitude < 0.01f)
			{
				target = _home;
			}
			else
			{
				Vector3 p = Flat(_home) + vector.normalized * Mathf.Max(0.5f, LeashRadius - 0.5f);
				float groundHeight = ZoneSystem.instance.GetGroundHeight(p);
				target = new Vector3(p.x, groundHeight, p.z);
			}
			target.y += 0.2f;
			HoldAt(target);
		}
	}

	private void HoldAt(Vector3 target)
	{
		transform.position = target;
		if (_body != null)
		{
			_body.position = target;
			_body.linearVelocity = Vector3.zero;
			_body.angularVelocity = Vector3.zero;
		}
	}

	private static Vector3 Flat(Vector3 v)
	{
		return new Vector3(v.x, 0f, v.z);
	}

	private static bool IsWet(Vector3 p, float water)
	{
		return ZoneSystem.instance.GetGroundHeight(p) < water + 0.5f;
	}

	private static bool TryFindDry(Vector3 around, float water, out Vector3 result)
	{
		for (float num = 4f; num <= 40f; num += 4f)
		{
			for (int i = 0; i < 12; i++)
			{
				float f = (float)i * MathF.PI / 6f;
				Vector3 p = around + new Vector3(Mathf.Cos(f) * num, 0f, Mathf.Sin(f) * num);
				float groundHeight = ZoneSystem.instance.GetGroundHeight(p);
				if (groundHeight >= water + 1f)
				{
					result = new Vector3(p.x, groundHeight, p.z);
					return true;
				}
			}
		}
		result = around;
		return false;
	}
}
