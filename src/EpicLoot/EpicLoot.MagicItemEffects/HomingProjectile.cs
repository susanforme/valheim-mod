using System;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class HomingProjectile : MonoBehaviour
{
	private const float ReacquireInterval = 0.2f;

	private Projectile _projectile;

	private Player _owner;

	private float _gravity;

	private float _reacquireTimer;

	private float _flightTime;

	private float _range;

	internal Character Target { get; private set; }

	internal bool InFlight
	{
		get
		{
			if (_projectile != null)
			{
				return !_projectile.m_didHit;
			}
			return false;
		}
	}

	internal void Begin(Projectile projectile, Player owner)
	{
		_projectile = projectile;
		_owner = owner;
		_gravity = projectile.m_gravity;
		_range = HomingMissile.RangeOf(projectile.m_weapon);
		HomingMissile.Flights[projectile] = this;
		Target = HomingWisp.MarkedTarget;
		if (Target == null)
		{
			Vector3 dir = ((projectile.m_vel.sqrMagnitude > 0.01f) ? projectile.m_vel.normalized : owner.transform.forward);
			Target = HomingMissile.FindTarget(owner, transform.position, dir, HomingMissile.AcquireAngle, _range);
		}
		ApplyGravity();
	}

	private void OnDestroy()
	{
		if (_projectile != null)
		{
			HomingMissile.Flights.Remove(_projectile);
		}
	}

	internal void Steer(float dt)
	{
		if (_projectile.m_didHit)
		{
			return;
		}
		_flightTime += dt;
		Vector3 vel = _projectile.m_vel;
		float magnitude = vel.magnitude;
		if (magnitude < 0.01f)
		{
			return;
		}
		Vector3 vector = vel / magnitude;
		if (!HomingMissile.IsValidTarget(_owner, Target) || Vector3.Distance(transform.position, Target.GetCenterPoint()) > _range * HomingMissile.LoseRangeMultiplier)
		{
			Target = null;
			_reacquireTimer -= dt;
			if (_reacquireTimer <= 0f)
			{
				_reacquireTimer = 0.2f;
				Target = HomingMissile.FindTarget(_owner, transform.position, vector, HomingMissile.AcquireAngle, _range);
			}
			ApplyGravity();
			if (Target == null)
			{
				return;
			}
		}
		Vector3 normalized = (Target.GetCenterPoint() - transform.position).normalized;
		Vector3 vector2 = Vector3.RotateTowards(vector, normalized, HomingMissile.TurnRateAt(_flightTime) * (UnityEngine.Mathf.PI / 180f) * dt, 0f);
		_projectile.m_vel = vector2 * magnitude;
	}

	private void ApplyGravity()
	{
		_projectile.m_gravity = ((Target != null) ? 0f : _gravity);
	}
}
