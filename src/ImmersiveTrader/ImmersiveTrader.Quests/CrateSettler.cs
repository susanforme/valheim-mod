using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class CrateSettler : MonoBehaviour
{
	private static readonly string[] Props = new string[4] { "piece_chest_barrel", "dvergrprops_barrel", "dvergrprops_crate", "CastleKit_braided_box01" };

	private static Bounds BoundsOf(Transform t)
	{
		Renderer[] array = (from r in t.GetComponentsInChildren<Renderer>()
			where !(r is ParticleSystemRenderer)
			select r).ToArray();
		if (array.Length == 0)
		{
			return new Bounds(t.position, Vector3.zero);
		}
		Bounds bounds = array[0].bounds;
		Renderer[] array2 = array;
		foreach (Renderer renderer in array2)
		{
			bounds.Encapsulate(renderer.bounds);
		}
		return bounds;
	}

	private static float Support(Transform piece, Bounds b, out Collider on)
	{
		on = null;
		float num = ((ZoneSystem.instance != null) ? ZoneSystem.instance.GetGroundHeight(b.center) : b.min.y);
		int mask = LayerMask.GetMask("Default", "static_solid", "terrain", "piece", "Default_small");
		Vector3[] array = new Vector3[5]
		{
			Vector3.zero,
			new Vector3(0.6f, 0f, 0.6f),
			new Vector3(-0.6f, 0f, 0.6f),
			new Vector3(0.6f, 0f, -0.6f),
			new Vector3(-0.6f, 0f, -0.6f)
		};
		for (int i = 0; i < array.Length; i++)
		{
			Vector3 vector = array[i];
			foreach (RaycastHit item in from h in Physics.RaycastAll(new Vector3(b.center.x + vector.x * b.extents.x, b.min.y + 0.3f, b.center.z + vector.z * b.extents.z), Vector3.down, 12f, mask, QueryTriggerInteraction.Ignore)
				orderby h.distance
				select h)
			{
				if (!item.collider.transform.IsChildOf(piece) && !(item.collider.GetComponentInParent<Character>() != null))
				{
					if (item.point.y > num)
					{
						num = item.point.y;
						on = item.collider;
					}
					break;
				}
			}
		}
		return num;
	}

	private IEnumerator Start()
	{
		yield return new WaitForSeconds(1f);
		Physics.SyncTransforms();
		List<Transform> list = new List<Transform>();
		foreach (Transform item in base.transform)
		{
			if (item.name.StartsWith("ImmersiveTrader_Board_", StringComparison.Ordinal))
			{
				string prefab = item.name.Substring("ImmersiveTrader_Board_".Length);
				if (Props.Any((string g) => prefab.StartsWith(g, StringComparison.OrdinalIgnoreCase)))
				{
					list.Add(item);
				}
			}
		}
		list = list.OrderBy((Transform p) => BoundsOf(p).min.y).ToList();
		int num = 0;
		Collider on;
		for (int num2 = 0; num2 < 3; num2++)
		{
			bool flag = false;
			foreach (Transform item2 in list)
			{
				Bounds b = BoundsOf(item2);
				float num3 = Support(item2, b, out on) - b.min.y;
				if (!(Mathf.Abs(num3) < 0.03f) && !(Mathf.Abs(num3) > 4f))
				{
					item2.position += Vector3.up * num3;
					Physics.SyncTransforms();
					flag = true;
					num++;
				}
			}
			if (!flag)
			{
				break;
			}
		}
		float num4 = ((transform.parent != null) ? transform.parent.position.y : transform.position.y);
		int num5 = 0;
		foreach (Transform item3 in list)
		{
			if (item3.gameObject.activeSelf)
			{
				Bounds b2 = BoundsOf(item3);
				float num6 = Support(item3, b2, out Collider on2);
				if ((!(on2 != null) || !on2.transform.IsChildOf(transform)) && Mathf.Abs(num6 - num4) > 0.7f)
				{
					item3.gameObject.SetActive(value: false);
					num5++;
					Physics.SyncTransforms();
				}
			}
		}
		if (num5 > 0)
		{
			for (int num7 = 0; num7 < 2; num7++)
			{
				bool flag2 = false;
				foreach (Transform item4 in list)
				{
					if (item4.gameObject.activeSelf)
					{
						Bounds b3 = BoundsOf(item4);
						float num8 = Support(item4, b3, out on) - b3.min.y;
						if (!(Mathf.Abs(num8) < 0.03f) && !(Mathf.Abs(num8) > 4f))
						{
							item4.position += Vector3.up * num8;
							Physics.SyncTransforms();
							flag2 = true;
						}
					}
				}
				if (!flag2)
				{
					break;
				}
			}
		}
		Plugin.Instance.LoggerGarden("Caravan wagon: " + list.Count + " crate/barrel piece(s), " + num + " move(s) to rest on the wagon, on each other or on the ground, " + num5 + " left out (on a slope or a rock).");
	}
}
