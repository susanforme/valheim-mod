using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Dungeons;

public sealed class BroWarrior : Brother
{
	internal const int Kneel = 50;

	internal const int Ring = 51;

	internal const int Fire = 52;

	internal const int Rush = 53;

	internal const int RushLand = 54;

	internal const int RushWind = 55;

	internal const int Wave = 56;

	internal const float KneelTime = 1f;

	internal const float RingTime = 1.7f;

	internal const float FireLead = 0.25f;

	internal const float FireGap = 0.2f;

	internal const int Balls = 8;

	private float nextRing;

	private float nextRush;

	private float nextWave;

	private float crouch;

	private int launched;

	private Vector3 rushFrom;

	private Vector3 rushTo;

	private readonly List<Transform> orbs = new List<Transform>();

	private bool fragments;

	internal override string MeshName => "warrior";

	protected override float ClawTimeout => 1.7f;

	protected override float ClawRecover => 1f;

	internal override float HeightFactor => 1f;

	internal override float TargetHeight => 3.5f;

	internal override float Radius => 0.75f;

	internal override Color GlowColor => new Color(1f, 0.55f, 0.15f);

	internal override bool HasRite => false;

	internal override float WalkAmplitude => 22f;

	internal override float ClawRange => 3.4f;

	internal override float ClawHalfAngle => 60f;

	internal override float ClawWind => 0.75f;

	internal override float ClawGap => 3f;

	internal override float ClawSlash => 78f;

	internal override bool SkipMotion => phase == 53;

	protected override string KindAnim(int ph)
	{
		return ph switch
		{
			56 => "attack_mace",
			50 => "attack_fire",
			_ => null,
		};
	}

	protected override void RigPose(int ph, float age)
	{
		float num = ph switch
		{
			53 => 0.3f,
			55 => Mathf.SmoothStep(0f, 1f, age / 0.4f),
			_ => 0f,
		};
		crouch = Mathf.MoveTowards(crouch, num, Time.deltaTime * ((num > crouch) ? 4f : 3f));
		float num2 = 52f * crouch;
		string[] array = new string[2] { "Left", "Right" };
		foreach (string text in array)
		{
			donor.Turn(text + "UpLeg", new Vector3(0f - num2, 0f, 0f), 1f);
			donor.Turn(text + "Leg", new Vector3(num2, 0f, 0f), 1f);
		}
		donor.Turn("Spine", new Vector3(16f * crouch, 0f, 0f), 1f);
		donor.Turn("Spine1", new Vector3(10f * crouch, 0f, 0f), 1f);
		donor.Turn("RightArm", new Vector3(45f * crouch, 0f, 0f), 1f);
		int num3 = donor.Find("LeftUpLeg");
		int num4 = donor.Find("LeftLeg");
		float num5 = ((num3 >= 0 && num4 >= 0) ? Vector3.Distance(donor.Bones[num3].position, donor.Bones[num4].position) : 0.9f);
		rigDrop = num5 * (1f - Mathf.Cos(num2 * (MathF.PI / 180f)));
	}

	protected override int WeaponArm()
	{
		return 2;
	}

	protected override void KindLook(int ph, float age, ref float leanTo, ref float squashTo, ref float sinkTo, ref float glowTo)
	{
		switch (ph)
		{
		case 50:
			squashTo = 1f - 0.2f * Mathf.SmoothStep(0f, 1f, age / 0.8f);
			leanTo = 8f;
			glowTo = 1.2f * Mathf.Clamp01(age / 1f);
			break;
		case 51:
		case 52:
			squashTo = 0.8f;
			glowTo = 2.2f;
			break;
		case 53:
			leanTo = 20f;
			break;
		case 54:
			leanTo = 6f;
			squashTo = 0.92f;
			break;
		}
	}

	protected override void KindPose(int ph, float age, ref float legL, ref float legR, ref float armL, ref float armR, ref float blade)
	{
		switch (ph)
		{
		case 50:
		{
			float num2 = Mathf.SmoothStep(0f, 1f, age / 0.8f);
			armL = Mathf.Lerp(125f, 28f, num2);
			armR = 20f;
			legL = 34f * num2;
			legR = -34f * num2;
			blade = 200f * Mathf.SmoothStep(0f, 1f, (age - 0.25f) / 0.55f);
			break;
		}
		case 51:
			armL = 28f;
			blade = 200f;
			armR = 20f + 6f * Mathf.Sin(age * 6f);
			legL = 34f;
			legR = -34f;
			break;
		case 52:
			armL = 28f;
			blade = 200f;
			armR = 70f;
			legL = 34f;
			legR = -34f;
			break;
		case 53:
		{
			float num = Mathf.Sin(age * 20f);
			legL = 38f * num;
			legR = -38f * num;
			armR = 58f;
			armL = -12f;
			break;
		}
		case 54:
			armR = 40f;
			armL = 20f;
			break;
		}
	}

	private float RingClock(int ph, float age)
	{
		return ph switch
		{
			52 => 1.7f + age,
			51 => age,
			_ => 0f,
		};
	}

	private Vector3 OrbAt(int i, float clock)
	{
		float num = ((donor != null) ? donor.Stand : TargetHeight);
		float f = ((float)i * 360f / 8f + clock * 140f) * (MathF.PI / 180f);
		return transform.position + Vector3.up * (num * 1.12f) + new Vector3(Mathf.Cos(f), 0f, Mathf.Sin(f)) * (num * 0.4f);
	}

	protected override void KindEffects(int ph, float age)
	{
		if ((ph != 50 || !(age > 0.5f)) && ph != 51 && ph != 52)
		{
			ClearOrbs();
			return;
		}
		if (orbs.Count == 0)
		{
			MakeOrbs();
		}
		float num = ((ph == 50) ? Mathf.Clamp01((age - 0.5f) / 0.5f) : 1f);
		float clock = RingClock(ph, age);
		for (int i = 0; i < orbs.Count; i++)
		{
			Transform transform = orbs[i];
			if (!(transform == null))
			{
				bool flag = ph == 52 && age >= 0.25f + (float)i * 0.2f;
				transform.gameObject.SetActive(!flag);
				transform.position = OrbAt(i, clock);
				transform.localScale = Vector3.one * ((fragments ? 1.25f : 0.7f) * num * (1f + 0.12f * Mathf.Sin(Time.time * 9f + (float)i)));
			}
		}
	}

	private void MakeOrbs()
	{
		for (int i = 0; i < 8; i++)
		{
			GameObject gameObject = Vfx.Visual("staff_clusterbombstaff_splinter_projectile", transform.position);
			if (gameObject == null)
			{
				break;
			}
			gameObject.name = Host.Id("TD_FireOrb");
			orbs.Add(gameObject.transform);
		}
		if (orbs.Count == 8)
		{
			fragments = true;
			return;
		}
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
		Material material = BrotherLook.NewLineMaterial();
		material.color = new Color(1f, 0.55f, 0.12f, 0.95f);
		for (int j = 0; j < 8; j++)
		{
			GameObject gameObject2 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject2.name = Host.Id("TD_FireOrb");
			Collider component = gameObject2.GetComponent<Collider>();
			if (component != null)
			{
				UnityEngine.Object.Destroy(component);
			}
			Renderer component2 = gameObject2.GetComponent<Renderer>();
			component2.sharedMaterial = material;
			component2.shadowCastingMode = ShadowCastingMode.Off;
			GameObject gameObject3 = GameObject.CreatePrimitive(PrimitiveType.Sphere);
			gameObject3.name = "core";
			Collider component3 = gameObject3.GetComponent<Collider>();
			if (component3 != null)
			{
				UnityEngine.Object.Destroy(component3);
			}
			gameObject3.transform.SetParent(gameObject2.transform, worldPositionStays: false);
			gameObject3.transform.localScale = Vector3.one * 0.55f;
			Material material2 = BrotherLook.NewLineMaterial();
			material2.color = new Color(1f, 0.95f, 0.6f, 1f);
			Renderer component4 = gameObject3.GetComponent<Renderer>();
			component4.sharedMaterial = material2;
			component4.shadowCastingMode = ShadowCastingMode.Off;
			orbs.Add(gameObject2.transform);
		}
	}

	private void ClearOrbs()
	{
		if (orbs.Count == 0)
		{
			return;
		}
		foreach (Transform orb in orbs)
		{
			if (orb != null)
			{
				UnityEngine.Object.Destroy(orb.gameObject);
			}
		}
		orbs.Clear();
	}

	private void OnDisable()
	{
		ClearOrbs();
	}

	private void Throw(Vector3 from, Vector3 ground)
	{
		HitData hit = new HitData
		{
			m_blockable = false,
			m_dodgeable = true,
			m_ranged = true,
			m_hitType = HitData.HitType.EnemyHit,
			m_statusEffectHash = 0
		};
		ZNetScene instance = ZNetScene.instance;
		string prefabName = ((instance != null && instance.GetPrefab(Vfx.Splinter) != null) ? Vfx.Splinter : "staff_fireball_projectile");
		Launch(prefabName, from, ground, Vector3.zero, Vector3.Distance(from, ground) / 0.85f, hit);
		After(0.89000005f, () =>
		{
			BurstElement(ground, 2.3f, 12f, 30f, 28f);
			Vfx.Everywhere(nview, "staff_thunderblood_aoe", ground, 0.9f);
		});
	}

	private void SwordWave()
	{
		Vector3 origin = transform.position + Vector3.up * 0.1f;
		Vector3 dir = transform.forward;
		dir.y = 0f;
		dir.Normalize();
		HashSet<Player> struck = new HashSet<Player>();
		for (int i = 0; i < 9; i++)
		{
			int step = i;
			After(0.07f * (float)i, () =>
			{
				Vector3 vector = origin + dir * (1.8f + (float)step * 1.05f);
				vector.y = Brother.Ground(vector);
				Vfx.Everywhere(nview, "fx_goblinking_groundpunch", vector, 0.45f);
				foreach (Player allPlayer in Player.GetAllPlayers())
				{
					if (!(allPlayer == null) && !allPlayer.IsDead() && !struck.Contains(allPlayer) && BaseAI.IsEnemy(character, allPlayer))
					{
						Vector3 vector2 = allPlayer.transform.position - vector;
						if (!(Mathf.Abs(vector2.y) > 2.5f) && !(new Vector2(vector2.x, vector2.z).magnitude > 1.5f))
						{
							struck.Add(allPlayer);
							Hurt(allPlayer, 52f, 0f, 0f, 0f, 0f, 20f, dir);
						}
					}
				}
			});
		}
		Vfx.Everywhere(nview, "vfx_troll_groundslam", origin + dir * 1.6f, 0.6f);
	}

	protected override void Think(Character t, float d)
	{
		if (nextRing == 0f)
		{
			float time = Time.time;
			nextRing = time + 8f;
			nextRush = time + 11f;
			nextWave = time + 5f;
		}
		if (Time.time >= nextRing && d < 24f)
		{
			nextRing = Time.time + UnityEngine.Random.Range(12f, 15f);
			Hold();
			Begin(50);
		}
		else if (Time.time >= nextRush && d > 8f && d < 18f)
		{
			nextRush = Time.time + UnityEngine.Random.Range(13f, 17f);
			Hold();
			Begin(55);
		}
		else if (Time.time >= nextWave && d > 3.5f && d < 14f)
		{
			nextWave = Time.time + UnityEngine.Random.Range(9f, 12f);
			Hold();
			Begin(56);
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
		case 50:
		{
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			bool num;
			if (!(donor != null))
			{
				num = t >= 1f;
			}
			else
			{
				if (animHit && t >= 0.5f)
				{
					goto IL_009c;
				}
				num = t >= 2.2f;
			}
			if (num)
			{
				goto IL_009c;
			}
			goto IL_00eb;
		}
		case 51:
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			if (t >= 1.7f)
			{
				Begin(52);
			}
			return true;
		case 52:
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			while (launched < 8 && t >= 0.25f + (float)launched * 0.2f)
			{
				if (character != null)
				{
					Vector3 position2 = character.transform.position;
					position2.y = Brother.Ground(position2) + 0.1f;
					Throw(OrbAt(launched, 1.7f + t), position2);
				}
				launched++;
			}
			if (t >= 2.35f)
			{
				Begin(9);
			}
			return true;
		case 55:
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			if (t >= 0.65f && character != null)
			{
				Vector3 vector = character.transform.position - transform.position;
				vector.y = 0f;
				vector.Normalize();
				rushFrom = transform.position;
				rushTo = character.transform.position - vector * 2.2f;
				rushTo.y = Brother.Ground(rushTo);
				Begin(53);
			}
			else if (t >= 0.65f)
			{
				Begin(0);
			}
			return true;
		case 56:
		{
			Hold();
			if (character != null)
			{
				Face(character.transform.position - transform.position);
			}
			bool num3;
			if (!(donor != null))
			{
				num3 = t >= 0.9f;
			}
			else
			{
				if (animHit && t >= 0.3f)
				{
					goto IL_0326;
				}
				num3 = t >= 1.6f;
			}
			if (num3)
			{
				goto IL_0326;
			}
			goto IL_0334;
		}
		case 53:
		{
			if (zanim != null && donor != null)
			{
				zanim.SetFloat("forward_speed", 7f);
			}
			float num2 = Mathf.Clamp01(t / 0.55f);
			if (capsule != null)
			{
				capsule.isTrigger = true;
			}
			Vector3 position = Vector3.Lerp(rushFrom, rushTo, num2);
			body.position = position;
			transform.position = position;
			body.linearVelocity = Vector3.zero;
			body.useGravity = false;
			Face(rushTo - rushFrom);
			if (num2 >= 1f)
			{
				Restore();
				if (zanim != null && donor != null)
				{
					zanim.SetFloat("forward_speed", 0f);
				}
				if (character != null)
				{
					Face(character.transform.position - transform.position);
				}
				Burst(transform.position + transform.forward * 1.8f, 3.2f, 0f, 46f, 45f);
				Fx.Play("vfx_troll_groundslam", transform.position + transform.forward * 1.5f, Quaternion.identity, 3f, 0.9f);
				Begin(54);
			}
			return true;
		}
		case 54:
			Hold();
			if (t >= 0.5f)
			{
				Begin(0);
			}
			return true;
		default:
			{
				return false;
			}
			IL_00eb:
			return true;
			IL_0334:
			return true;
			IL_0326:
			SwordWave();
			Begin(9);
			goto IL_0334;
			IL_009c:
			launched = 0;
			Fx.Play("fx_goblinking_groundpunch", transform.position + transform.forward * 1.5f, Quaternion.identity, 3f, 0.8f);
			Begin(51);
			goto IL_00eb;
		}
	}

	internal static string SpawnOne(Player player, int level)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab(Items.Warrior) : null);
		if (gameObject == null || player == null)
		{
			return "Draugmar the Hollow Knight (the Skeleton Warrior) is not made (the Skeleton prefab is missing).";
		}
		level = Mathf.Clamp(level, 1, 4);
		Vector3 vector = player.transform.position + player.transform.forward * 16f;
		vector.y = Brother.Ground(vector) + 0.3f;
		Character component = UnityEngine.Object.Instantiate(gameObject, vector, Quaternion.LookRotation(-player.transform.forward)).GetComponent<Character>();
		if (component == null)
		{
			return "Spawned, but it has no Character.";
		}
		int num = Difficulty.BossStars(level);
		if (num > 0)
		{
			component.SetLevel(num + 1);
		}
		Difficulty.Empower(component, Difficulty.BossPower(level));
		return "Draugmar the Hollow Knight (level " + level + ", " + num + " star(s), power x" + Difficulty.BossPower(level).ToString("0.00") + ", health " + component.GetMaxHealth().ToString("0") + ") is 16 m ahead.";
	}
}
