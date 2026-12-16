using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class BroDelver : Brother
{
	internal const int Dive = 40;

	internal const int Tunnel = 41;

	internal const int Lock = 42;

	internal const int SnareCast = 44;

	private float nextBurrow;

	private float nextSnare;

	private Vector3 lockAt;

	private int clawSide;

	private float dustAt;

	internal override string MeshName => "burrower";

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

	protected override float ClawTimeout => 1.5f;

	protected override float ClawRecover => 1f;

	protected override string RiteTrigger => "attack_taunt";

	internal override float HeightFactor => 1f;

	internal override float Radius => 0.48f;

	internal override Color GlowColor => new Color(0.7f, 0.55f, 0.25f);

	internal override float ClawRange => 2.5f;

	internal override float ClawSlash => 36f;

	internal override float ClawWind => 0.6f;

	internal override float ClawGap => 2f;

	internal override bool SkipMotion
	{
		get
		{
			if (phase != 40 && phase != 41)
			{
				return phase == 42;
			}
			return true;
		}
	}

	protected override string KindAnim(int ph)
	{
		return ph switch
		{
			40 => "attack_jump",
			44 => "attack_taunt",
			_ => null,
		};
	}

	protected override float AnimSpeed(int ph)
	{
		if (ph != 44)
		{
			return 1f;
		}
		return 1.6f;
	}

	protected override bool Invisible(int ph)
	{
		if (ph != 41)
		{
			return ph == 42;
		}
		return true;
	}

	protected override void KindLook(int ph, float age, ref float leanTo, ref float squashTo, ref float sinkTo, ref float glowTo)
	{
		float num = Brother.MidHeight() * HeightFactor;
		switch (ph)
		{
		case 40:
			sinkTo = num * 1.1f * Mathf.Clamp01((age - ((donor != null) ? 0.85f : 0f)) / 0.7f);
			break;
		case 41:
		case 42:
			sinkTo = num * 1.2f;
			break;
		case 44:
			leanTo = 16f;
			glowTo = 0.9f;
			break;
		}
	}

	protected override void KindPose(int ph, float age, ref float legL, ref float legR, ref float armL, ref float armR, ref float blade)
	{
		switch (ph)
		{
		case 40:
			armL = 40f;
			armR = 40f;
			break;
		case 44:
		{
			float num = Mathf.SmoothStep(0f, 1f, age / 0.5f);
			armL = 75f * num;
			armR = 75f * num;
			break;
		}
		}
	}

	protected override void KindEffects(int ph, float age)
	{
		if ((ph == 40 || ph == 41) && Time.time > dustAt)
		{
			dustAt = Time.time + 0.3f;
			Fx.Play("fx_footstep_mud_run", transform.position, Quaternion.identity, 2f, 1.5f);
		}
	}

	protected override void Think(Character t, float d)
	{
		if (nextBurrow == 0f)
		{
			float time = Time.time;
			nextBurrow = time + 9f;
			nextSnare = time + 5f;
		}
		if (Time.time >= nextSnare && d < 22f && d > 3f)
		{
			nextSnare = Time.time + 11f;
			nview.GetZDO().Set("br_a", t.transform.position + t.GetVelocity() * 0.5f);
			Hold();
			Begin(44);
		}
		else if (Time.time >= nextBurrow && d > 4f && d < 24f)
		{
			nextBurrow = Time.time + Random.Range(14f, 18f);
			Hold();
			Begin(40);
		}
		else
		{
			base.Think(t, d);
		}
	}

	protected override bool KindPhase(int ph, float t)
	{
		Character character = target;
		switch (ph)
		{
		case 44:
		{
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			bool num;
			if (!(donor != null))
			{
				num = t >= 0.6f;
			}
			else
			{
				if (animHit && t >= 0.3f)
				{
					goto IL_0094;
				}
				num = t >= 1.6f;
			}
			if (num)
			{
				goto IL_0094;
			}
			goto IL_00e8;
		}
		case 40:
			Hold();
			if (t >= ((donor != null) ? 1.05f : 0.7f))
			{
				if (capsule != null)
				{
					capsule.enabled = false;
				}
				body.useGravity = false;
				Begin(41);
			}
			return true;
		case 41:
		{
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
			if (character == null)
			{
				Surface(transform.position);
				return true;
			}
			Vector3 vector2 = character.transform.position - transform.position;
			vector2.y = 0f;
			float magnitude = vector2.magnitude;
			if (magnitude < 4f || t > 3.2f)
			{
				lockAt = character.transform.position;
				nview.GetZDO().Set("br_b", lockAt);
				BogZone.Spawn(lockAt, 2, 2.4f, 0f, 1f, base.character);
				Begin(42);
				return true;
			}
			Vector3 vector3 = vector2 / magnitude * 7.5f * Time.fixedDeltaTime;
			Vector3 vector4 = transform.position + vector3;
			vector4.y = Brother.Ground(vector4);
			body.position = vector4;
			transform.position = vector4;
			Face(vector2);
			return true;
		}
		case 42:
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
			if (t >= 1f)
			{
				Vector3 vector = lockAt;
				vector.y = Brother.Ground(vector);
				Surface(vector);
				Burst(vector, 2.4f, 0f, 48f, 55f);
				Fx.Play("vfx_troll_groundslam", vector, Quaternion.identity, 3f, 0.8f);
				Begin(9);
			}
			return true;
		default:
			{
				return false;
			}
			IL_00e8:
			return true;
			IL_0094:
			BogZone.Spawn(nview.GetZDO().GetVec3("br_a", transform.position), 1, 4f, 8f, 1.2f, base.character);
			Begin((donor != null) ? 9 : 0);
			goto IL_00e8;
		}
	}

	private void Surface(Vector3 at)
	{
		body.position = at;
		transform.position = at;
		if (capsule != null)
		{
			capsule.enabled = true;
		}
		body.useGravity = true;
		if (phase != 9)
		{
			Begin(9);
		}
	}
}
