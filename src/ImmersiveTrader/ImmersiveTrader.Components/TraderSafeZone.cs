using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

public sealed class TraderSafeZone : MonoBehaviour
{
	public float Radius = 11f;

	public float Up = 50f;

	public float Down = 50f;

	private static readonly List<TraderSafeZone> Active = new List<TraderSafeZone>();

	private void OnEnable()
	{
		if (!Active.Contains(this))
		{
			Active.Add(this);
		}
	}

	private void OnDisable()
	{
		Active.Remove(this);
	}

	public static bool TryNearest(Vector3 point, float maxDistance, out Vector3 centre, out float radius)
	{
		centre = point;
		radius = 0f;
		float num = maxDistance;
		for (int num2 = Active.Count - 1; num2 >= 0; num2--)
		{
			TraderSafeZone traderSafeZone = Active[num2];
			if (traderSafeZone == null)
			{
				Active.RemoveAt(num2);
			}
			else if (!(traderSafeZone.Radius < 2f))
			{
				Vector3 vector = point - traderSafeZone.transform.position;
				if (!(vector.y > traderSafeZone.Up) && !(vector.y < 0f - traderSafeZone.Down))
				{
					vector.y = 0f;
					float magnitude = vector.magnitude;
					if (!(magnitude > num))
					{
						num = magnitude;
						centre = traderSafeZone.transform.position;
						radius = traderSafeZone.Radius;
					}
				}
			}
		}
		return radius > 0f;
	}

	public static bool Contains(Vector3 point)
	{
		for (int num = Active.Count - 1; num >= 0; num--)
		{
			TraderSafeZone traderSafeZone = Active[num];
			if (traderSafeZone == null)
			{
				Active.RemoveAt(num);
			}
			else
			{
				Vector3 vector = point - traderSafeZone.transform.position;
				if (!(vector.y > traderSafeZone.Up) && !(vector.y < 0f - traderSafeZone.Down))
				{
					vector.y = 0f;
					if (vector.sqrMagnitude <= traderSafeZone.Radius * traderSafeZone.Radius)
					{
						return true;
					}
				}
			}
		}
		return false;
	}
}
