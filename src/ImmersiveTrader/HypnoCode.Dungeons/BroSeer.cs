using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class BroSeer : Brother
{
	internal const int Bolt = 30;

	internal const int Mist = 31;

	internal const int Mend = 32;

	private float nextBolt;

	private float nextMist;

	private float nextMend;

	private Brother mendTarget;

	internal override string MeshName => "sentinel";

	protected override string ClawTrigger => "attack_poke";

	protected override float ClawTimeout => 1.9f;

	protected override float ClawRecover => 1.1f;

	protected override string RiteTrigger => "attack_protect";

	internal override float HeightFactor => 1.1f;

	internal override float Radius => 0.42f;

	internal override Color GlowColor => new Color(0.35f, 1f, 0.4f);

	protected override string KindAnim(int ph)
	{
		switch (ph)
		{
		default:
			return null;
		case 32:
			return "attack_protect";
		case 30:
		case 31:
			return "attack_cast";
		}
	}

	protected override float AnimSpeed(int ph)
	{
		switch (ph)
		{
		default:
			return 1f;
		case 32:
			return 1.3f;
		case 30:
		case 31:
			return 1.35f;
		}
	}

	protected override void KindLook(int ph, float age, ref float leanTo, ref float squashTo, ref float sinkTo, ref float glowTo)
	{
		if (ph == 30 || ph == 31 || ph == 32)
		{
			leanTo = -14f * Mathf.Clamp01(age / 0.5f);
			glowTo = 1.4f * Mathf.Clamp01(age / 0.5f);
		}
	}

	protected override void KindPose(int ph, float age, ref float legL, ref float legR, ref float armL, ref float armR, ref float blade)
	{
		if (ph == 30 || ph == 31 || ph == 32)
		{
			float num = Mathf.SmoothStep(0f, 1f, age / 0.5f);
			armL = 72f * num;
			armR = 72f * num;
		}
	}

	protected override void Think(Character t, float d)
	{
		if (nextBolt == 0f)
		{
			float time = Time.time;
			nextBolt = time + 1.5f;
			nextMist = time + 8f;
			nextMend = time + 12f;
		}
		Face(t.transform.position - transform.position);
		if (Time.time >= nextMend && NeedsMending() != null)
		{
			mendTarget = NeedsMending();
			nextMend = Time.time + 20f;
			Hold();
			Begin(32);
			return;
		}
		if (Time.time >= nextMist && d < 28f)
		{
			nextMist = Time.time + 15f;
			nviewAim(t.transform.position + t.GetVelocity() * 0.4f);
			Hold();
			Begin(31);
			return;
		}
		if (Time.time >= nextBolt && d < 30f)
		{
			nextBolt = Time.time + 3.4f;
			Hold();
			Begin(30);
			return;
		}
		Vector3 rhs = transform.position - t.transform.position;
		rhs.y = 0f;
		if (d < 7f)
		{
			Walk(transform.position + rhs.normalized * 6f, 0.5f);
			return;
		}
		if (d > 13.5f)
		{
			Walk(t.transform.position, 12f);
			return;
		}
		Vector3 vector = Vector3.Cross(Vector3.up, rhs).normalized * ((Mathf.Sin(Time.time * 0.25f) > 0f) ? 1f : (-1f));
		Walk(transform.position + vector * 3f, 0.4f, run: false);
	}

	private void nviewAim(Vector3 at)
	{
		nview.GetZDO().Set("br_a", at);
	}

	private Brother NeedsMending()
	{
		Brother result = null;
		float num = 0.75f;
		foreach (Brother item in Brother.Mates(this))
		{
			float healthPercentage = item.Self.GetHealthPercentage();
			if (healthPercentage < num)
			{
				num = healthPercentage;
				result = item;
			}
		}
		return result;
	}

	protected override bool KindPhase(int ph, float t)
	{
		Character character = target;
		switch (ph)
		{
		case 30:
		{
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			bool num2;
			if (!(donor != null))
			{
				num2 = t >= 0.6f;
			}
			else
			{
				if (animHit && t >= 0.3f)
				{
					goto IL_008c;
				}
				num2 = t >= 1.9f;
			}
			if (num2)
			{
				goto IL_008c;
			}
			goto IL_00b5;
		}
		case 31:
		{
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			bool num3;
			if (!(donor != null))
			{
				num3 = t >= 0.7f;
			}
			else
			{
				if (animHit && t >= 0.3f)
				{
					goto IL_0122;
				}
				num3 = t >= 1.9f;
			}
			if (num3)
			{
				goto IL_0122;
			}
			goto IL_0176;
		}
		case 32:
		{
			Hold();
			if (mendTarget != null && mendTarget.Alive)
			{
				Face(mendTarget.transform.position - transform.position);
			}
			bool num;
			if (!(donor != null))
			{
				num = t >= 0.9f;
			}
			else
			{
				if (animHit && t >= 0.3f)
				{
					goto IL_01fa;
				}
				num = t >= 2.6f;
			}
			if (num)
			{
				goto IL_01fa;
			}
			goto IL_0262;
		}
		default:
			{
				return false;
			}
			IL_0122:
			BogZone.Spawn(nview.GetZDO().GetVec3("br_a", transform.position), 0, 4f, 6f, 1.2f, base.character);
			Begin((donor != null) ? 9 : 0);
			goto IL_0176;
			IL_01fa:
			if (mendTarget != null && mendTarget.Alive)
			{
				mendTarget.HealBy(0.1f);
				BrotherLook.Green(mendTarget.transform.position + Vector3.up, 1.4f);
			}
			Begin((donor != null) ? 9 : 0);
			goto IL_0262;
			IL_008c:
			if (character != null)
			{
				ShootBolt(character);
			}
			Begin((donor != null) ? 9 : 0);
			goto IL_00b5;
			IL_0176:
			return true;
			IL_0262:
			return true;
			IL_00b5:
			return true;
		}
	}

	private void ShootBolt(Character t)
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || instance.GetPrefab(Vfx.Orb) == null)
		{
			ShootSpit(t);
			return;
		}
		Vector3 vector = HandPoint("R_Hand");
		Vector3 vector2 = t.transform.position + t.GetVelocity() * 0.45f;
		vector2.y = Brother.Ground(vector2) + 0.15f;
		HitData hitData = new HitData
		{
			m_blockable = true,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		hitData.m_damage.m_poison = 14f;
		hitData.m_damage.m_spirit = 6f;
		float num = Mathf.Clamp(Vector3.Distance(vector, vector2) / 16f, 0.25f, 2.2f);
		Launch(Vfx.Orb, vector, vector2, Vector3.zero, 16f, hitData);
		Vfx.Everywhere(nview, "sfx_stafforbofahri_cast", vector);
		Vector3 at = vector2;
		After(num + 0.05f, () =>
		{
			if (!(target == null) && !target.IsDead())
			{
				HitData hitData2 = new HitData
				{
					m_blockable = true,
					m_dodgeable = true,
					m_ranged = true,
					m_hitType = HitData.HitType.EnemyHit,
					m_statusEffectHash = 0
				};
				hitData2.m_damage.m_poison = 10f;
				hitData2.m_damage.m_spirit = 4f;
				Vector3 vector3 = at + Vector3.up * 0.3f;
				Launch(Vfx.Shard, vector3, target.GetCenterPoint(), target.GetVelocity(), 13f, hitData2);
			}
		});
	}

	private void ShootSpit(Character t)
	{
		ZNetScene instance = ZNetScene.instance;
		if (((instance != null) ? instance.GetPrefab("BonemawSerpent_projectile") : null) == null)
		{
			Host.Log.LogWarning("IT dung: BonemawSerpent_projectile is not in the game, the Seer has no bolt.");
			return;
		}
		Vector3 vector = HandPoint("R_Hand");
		HitData hitData = new HitData
		{
			m_blockable = true,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		hitData.m_damage.m_poison = 18f;
		hitData.m_damage.m_spirit = 8f;
		Launch("BonemawSerpent_projectile", vector, t.GetCenterPoint(), t.GetVelocity(), 17f, hitData);
		Fx.Play("sfx_bonemaw_serpent_spit", vector, Quaternion.identity, 3f);
	}

	private float height()
	{
		return Brother.MidHeight() * HeightFactor;
	}
}
