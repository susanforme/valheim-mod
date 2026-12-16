using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class FxRig : MonoBehaviour
{
	internal Character Owner;

	internal Transform Follow;

	internal Vector3 Offset;

	internal bool Yaw;

	internal bool Fixed;

	internal string Effect = "";

	internal readonly List<Action<float>> Ticks = new List<Action<float>>();

	private void LateUpdate()
	{
		if (Fixed)
		{
			transform.rotation = Quaternion.identity;
			float time = Time.time;
			for (int i = 0; i < Ticks.Count; i++)
			{
				try
				{
					Ticks[i](time);
				}
				catch (Exception)
				{
					Ticks.RemoveAt(i);
					i--;
				}
			}
			return;
		}
		if (Follow == null || Owner == null)
		{
			UnityEngine.Object.Destroy(gameObject);
			return;
		}
		Quaternion quaternion = (Yaw ? Quaternion.Euler(0f, Owner.transform.eulerAngles.y, 0f) : Quaternion.identity);
		transform.position = Follow.position + quaternion * Offset;
		transform.rotation = quaternion;
		float time2 = Time.time;
		for (int j = 0; j < Ticks.Count; j++)
		{
			try
			{
				Ticks[j](time2);
			}
			catch (Exception)
			{
				Ticks.RemoveAt(j);
				j--;
			}
		}
	}
}
