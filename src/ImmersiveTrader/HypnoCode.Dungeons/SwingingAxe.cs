using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

public sealed class SwingingAxe : MonoBehaviour
{
	internal float Length = 2.3f;

	internal float Amplitude = 62f;

	internal float Period = 2.2f;

	internal float Phase;

	internal float Damage = 35f;

	private const float AxeScale = 1.8f;

	private const float HeadTip = 0.72f;

	private const float HeadTop = 0.2f;

	private const float Edge = 0.34f;

	private Transform arm;

	private Transform blade;

	private long lastHitSwing = long.MinValue;

	private int lastSide;

	private void Start()
	{
		arm = new GameObject("Arm").transform;
		arm.SetParent(transform, worldPositionStays: false);
		Scenery.Decor("woodiron_beam", transform, Vector3.zero, Quaternion.Euler(0f, 90f, 0f), new Vector3(0.45f, 1.2f, 1.2f));
		if (Scenery.Decor("woodiron_pole", arm, new Vector3(0f, (0f - Length) / 2f, 0f), Quaternion.identity, new Vector3(0.6f, Length / 2.01f, 0.6f)) == null)
		{
			Scenery.Box("Pole", arm, new Vector3(0f, (0f - Length) / 2f, 0f), new Vector3(0.14f, Length, 0.14f), "piece_nonsolid", keepCollider: false);
		}
		blade = new GameObject("Blade").transform;
		blade.SetParent(arm, worldPositionStays: false);
		blade.localPosition = new Vector3(0f, 0f - Length, 0f);
		GameObject gameObject = Scenery.Decor("Battleaxe", blade, new Vector3(0f, 1.196f, 0f), Quaternion.Euler(90f, 0f, 0f), Vector3.one * 1.8f);
		if (gameObject != null)
		{
			Scenery.NoFx(gameObject);
		}
		else
		{
			Scenery.Box("Blade", blade, new Vector3(0.306f, 0.3f, 0f), new Vector3(0.612f, 0.9f, 0.08f), "piece_nonsolid", keepCollider: false);
		}
	}

	private double Cycle()
	{
		return ((ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : ((double)Time.time)) / (double)Period + (double)Phase;
	}

	private float Angle()
	{
		return Amplitude * Mathf.Sin((float)(Math.PI * 2.0 * Cycle()));
	}

	private long Swing()
	{
		return (long)Math.Floor((Cycle() - 0.25) * 2.0);
	}

	private bool InBlade(Vector3 point)
	{
		Vector3 vector = blade.InverseTransformPoint(point);
		if (vector.x > -0.35000002f && vector.x < 0.912f && vector.y > -0.45000002f && vector.y < 1.2360001f)
		{
			return Mathf.Abs(vector.z) < 0.45000002f;
		}
		return false;
	}

	private void Update()
	{
		if (arm == null)
		{
			return;
		}
		float num = Angle();
		arm.localRotation = Quaternion.AngleAxis(num, Vector3.forward);
		int num2 = ((num > 0f) ? 1 : (-1));
		Player localPlayer = Player.m_localPlayer;
		if (num2 != lastSide)
		{
			lastSide = num2;
			if (localPlayer != null && Vector3.Distance(localPlayer.transform.position, blade.position) < 18f)
			{
				Fx.Play("sfx_battleaxe_swing_wosh", blade.position, Quaternion.identity, 3f);
			}
		}
		long num3 = Swing();
		if (localPlayer == null || localPlayer.IsDead() || num3 == lastHitSwing)
		{
			return;
		}
		Vector3 position = localPlayer.transform.position;
		bool flag = false;
		float[] array = new float[3] { 0.4f, 0.9f, 1.4f };
		foreach (float num4 in array)
		{
			if (InBlade(position + Vector3.up * num4))
			{
				flag = true;
				break;
			}
		}
		if (flag)
		{
			lastHitSwing = num3;
			Vector3 vector = position + Vector3.up * 0.9f;
			HitData hitData = new HitData();
			hitData.m_damage.m_damage = Damage;
			hitData.m_blockable = false;
			hitData.m_dodgeable = false;
			hitData.m_point = vector;
			hitData.m_dir = (transform.right * ((num > 0f) ? (-1f) : 1f)).normalized;
			hitData.m_pushForce = 60f;
			localPlayer.Damage(hitData);
			Fx.Play("vfx_HitSparks", vector, Quaternion.identity, 2f);
			Fx.Play("sfx_battleaxe_hit", vector, Quaternion.identity, 3f);
		}
	}
}
