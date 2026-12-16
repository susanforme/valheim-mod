using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class BroGhoul : Brother
{
	internal const int Crouch = 20;

	internal const int Leap = 21;

	internal const int Land = 22;

	private float nextPounce;

	private Vector3 leapFrom;

	private Vector3 leapTo;

	private int clawSide;

	internal override string MeshName => "horror";

	protected override string ClawTrigger
	{
		get
		{
			clawSide ^= 1;
			if (clawSide != 0)
			{
				return "attack_claw1";
			}
			return "attack_claw0";
		}
	}

	protected override float ClawTimeout => 1.3f;

	protected override float ClawRecover => 0.85f;

	protected override string RiteTrigger => "attack_taunt";

	internal override float HeightFactor => 0.85f;

	internal override float Radius => 0.5f;

	internal override Color GlowColor => new Color(0.5f, 1f, 0.3f);

	internal override float ClawRange => 2.4f;

	internal override float ClawSlash => 32f;

	internal override bool Quadruped => true;

	internal override float WalkAmplitude => 24f;

	internal override float ClawWind => 0.42f;

	internal override float ClawGap => 1.5f;

	internal override bool SkipMotion => phase == 21;

	protected override string KindAnim(int ph)
	{
		if (ph != 20)
		{
			return null;
		}
		return "attack_jump";
	}

	protected override void KindLook(int ph, float age, ref float leanTo, ref float squashTo, ref float sinkTo, ref float glowTo)
	{
		switch (ph)
		{
		case 20:
			leanTo = 26f;
			squashTo = 0.72f;
			glowTo = 0.8f;
			break;
		case 21:
			leanTo = 38f;
			squashTo = 1.18f;
			break;
		case 22:
			leanTo = 20f;
			squashTo = 0.85f;
			break;
		}
	}

	protected override void KindPose(int ph, float age, ref float legL, ref float legR, ref float armL, ref float armR, ref float blade)
	{
		switch (ph)
		{
		case 20:
			legL = 20f;
			legR = 20f;
			armL = -12f;
			armR = -12f;
			break;
		case 21:
			legL = -32f;
			legR = -32f;
			armL = 55f;
			armR = 55f;
			break;
		case 22:
			legL = 0f;
			legR = 0f;
			armL = 30f;
			armR = 30f;
			break;
		}
	}

	protected override void Think(Character t, float d)
	{
		if (nextPounce == 0f)
		{
			nextPounce = Time.time + 6f;
		}
		if (Time.time >= nextPounce && d > 4.5f && d < 16f)
		{
			nextPounce = Time.time + UnityEngine.Random.Range(13f, 17f);
			BehindSpot(t);
			Hold();
			Begin(20);
		}
		else
		{
			base.Think(t, d);
		}
	}

	private void BehindSpot(Character t)
	{
		Vector3 position = t.transform.position;
		Vector3 vector = t.transform.forward;
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.01f)
		{
			vector = (transform.position - position).normalized;
		}
		vector.Normalize();
		Vector3 vector2 = position - vector * 1.9f;
		if (Physics.Linecast(position + Vector3.up, vector2 + Vector3.up, Brother.SolidMask) || Physics.CheckSphere(vector2 + Vector3.up * 1f, 0.5f, Brother.SolidMask))
		{
			vector2 = position - vector * 1f;
		}
		vector2.y = Brother.Ground(vector2);
		leapFrom = transform.position;
		leapTo = vector2;
	}

	protected override bool KindPhase(int ph, float t)
	{
		switch (ph)
		{
		case 20:
			Hold();
			if (target != null)
			{
				Face(target.transform.position - transform.position);
			}
			if (t >= ((donor != null) ? 0.9f : 0.55f))
			{
				leapFrom = transform.position;
				if (capsule != null)
				{
					capsule.isTrigger = true;
				}
				Begin(21);
			}
			return true;
		case 21:
		{
			float num2 = Mathf.Clamp01(t / ((donor != null) ? 0.55f : 0.5f));
			Vector3 position = Vector3.Lerp(leapFrom, leapTo, num2);
			position.y += 1.9f * Mathf.Sin(num2 * MathF.PI);
			body.position = position;
			transform.position = position;
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
			Face(leapTo - leapFrom);
			if (num2 >= 1f)
			{
				if (capsule != null)
				{
					capsule.isTrigger = false;
				}
				body.useGravity = true;
				if (target != null)
				{
					Face(target.transform.position - transform.position);
				}
				Begin(22);
			}
			return true;
		}
		case 22:
		{
			Hold();
			if (target != null)
			{
				Face(target.transform.position - transform.position);
			}
			bool num;
			if (!(donor != null))
			{
				num = t >= 0.18f;
			}
			else
			{
				if (animHit)
				{
					goto IL_021c;
				}
				num = t >= 0.45f;
			}
			if (num)
			{
				goto IL_021c;
			}
			goto IL_0258;
		}
		default:
			{
				return false;
			}
			IL_021c:
			Claw(2.8f, 80f, 48f, 0f, 18f);
			nextClaw = Time.time + 1.2f;
			Begin(2);
			goto IL_0258;
			IL_0258:
			return true;
		}
	}
}
