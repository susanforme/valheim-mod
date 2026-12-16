using System;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class WreckBob : MonoBehaviour
{
	private Quaternion rest;

	private float draft;

	private float x;

	private float z;

	private bool ready;

	internal float Share = 0.4f;

	private void Start()
	{
		rest = transform.rotation;
		string prefabName = Utils.GetPrefabName(gameObject);
		Renderer[] componentsInChildren;
		if (prefabName.StartsWith("frozenship", StringComparison.OrdinalIgnoreCase) || prefabName.IndexOf("vikingship", StringComparison.OrdinalIgnoreCase) >= 0)
		{
			ZNetView component = GetComponent<ZNetView>();
			int num = ((component != null && component.IsValid()) ? component.GetZDO().m_uid.GetHashCode() : Mathf.RoundToInt(transform.position.x * 7f + transform.position.z * 13f));
			Quaternion rotation = transform.rotation;
			transform.rotation = Quaternion.identity;
			Bounds bounds = default;
			bool flag = false;
			componentsInChildren = GetComponentsInChildren<Renderer>();
			foreach (Renderer renderer in componentsInChildren)
			{
				if (!(renderer is ParticleSystemRenderer) && !(renderer is TrailRenderer) && !(renderer is LineRenderer))
				{
					if (!flag)
					{
						bounds = renderer.bounds;
						flag = true;
					}
					else
					{
						bounds.Encapsulate(renderer.bounds);
					}
				}
			}
			transform.rotation = rotation;
			Vector3 axis = ((flag && bounds.size.x > bounds.size.z) ? Vector3.right : Vector3.forward);
			rest *= Quaternion.AngleAxis(((num & 1) == 0) ? 45f : (-45f), axis);
			transform.rotation = rest;
			Share = Mathf.Min(Share, 0.25f);
		}
		x = transform.position.x;
		z = transform.position.z;
		Bounds bounds2 = default;
		bool flag2 = false;
		componentsInChildren = GetComponentsInChildren<Renderer>();
		foreach (Renderer renderer2 in componentsInChildren)
		{
			if (!(renderer2 is ParticleSystemRenderer) && !(renderer2 is TrailRenderer) && !(renderer2 is LineRenderer))
			{
				if (!flag2)
				{
					bounds2 = renderer2.bounds;
					flag2 = true;
				}
				else
				{
					bounds2.Encapsulate(renderer2.bounds);
				}
			}
		}
		draft = (flag2 ? ((0f - Share) * bounds2.size.y - (bounds2.min.y - transform.position.y)) : 0f);
		ready = true;
	}

	private void LateUpdate()
	{
		if (ready)
		{
			_ = transform.position;
			float num = Level(x, z);
			float num2 = Level(x + 2.5f, z);
			float num3 = Level(x, z + 2.5f);
			if (!(num < -5000f) && !(num2 < -5000f) && !(num3 < -5000f))
			{
				float num4 = Mathf.Clamp(Mathf.Atan2(num2 - num, 2.5f) * 57.29578f, -6f, 6f);
				float num5 = Mathf.Clamp(Mathf.Atan2(num3 - num, 2.5f) * 57.29578f, -6f, 6f);
				transform.position = new Vector3(x, num + (SeaWater.Level - SeaWater.Level) + draft, z);
				transform.rotation = Quaternion.Euler(0f - num4, 0f, num5) * rest;
			}
		}
	}

	private static float Level(float wx, float wz)
	{
		return Floating.GetLiquidLevel(new Vector3(wx, SeaWater.Level, wz), 1f, LiquidType.Water);
	}
}
