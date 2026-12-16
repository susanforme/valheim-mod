using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderSeated : MonoBehaviour
{
	public TraderSeatMarker? Seat;

	public float Pull;

	private ZSyncAnimation? _animation;

	private float _next;

	private bool _standing;

	private float _sitAgainAt;

	internal bool Standing => _standing;

	private bool CanStand
	{
		get
		{
			if (Seat != null)
			{
				return new string[4] { "chair", "bench", "throne", "stool" }.Any((string w) => Seat.Prefab.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0);
			}
			return false;
		}
	}

	private IEnumerator Start()
	{
		_animation = GetComponent<ZSyncAnimation>();
		yield return null;
		if (Seat == null)
		{
			yield break;
		}
		if (Pull > 0f && Seat.Point != null)
		{
			Transform parent = Seat.transform;
			while (parent.parent != null && !parent.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
			{
				parent = parent.parent;
			}
			Vector3 vector = -Seat.Point.forward;
			vector.y = 0f;
			if (vector.sqrMagnitude > 0.001f)
			{
				parent.position += vector.normalized * Pull;
			}
		}
		Collider[] componentsInChildren = GetComponentsInChildren<Collider>(includeInactive: true);
		Collider[] componentsInChildren2 = Seat.GetComponentsInChildren<Collider>(includeInactive: true);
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

	private void LateUpdate()
	{
		if (Seat == null || Seat.Point == null)
		{
			return;
		}
		ZNetView component = GetComponent<ZNetView>();
		if (component != null && component.IsValid() && !component.IsOwner())
		{
			return;
		}
		int num;
		if (CanStand)
		{
			num = ((NativeTraderWindow.ActiveNpc == gameObject) ? 1 : 0);
			if (num != 0)
			{
				_sitAgainAt = Time.time + 1.5f;
			}
		}
		else
		{
			num = 0;
		}
		if (num != 0 || (_standing && Time.time < _sitAgainAt))
		{
			StandBeside();
			return;
		}
		if (_standing)
		{
			_standing = false;
			_next = 0f;
		}
		transform.SetPositionAndRotation(Seat.Point.position, Seat.Point.rotation);
		Rigidbody component2 = GetComponent<Rigidbody>();
		if (component2 != null)
		{
			component2.position = Seat.Point.position;
			component2.linearVelocity = Vector3.zero;
		}
		if (!(Time.time < _next) && !string.IsNullOrEmpty(Seat.Animation))
		{
			_next = Time.time + 2f;
			SetSitting(on: true);
		}
	}

	private void SetSitting(bool on)
	{
		if (Seat == null || string.IsNullOrEmpty(Seat.Animation))
		{
			return;
		}
		_animation?.SetBool(Seat.Animation, on);
		foreach (Component item in from c in GetComponentsInChildren<Component>(includeInactive: true)
			where c != null && c.GetType().Name == "Animator"
			select c)
		{
			MethodInfo method = item.GetType().GetMethod("SetBool", new Type[2]
			{
				typeof(string),
				typeof(bool)
			});
			try
			{
				method?.Invoke(item, new object[2] { Seat.Animation, on });
			}
			catch (Exception)
			{
			}
		}
	}

	private void StandBeside()
	{
		if (!_standing)
		{
			_standing = true;
			SetSitting(on: false);
		}
		Transform point = Seat.Point;
		Vector3 vector = ((GetComponent<TraderNpc>()?.TraderId == "mokra_dzika") ? point.forward : (-point.forward));
		vector.y = 0f;
		Vector3 vector2 = point.position + ((vector.sqrMagnitude > 0.001f) ? vector.normalized : Vector3.forward) * 0.85f;
		Transform parent = Seat.transform;
		while (parent.parent != null && !parent.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
		{
			parent = parent.parent;
		}
		foreach (RaycastHit item in from h in Physics.RaycastAll(vector2 + Vector3.up * 1f, Vector3.down, 3f, -1, QueryTriggerInteraction.Ignore)
			orderby h.distance
			select h)
		{
			if (!item.collider.transform.IsChildOf(parent) && !item.collider.transform.IsChildOf(transform))
			{
				vector2.y = item.point.y;
				break;
			}
		}
		Vector3 forward = ((Player.m_localPlayer != null) ? (Player.m_localPlayer.transform.position - vector2) : point.forward);
		forward.y = 0f;
		transform.SetPositionAndRotation(vector2, (forward.sqrMagnitude > 0.001f) ? Quaternion.LookRotation(forward) : transform.rotation);
		Rigidbody component = GetComponent<Rigidbody>();
		if (component != null)
		{
			component.position = vector2;
			component.linearVelocity = Vector3.zero;
		}
	}
}
