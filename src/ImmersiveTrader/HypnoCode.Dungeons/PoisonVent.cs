using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class PoisonVent : MonoBehaviour
{
	internal float Period = 5f;

	internal float On = 1.5f;

	internal float Phase;

	internal float Radius = 1.2f;

	internal float Tall = 3f;

	private static readonly Vector3 Mouth = new Vector3(0f, 0.32f, -0.15f);

	private static Vector3? smokeStart;

	private static float? smokeDelay;

	internal float TickDamage = 3f;

	internal int Ticks = 5;

	private static readonly FieldInfo poisonLeft = AccessTools.Field(typeof(SE_Poison), "m_damageLeft");

	private static readonly FieldInfo poisonPerHit = AccessTools.Field(typeof(SE_Poison), "m_damagePerHit");

	private const float Warn = 1.2f;

	private bool erupting;

	private bool warned;

	private float nextHit;

	private void Start()
	{
		Scenery.Decor("Skull1", transform, new Vector3(0f, 0.05f, 0f), Quaternion.AngleAxis(-90f, Vector3.right) * Quaternion.Euler(0f, -90f, 0f), Vector3.one * 2.2f);
	}

	private static float SmokeDelay()
	{
		if (smokeDelay.HasValue)
		{
			return smokeDelay.Value;
		}
		float num = float.MaxValue;
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("fx_BonemawSerpent_poisonbreath") : null);
		if (gameObject == null)
		{
			return 0f;
		}
		ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren)
		{
			if (particleSystem.emission.enabled)
			{
				num = Mathf.Min(num, particleSystem.main.startDelay.constantMin);
			}
		}
		smokeDelay = ((num == float.MaxValue) ? 0f : num);
		Host.Log.LogInfo("IT dung: the poison breath shows its smoke " + smokeDelay.Value.ToString("0.00") + " s after it starts (nobody is hurt before).");
		return smokeDelay.Value;
	}

	private static Vector3 StartOffset()
	{
		if (smokeStart.HasValue)
		{
			return smokeStart.Value;
		}
		Vector3 vector = Vector3.zero;
		GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("fx_BonemawSerpent_poisonbreath") : null);
		if (gameObject != null)
		{
			ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			foreach (ParticleSystem particleSystem in componentsInChildren)
			{
				if (particleSystem.emission.enabled)
				{
					ParticleSystem.ShapeModule shape = particleSystem.shape;
					vector = gameObject.transform.InverseTransformPoint(particleSystem.transform.TransformPoint(shape.enabled ? shape.position : Vector3.zero));
					break;
				}
			}
		}
		smokeStart = vector;
		return vector;
	}

	private float Cycle()
	{
		double num = (((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : ((double)Time.time)) / (double)Period + (double)Phase) % 1.0;
		if (num < 0.0)
		{
			num++;
		}
		return (float)(num * (double)Period);
	}

	private void Update()
	{
		float num = Cycle();
		bool flag = num < On;
		bool flag2 = num >= Period - 1.2f;
		Player localPlayer = Player.m_localPlayer;
		bool flag3 = localPlayer != null && Vector3.Distance(localPlayer.transform.position, transform.position) < 35f;
		Quaternion quaternion = Quaternion.LookRotation(Vector3.up, Vector3.forward);
		Vector3 vector = transform.TransformPoint(Mouth);
		float num2 = SmokeDelay() + 0.3f;
		bool num3 = num >= num2 && num < num2 + On;
		if ((flag2 && !warned) & flag3)
		{
			Fx.Play("fx_footstep_mud_run", transform.position, Quaternion.identity, 2f, 1.6f);
		}
		warned = flag2;
		if ((flag && !erupting) & flag3)
		{
			Fx.Play("fx_BonemawSerpent_poisonbreath", vector - quaternion * (StartOffset() * 0.8f), quaternion, 3f, 0.8f);
			Fx.Play("sfx_skeleton_poison_attack_melee", vector, Quaternion.identity, 3f);
		}
		erupting = flag;
		if (!num3 || localPlayer == null || localPlayer.IsDead() || Time.time < nextHit)
		{
			return;
		}
		Vector3 vector2 = localPlayer.transform.position - transform.position;
		bool flag4 = false;
		float[] array = new float[3] { 0.3f, 0.9f, 1.5f };
		foreach (float num4 in array)
		{
			Vector3 vector3 = vector2 + Vector3.up * num4;
			if (vector3.y > -0.3f && vector3.y < Tall && new Vector2(vector3.x, vector3.z).magnitude < Radius)
			{
				flag4 = true;
				break;
			}
		}
		if (flag4)
		{
			nextHit = Time.time + 1.5f;
			SetPoisoned(localPlayer);
		}
	}

	private void SetPoisoned(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (sEMan.HaveStatusEffect(SEMan.s_statusEffectPoison))
		{
			sEMan.RemoveStatusEffect(SEMan.s_statusEffectPoison, quiet: true);
		}
		SE_Poison sE_Poison = sEMan.AddStatusEffect(SEMan.s_statusEffectPoison, resetTime: false, 0, 0f, -1) as SE_Poison;
		if (!(sE_Poison == null) && !(poisonLeft == null) && !(poisonPerHit == null))
		{
			sE_Poison.m_damageInterval = 1f;
			sE_Poison.m_ttl = (float)Ticks * sE_Poison.m_damageInterval;
			poisonLeft.SetValue(sE_Poison, TickDamage * (float)Ticks);
			poisonPerHit.SetValue(sE_Poison, TickDamage);
		}
	}
}
