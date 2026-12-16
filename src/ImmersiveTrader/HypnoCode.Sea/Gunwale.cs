using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class Gunwale
{
	private static readonly float[] Along = new float[3] { -0.3f, 0.27f, 0.06f };

	private const float HalfStretch = 0.8f;

	private const float Margin = 0.45f;

	internal static float FirstSide(bool drakkar, int index)
	{
		if (!(drakkar ? (index == 3) : (index == 2)))
		{
			return -1f;
		}
		return 1f;
	}

	private static List<BoxCollider> Walkways(Ship ship, float side)
	{
		string text = ((side > 0f) ? "platformR" : "platformL");
		List<BoxCollider> list = new List<BoxCollider>();
		BoxCollider[] componentsInChildren = ship.GetComponentsInChildren<BoxCollider>();
		foreach (BoxCollider boxCollider in componentsInChildren)
		{
			if (boxCollider.enabled && boxCollider.name.StartsWith("platform", StringComparison.Ordinal) && boxCollider.transform.parent != null && boxCollider.transform.parent.name == text)
			{
				list.Add(boxCollider);
			}
		}
		list.Sort((BoxCollider a, BoxCollider b) => ship.transform.InverseTransformPoint(a.transform.TransformPoint(a.center)).z.CompareTo(ship.transform.InverseTransformPoint(b.transform.TransformPoint(b.center)).z));
		return list;
	}

	private static bool Ends(Ship ship, BoxCollider box, out Vector3 aft, out Vector3 fore)
	{
		aft = (fore = Vector3.zero);
		Vector3 vector = box.center + Vector3.up * (box.size.y * 0.5f);
		float num = box.size.z * 0.5f - 0.45f / box.transform.TransformVector(Vector3.forward).magnitude;
		if (num <= 0f)
		{
			return false;
		}
		aft = ship.transform.InverseTransformPoint(box.transform.TransformPoint(vector - Vector3.forward * num));
		fore = ship.transform.InverseTransformPoint(box.transform.TransformPoint(vector + Vector3.forward * num));
		if (aft.z > fore.z)
		{
			Vector3 vector2 = aft;
			aft = fore;
			fore = vector2;
		}
		return true;
	}

	internal static bool Slot(Ship ship, int index, bool boarding, float side, out Vector3 start, out Vector3 end)
	{
		start = (end = Vector3.zero);
		List<BoxCollider> list = Walkways(ship, side);
		if (list.Count >= 3)
		{
			int index2;
			switch (index)
			{
			default:
				index2 = 0;
				break;
			case 1:
			case 3:
				index2 = 1;
				break;
			case 2:
				index2 = list.Count - 1;
				break;
			}
			if (!Ends(ship, list[index2], out start, out end))
			{
				return false;
			}
			if (boarding && (index == 1 || index == 3))
			{
				Vector3 vector = (start + end) * 0.5f;
				if (index == 1)
				{
					start = vector;
				}
				else
				{
					end = vector;
				}
			}
			return true;
		}
		BoxCollider floatCollider = ship.m_floatCollider;
		if (floatCollider == null)
		{
			return false;
		}
		float z = ship.transform.InverseTransformPoint(floatCollider.transform.TransformPoint(floatCollider.center + new Vector3(0f, 0f, Along[Mathf.Clamp(index, 0, Along.Length - 1)] * floatCollider.size.z))).z;
		if (Point(ship, side, z - 0.8f, out start))
		{
			return Point(ship, side, z + 0.8f, out end);
		}
		return false;
	}

	internal static bool Point(Ship ship, float side, float z, out Vector3 point)
	{
		point = Vector3.zero;
		if (ship == null || ship.m_floatCollider == null)
		{
			return false;
		}
		float num = float.MaxValue;
		foreach (BoxCollider item in Walkways(ship, side))
		{
			if (Ends(ship, item, out var aft, out var fore))
			{
				float num2 = Mathf.Clamp(z, aft.z, fore.z);
				if (!(Mathf.Abs(num2 - z) >= num))
				{
					num = Mathf.Abs(num2 - z);
					point = Vector3.Lerp(aft, fore, Mathf.InverseLerp(aft.z, fore.z, num2));
				}
			}
		}
		if (num < float.MaxValue)
		{
			return true;
		}
		BoxCollider floatCollider = ship.m_floatCollider;
		Transform transform = ship.transform;
		float num3 = PirateShip.HalfBeam(ship) + 1.2f;
		float y = transform.InverseTransformPoint(floatCollider.transform.TransformPoint(floatCollider.center)).y + 4f;
		float num4 = float.NaN;
		float num5 = float.NegativeInfinity;
		for (float num6 = num3; num6 >= 0.4f; num6 -= 0.08f)
		{
			float num7 = float.NegativeInfinity;
			RaycastHit[] array = Physics.RaycastAll(transform.TransformPoint(new Vector3(side * num6, y, z)), -transform.up, 8f, -1, QueryTriggerInteraction.Ignore);
			for (int i = 0; i < array.Length; i++)
			{
				RaycastHit raycastHit = array[i];
				if (DeckGrid.Counts(raycastHit.collider, ship))
				{
					string text = raycastHit.collider.name.ToLowerInvariant();
					if (!text.Contains("ladder") && !text.Contains("control"))
					{
						num7 = Mathf.Max(num7, transform.InverseTransformPoint(raycastHit.point).y);
					}
				}
			}
			if (!float.IsNegativeInfinity(num7))
			{
				if (float.IsNaN(num4))
				{
					num4 = num6;
				}
				if (num6 < num4 - 0.35f)
				{
					break;
				}
				if (num7 > num5)
				{
					num5 = num7;
					point = new Vector3(side * num6, num7, z);
				}
			}
		}
		return !float.IsNegativeInfinity(num5);
	}
}
