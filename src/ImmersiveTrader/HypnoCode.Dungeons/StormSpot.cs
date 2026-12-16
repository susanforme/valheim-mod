using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class StormSpot : MonoBehaviour
{
	private static readonly Color Hot = new Color(0.92f, 1f, 1f);

	private static readonly Color Cyan = new Color(0.15f, 0.82f, 1f);

	private static readonly Color Blue = new Color(0f, 0.38f, 1f);

	private Vector3 spot;

	private float warn;

	private float born;

	private float struckAt = -1f;

	private float scale;

	private ParticleSystem flies;

	private ParticleSystem sparks;

	private Light glow;

	internal static void Spawn(Vector3 at, float seconds, float scale)
	{
		GameObject gameObject = new GameObject("TD storm");
		gameObject.transform.position = at;
		StormSpot stormSpot = gameObject.AddComponent<StormSpot>();
		stormSpot.spot = at;
		stormSpot.warn = Mathf.Max(0.3f, seconds);
		stormSpot.scale = Mathf.Max(0.05f, scale);
		stormSpot.born = Time.time;
		try
		{
			stormSpot.Begin();
		}
		catch (Exception ex)
		{
			Host.Log.LogWarning("IT dung storm: " + ex);
		}
	}

	private void Begin()
	{
		Fx.Play("fx_JotunWitch_LightningBolt_Charge", spot, Quaternion.identity, warn + 1.5f, 1.6f);
		Transform parent = transform;
		flies = HandFlames.Layer("fx_DvergerMage_Fire_start", "light_glow", parent);
		if (flies != null)
		{
			flies.transform.position = spot + Vector3.up * 1.3f;
			HandFlames.Setup(flies, 0.2f, 1f, 1.6f, 6f, 3.4f, 0.2f, local: false, HandFlames.Ramp(0f, Hot, 0.9f, 0.25f, Cyan, 0.85f, 1f, Blue, 0f), 0f, 0.25f, 1.3f, null);
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = flies.velocityOverLifetime;
			velocityOverLifetime.radial = new ParticleSystem.MinMaxCurve(-1.3f);
		}
		sparks = HandFlames.Layer("fx_fenring_frost_hand", "pixel_unlit", parent);
		if (sparks != null)
		{
			sparks.transform.position = spot + Vector3.up * 0.8f;
			HandFlames.Setup(sparks, 0.07f, 0.45f, 0.85f, 0f, 0.5f, 0f, local: false, HandFlames.Ramp(0f, Hot, 1f, 0.3f, Cyan, 0.9f, 1f, Blue, 0f), 2f, 7f, 0.5f, null);
		}
		GameObject gameObject = new GameObject("light");
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.position = spot + Vector3.up * 1.5f;
		glow = gameObject.AddComponent<Light>();
		glow.type = LightType.Point;
		glow.color = new Color(0.3f, 0.8f, 1f);
		glow.range = 14f;
		glow.intensity = 0f;
		glow.shadows = LightShadows.None;
	}

	private void Update()
	{
		float num = Time.time - born;
		if (struckAt < 0f)
		{
			float num2 = Mathf.Clamp01(num / warn);
			if (flies != null)
			{
				ParticleSystem.EmissionModule emission = flies.emission;
				emission.rateOverTime = Mathf.Lerp(6f, 110f, num2 * num2);
			}
			if (glow != null)
			{
				glow.intensity = Mathf.Lerp(0f, 3.2f, num2) * (0.85f + 0.15f * Mathf.PerlinNoise(Time.time * 18f, 3f));
			}
			if (num >= warn)
			{
				Strike();
			}
		}
		else
		{
			float num3 = Time.time - struckAt;
			if (glow != null)
			{
				glow.intensity = Mathf.Max(0f, 11f * (1f - num3 / 0.55f)) * (0.8f + 0.2f * Mathf.PerlinNoise(Time.time * 30f, 1f));
			}
			if (num3 > 2.2f)
			{
				UnityEngine.Object.Destroy(gameObject);
			}
		}
	}

	private void Strike()
	{
		struckAt = Time.time;
		Fx.Shake(spot, 50f, 0.45f);
		if (flies != null)
		{
			flies.Stop(withChildren: false, ParticleSystemStopBehavior.StopEmitting);
			ParticleSystem.MainModule main = flies.main;
			main.simulationSpeed = 3.2f;
		}
		if (sparks != null)
		{
			sparks.Emit(160);
		}
		GameObject gameObject = Fx.Play("fx_eikthyr_stomp", spot + Vector3.up * 0.05f, Quaternion.identity, 6f, scale, new string[1] { "lightning" });
		if (!(gameObject == null))
		{
			ParticleSystem[] componentsInChildren = gameObject.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				ParticleSystem.MainModule main2 = componentsInChildren[i].main;
				main2.scalingMode = ParticleSystemScalingMode.Hierarchy;
			}
		}
	}
}
