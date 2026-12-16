using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class RopeArms : MonoBehaviour
{
	private const float HandStep = 0.6f;

	private const float Reach = 0.22f;

	private const float Lift = 0.1f;

	private const float Ahead = 0.3f;

	internal float Rope = 1.8f;

	internal float Travelled;

	internal Vector3 Along = Vector3.forward;

	private Transform armL;

	private Transform foreL;

	private Transform handL;

	private Transform armR;

	private Transform foreR;

	private Transform handR;

	private void Awake()
	{
		armL = Utils.FindChild(transform, "LeftArm");
		foreL = Utils.FindChild(transform, "LeftForeArm");
		handL = Utils.FindChild(transform, "LeftHand");
		armR = Utils.FindChild(transform, "RightArm");
		foreR = Utils.FindChild(transform, "RightForeArm");
		handR = Utils.FindChild(transform, "RightHand");
		if (armL == null || armR == null)
		{
			Host.Log.LogWarning("IT dung rope: the player's arm bones were not found; the arms stay as the game moves them.");
		}
	}

	private void LateUpdate()
	{
		float num = Travelled / 1.2f;
		Grip(armL, foreL, handL, -1f, num);
		Grip(armR, foreR, handR, 1f, num + 0.5f);
	}

	private void Grip(Transform arm, Transform fore, Transform hand, float side, float phase)
	{
		if (!(arm == null) && !(fore == null) && !(hand == null))
		{
			float num = phase - Mathf.Floor(phase);
			float num2;
			float num3;
			if (num < 0.5f)
			{
				num2 = Mathf.Lerp(0.22f, -0.22f, num * 2f);
				num3 = 0f;
			}
			else
			{
				float num4 = (num - 0.5f) * 2f;
				num2 = Mathf.Lerp(-0.22f, 0.22f, num4);
				num3 = Mathf.Sin(num4 * MathF.PI) * 0.1f;
			}
			Vector3 forward = transform.forward;
			forward.y = 0f;
			forward = ((forward.sqrMagnitude > 0.01f) ? forward.normalized : Along);
			Vector3 normalized = Vector3.Cross(Vector3.up, forward).normalized;
			Vector3 vector = transform.position + Vector3.up * (Rope - num3) + forward * (0.3f + num2) + normalized * side * 0.06f;
			Vector3 vector2 = Vector3.Lerp(arm.position, vector, 0.5f) + normalized * side * 0.12f + forward * 0.08f;
			Aim(arm, fore.position - arm.position, vector2 - arm.position);
			Aim(fore, hand.position - fore.position, vector - fore.position);
		}
	}

	private static void Aim(Transform bone, Vector3 from, Vector3 to)
	{
		if (!(from.sqrMagnitude < 1E-08f) && !(to.sqrMagnitude < 1E-08f))
		{
			bone.rotation = Quaternion.FromToRotation(from, to) * bone.rotation;
		}
	}
}
