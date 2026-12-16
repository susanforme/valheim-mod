using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class FireJet : MonoBehaviour
{
	internal float Period = 4f;

	internal float On = 2f;

	internal float Phase;

	internal float Reach = 3f;

	internal float TickDamage = 3f;

	internal float HalfWidth = 1f;

	internal float HalfHeight = 1f;

	internal int Ticks = 5;

	private const float Warn = 0.8f;

	private static readonly Vector3 FlameStart = new Vector3(0f, 0.54f, 1.4f);

	private static readonly Vector3 Mouth = new Vector3(0f, -0.15f, 0.32f);

	private bool burning;

	private bool warned;

	private float nextHit;

	private void Start()
	{
		Scenery.Decor("Skull1", transform, new Vector3(0f, -0.3f, 0.05f), Quaternion.Euler(0f, -90f, 0f), Vector3.one * 2.2f);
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
		bool flag2 = num >= Period - 0.8f;
		Player localPlayer = Player.m_localPlayer;
		bool flag3 = localPlayer != null && Vector3.Distance(localPlayer.transform.position, transform.position) < 35f;
		Vector3 vector = transform.TransformPoint(Mouth);
		Vector3 position = vector - transform.rotation * FlameStart;
		if ((flag2 && !warned) & flag3)
		{
			Fx.Play("fx_fenring_burning_hand_long", vector, transform.rotation, 2f, 0.7f);
		}
		warned = flag2;
		if ((flag && !burning) & flag3)
		{
			Fx.Play("fx_fenring_flames", position, transform.rotation, 4f);
		}
		burning = flag;
		if (!flag || localPlayer == null || localPlayer.IsDead() || Time.time < nextHit)
		{
			return;
		}
		Vector3 position2 = localPlayer.transform.position;
		bool flag4 = false;
		float[] array = new float[3] { 0.5f, 0.9f, 1.3f };
		foreach (float num2 in array)
		{
			Vector3 vector2 = transform.InverseTransformPoint(position2 + Vector3.up * num2);
			if (vector2.z > Mouth.z - 0.1f && vector2.z < Reach && Mathf.Abs(vector2.x) < HalfWidth && Mathf.Abs(vector2.y - Mouth.y) < HalfHeight)
			{
				flag4 = true;
				break;
			}
		}
		if (flag4)
		{
			nextHit = Time.time + 1.5f;
			SetOnFire(localPlayer);
		}
	}

	private void SetOnFire(Player player)
	{
		SEMan sEMan = player.GetSEMan();
		if (sEMan.HaveStatusEffect(SEMan.s_statusEffectBurning))
		{
			sEMan.RemoveStatusEffect(SEMan.s_statusEffectBurning, quiet: true);
		}
		SE_Burning sE_Burning = sEMan.AddStatusEffect(SEMan.s_statusEffectBurning, resetTime: false, 0, 0f, -1) as SE_Burning;
		if (!(sE_Burning == null))
		{
			sE_Burning.m_damageInterval = 1f;
			sE_Burning.m_ttl = (float)Ticks * sE_Burning.m_damageInterval;
			if (!sE_Burning.AddFireDamage(TickDamage * (float)Ticks))
			{
				sEMan.RemoveStatusEffect(sE_Burning);
			}
		}
	}
}
