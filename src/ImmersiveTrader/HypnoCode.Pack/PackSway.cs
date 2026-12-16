using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Pack;

[DefaultExecutionOrder(50)]
internal sealed class PackSway : MonoBehaviour
{
	private struct Spring
	{
		internal float Value;

		internal float Speed;

		internal void Step(float target, float dt, float least, float most)
		{
			Speed += ((target - Value) * 18f * 18f - 16.199999f * Speed) * dt;
			Value += Speed * dt;
			if (Value > most)
			{
				Value = most;
				if (Speed > 0f)
				{
					Speed = 0f;
				}
			}
			if (Value < least)
			{
				Value = least;
				if (Speed < 0f)
				{
					Speed = 0f;
				}
			}
		}
	}

	internal sealed class Stack
	{
		internal Transform Node;

		internal Vector3 Pivot;

		internal PackAnchor[] Anchors;

		internal PackAnchor[] Under;

		internal float Lift;

		internal Vector3[] Now = new Vector3[5];
	}

	private const float MaxPitch = 6f;

	private const float MaxRoll = 5f;

	private const float MaxHop = 0.05f;

	private const float MostTurn = 25f;

	private const float MostLift = 0.4f;

	private const float Rising = 1.5f;

	private const float Settling = 0.25f;

	private const float Stiffness = 18f;

	private const float Damping = 0.45f;

	private Stack[] stacks;

	private float stride = 1.5f;

	private Spring pitch;

	private Spring roll;

	private Spring hop;

	private Vector3 last;

	private Vector3 velocity;

	private float heading;

	private float forward;

	private float gain;

	private float turning;

	private float phase;

	private bool started;

	internal void Init(List<Stack> loads, float step)
	{
		stacks = loads.ToArray();
		stride = Mathf.Max(0.5f, step);
	}

	private void LateUpdate()
	{
		if (stacks == null)
		{
			return;
		}
		Swing(Time.deltaTime);
		Quaternion quaternion = Quaternion.AngleAxis(roll.Value, Vector3.forward) * Quaternion.AngleAxis(pitch.Value, Vector3.right);
		Matrix4x4 worldToLocalMatrix = transform.worldToLocalMatrix;
		Stack[] array = stacks;
		foreach (Stack stack in array)
		{
			if (stack.Node == null)
			{
				continue;
			}
			Vector3 zero = Vector3.zero;
			Vector3 zero2 = Vector3.zero;
			for (int j = 0; j < 5; j++)
			{
				stack.Now[j] = worldToLocalMatrix.MultiplyPoint3x4(stack.Anchors[j].World());
				zero2 += stack.Now[j] / 5f;
				zero += stack.Anchors[j].Rest / 5f;
			}
			Quaternion to = Quaternion.identity;
			Vector3 lhs = stack.Anchors[1].Rest - stack.Anchors[2].Rest;
			Vector3 rhs = stack.Anchors[4].Rest - stack.Anchors[3].Rest;
			Vector3 lhs2 = stack.Now[1] - stack.Now[2];
			Vector3 rhs2 = stack.Now[4] - stack.Now[3];
			Vector3 upwards = Vector3.Cross(lhs, rhs);
			Vector3 upwards2 = Vector3.Cross(lhs2, rhs2);
			if (upwards.sqrMagnitude > 1E-06f && upwards2.sqrMagnitude > 1E-06f)
			{
				to = Quaternion.LookRotation(lhs2, upwards2) * Quaternion.Inverse(Quaternion.LookRotation(lhs, upwards));
			}
			to = Quaternion.RotateTowards(Quaternion.identity, to, 25f);
			Vector3 vector = zero2 + to * (stack.Pivot - zero);
			if (stack.Under != null && stack.Under.Length != 0)
			{
				Quaternion quaternion2 = Quaternion.Inverse(to);
				float a = 0f;
				PackAnchor[] under = stack.Under;
				foreach (PackAnchor packAnchor in under)
				{
					a = Mathf.Max(a, (quaternion2 * (worldToLocalMatrix.MultiplyPoint3x4(packAnchor.World()) - vector) + stack.Pivot).y - packAnchor.Rest.y);
				}
				a = Mathf.Min(a, 0.4f);
				stack.Lift = Mathf.MoveTowards(stack.Lift, a, Time.deltaTime * ((a > stack.Lift) ? 1.5f : 0.25f));
				vector += to * Vector3.up * stack.Lift;
			}
			stack.Node.localRotation = to * quaternion;
			stack.Node.localPosition = vector + to * Vector3.up * hop.Value;
		}
	}

	private void Swing(float dt)
	{
		if (dt <= 0f)
		{
			return;
		}
		Vector3 position = transform.position;
		float y = transform.eulerAngles.y;
		Vector3 vector = position - last;
		if (!started || vector.sqrMagnitude > 25f || dt > 0.25f)
		{
			started = true;
			last = position;
			heading = y;
			velocity = Vector3.zero;
			forward = (gain = (turning = 0f));
			pitch = (roll = (hop = default));
			return;
		}
		last = position;
		vector.y = 0f;
		float t = 1f - Mathf.Exp((0f - dt) * 8f);
		velocity = Vector3.Lerp(velocity, vector / dt, t);
		Vector3 vector2 = transform.forward;
		vector2.y = 0f;
		float num = Vector3.Dot(velocity, vector2.normalized);
		gain = Mathf.Lerp(gain, (num - forward) / dt, t);
		forward = num;
		turning = Mathf.Lerp(turning, Mathf.DeltaAngle(heading, y) * (MathF.PI / 180f) / dt, t);
		heading = y;
		float magnitude = velocity.magnitude;
		float num2 = Mathf.Clamp01((magnitude - 0.15f) / 1.5f);
		if (num2 > 0f)
		{
			phase = Mathf.Repeat(phase + magnitude / stride * 2f * MathF.PI * dt, MathF.PI * 2f);
		}
		float num3 = Mathf.Clamp01((magnitude - 2f) / 5f);
		float target = (0f - gain) * 1.2f + num2 * (1.8f + 1.4f * num3) * Mathf.Sin(2f * phase);
		float target2 = turning * magnitude * 0.9f + num2 * (2.8f + 1f * num3) * Mathf.Sin(phase);
		float target3 = num2 * (0.025f + 0.025f * num3) * Mathf.Abs(Mathf.Sin(phase)) * 1.4f;
		for (float num4 = dt; num4 > 0f; num4 -= 1f / 120f)
		{
			float dt2 = Mathf.Min(num4, 1f / 120f);
			pitch.Step(target, dt2, -6f, 6f);
			roll.Step(target2, dt2, -5f, 5f);
			hop.Step(target3, dt2, 0f, 0.05f);
		}
	}
}
