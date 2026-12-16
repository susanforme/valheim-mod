using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SlideZone : MonoBehaviour
{
	internal static readonly List<SlideZone> All = new List<SlideZone>();

	internal Vector3 Size = new Vector3(20f, 20f, 20f);

	internal float Steer = 7f;

	internal float Response = 5f;

	private void OnEnable()
	{
		All.Add(this);
	}

	private void OnDisable()
	{
		All.Remove(this);
	}

	internal bool Contains(Vector3 world)
	{
		Vector3 vector = transform.InverseTransformPoint(world);
		if (Mathf.Abs(vector.x) <= Size.x / 2f && Mathf.Abs(vector.y) <= Size.y / 2f)
		{
			return Mathf.Abs(vector.z) <= Size.z / 2f;
		}
		return false;
	}

	internal static SlideZone At(Vector3 world)
	{
		foreach (SlideZone item in All)
		{
			if (item != null && item.Contains(world))
			{
				return item;
			}
		}
		return null;
	}
}
