using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Weapons;

internal static class BjornGas
{
	private static ParticleSystem.MinMaxGradient FadeAlpha(ParticleSystem.MinMaxGradient c, float f)
	{
		Func<Gradient, Gradient> func = (Gradient src) =>
		{
			GradientAlphaKey[] alphaKeys = src.alphaKeys;
			for (int i = 0; i < alphaKeys.Length; i++)
			{
				alphaKeys[i].alpha *= f;
			}
			Gradient gradient = new Gradient();
			gradient.SetKeys(src.colorKeys, alphaKeys);
			return gradient;
		};
		switch (c.mode)
		{
		case ParticleSystemGradientMode.Color:
		{
			Color color = c.color;
			color.a *= f;
			return new ParticleSystem.MinMaxGradient(color);
		}
		case ParticleSystemGradientMode.TwoColors:
		{
			Color colorMin = c.colorMin;
			Color colorMax = c.colorMax;
			colorMin.a *= f;
			colorMax.a *= f;
			return new ParticleSystem.MinMaxGradient(colorMin, colorMax);
		}
		case ParticleSystemGradientMode.Gradient:
			return new ParticleSystem.MinMaxGradient(func(c.gradient));
		case ParticleSystemGradientMode.TwoGradients:
			return new ParticleSystem.MinMaxGradient(func(c.gradientMin), func(c.gradientMax));
		case ParticleSystemGradientMode.RandomColor:
		{
			ParticleSystem.MinMaxGradient result = new ParticleSystem.MinMaxGradient(func(c.gradient));
			result.mode = ParticleSystemGradientMode.RandomColor;
			return result;
		}
		default:
			return c;
		}
	}

	internal static void Cloud(Transform root, float radius, float alpha, float seconds, List<Action<float>> ticks)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("fx_Bonemass_aoe_start") : null);
		Transform transform = ((gameObject != null) ? gameObject.transform.Find("Pukeray") : null);
		if (transform == null)
		{
			Plugin.Log.LogWarning("Wispcaller gas: fx_Bonemass_aoe_start/Pukeray was not found.");
			return;
		}
		GameObject go = UnityEngine.Object.Instantiate(transform.gameObject, root);
		go.name = "TD bonemass gas";
		go.transform.localPosition = new Vector3(0f, 0.25f, 0f);
		go.transform.localRotation = Quaternion.identity;
		go.transform.localScale = Vector3.one;
		ParticleSystem[] componentsInChildren = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem obj in componentsInChildren)
		{
			obj.Stop(withChildren: true, ParticleSystemStopBehavior.StopEmittingAndClear);
			ParticleSystem.MainModule main = obj.main;
			main.loop = true;
			main.duration = 1f;
			main.prewarm = false;
			main.startLifetime = new ParticleSystem.MinMaxCurve(1.8f, 2.4f);
			float num = radius * 0.5f;
			float min = num * 0.65f;
			float num2 = Mathf.Max(0.3f, radius - num * 0.5f);
			main.startSpeed = new ParticleSystem.MinMaxCurve(num2 / 2.4f * 0.45f, num2 / 2.4f * 0.95f);
			main.startSize = new ParticleSystem.MinMaxCurve(min, num);
			main.gravityModifier = -0.03f;
			main.maxParticles = 300;
			main.startColor = FadeAlpha(main.startColor, alpha);
			ParticleSystem.ShapeModule shape = obj.shape;
			shape.enabled = true;
			shape.shapeType = ParticleSystemShapeType.Circle;
			shape.radius = 0.3f;
			shape.radiusThickness = 1f;
			shape.arc = 360f;
			shape.position = Vector3.zero;
			shape.rotation = new Vector3(-90f, 0f, 0f);
			shape.scale = Vector3.one;
			shape.alignToDirection = false;
			ParticleSystem.EmissionModule emission = obj.emission;
			emission.enabled = true;
			emission.rateOverTime = 28f;
			emission.burstCount = 0;
			ParticleSystem.VelocityOverLifetimeModule velocityOverLifetime = obj.velocityOverLifetime;
			velocityOverLifetime.enabled = false;
			ParticleSystem.ForceOverLifetimeModule forceOverLifetime = obj.forceOverLifetime;
			forceOverLifetime.enabled = false;
			ParticleSystem.InheritVelocityModule inheritVelocity = obj.inheritVelocity;
			inheritVelocity.enabled = false;
			ParticleSystem.SubEmittersModule subEmitters = obj.subEmitters;
			subEmitters.enabled = false;
			obj.Clear(withChildren: true);
			obj.Play(withChildren: true);
		}
		float born = Time.time;
		bool stopped = false;
		bool measured = false;
		ticks.Add((float t) =>
		{
			if (!(go == null))
			{
				float num3 = Time.time - born;
				if (!stopped && num3 > seconds)
				{
					stopped = true;
					ParticleSystem[] componentsInChildren2 = go.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
					for (int j = 0; j < componentsInChildren2.Length; j++)
					{
						componentsInChildren2[j].Stop(withChildren: true, ParticleSystemStopBehavior.StopEmitting);
					}
				}
				if (!measured && num3 > 2.5f)
				{
					measured = true;
					Bounds bounds = default;
					bool flag = false;
					ParticleSystemRenderer[] componentsInChildren3 = go.GetComponentsInChildren<ParticleSystemRenderer>(includeInactive: false);
					foreach (ParticleSystemRenderer particleSystemRenderer in componentsInChildren3)
					{
						if (particleSystemRenderer.enabled)
						{
							if (!flag)
							{
								bounds = particleSystemRenderer.bounds;
								flag = true;
							}
							else
							{
								bounds.Encapsulate(particleSystemRenderer.bounds);
							}
						}
					}
					if (flag)
					{
						Plugin.Log.LogInfo("Wispcaller gas: the cloud measures " + Mathf.Max(bounds.extents.x, bounds.extents.z).ToString("0.00") + " m in radius (wanted " + radius.ToString("0.00") + " m).");
					}
				}
			}
		});
	}

	private static float Hue(float t, float phase)
	{
		return 0.54f + 0.31f * Mathf.Sin(t * 0.55f + phase);
	}

	private static Transform Ball(Transform parent, float size, float phase, List<Action<float>> ticks)
	{
		Transform transform = new GameObject("TD rainbow ball").transform;
		transform.SetParent(parent, worldPositionStays: false);
		Material ballMaterial = null;
		Material haloMaterial = null;
		try
		{
			Material source = WeaponKit.Disc();
			ballMaterial = new Material(source);
			ParticleSystem particleSystem = Px.Emitter(transform, "rainbow ball", ballMaterial, ParticleSystemRenderMode.Billboard, Mathf.Clamp(size * 3f, 0.1f, 1f));
			Px.Configure(particleSystem, world: false, 100f, 100f, 0f, 0f, size, size, 2f, 1);
			ParticleSystem.ShapeModule shape = particleSystem.shape;
			shape.enabled = false;
			particleSystem.Play(withChildren: true);
			ParticleSystemRenderer component = Px.Flare(transform, new Color(1f, 1f, 1f, 0.55f), size * 4f, Vector3.zero, "rainbow halo", ticks, flat: false, steady: true).GetComponent<ParticleSystemRenderer>();
			haloMaterial = new Material(component.sharedMaterial);
			component.sharedMaterial = haloMaterial;
			ticks.Add((float t) =>
			{
				Color color = Px.Hdr(Hue(t, phase), 0.9f, 1f);
				if (ballMaterial != null)
				{
					ballMaterial.SetColor("_TintColor", color);
				}
				if (haloMaterial != null)
				{
					haloMaterial.SetColor("_TintColor", color * new Color(1f, 1f, 1f, 0.5f));
				}
			});
			if (size >= 0.09f)
			{
				float num = size / 0.12f;
				Material material = FxKit.Ribbons();
				FxKit.Wirek(transform, material, FxKit.Soft(new Color(0.4f, 0.9f, 1f), 0.8f), 1, 0.1f * num, 0.06f * num, 5f, 0.6f, 0.02f * num, 0f, 0f);
				FxKit.Wirek(transform, material, FxKit.Soft(new Color(0.9f, 0.4f, 1f), 0.8f), 1, 0.11f * num, 0.14f * num, -4.2f, 0.6f, 0.02f * num, 0f, 0f);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Wispcaller rainbow ball: " + ex.Message);
		}
		return transform;
	}

	private static float SizeBetween(float a, float b)
	{
		return a * Mathf.Pow(b / a, UnityEngine.Random.value);
	}

	internal static void Orbit(Transform parent, int n, float radius, float sizeMin, float sizeMax, List<Action<float>> ticks)
	{
		for (int i = 0; i < n; i++)
		{
			int num = i;
			float size = SizeBetween(sizeMin, sizeMax);
			float phase = (float)num * 1.7f;
			Transform ball = Ball(parent, size, phase, ticks);
			float r = radius * (0.55f + 0.45f * ((float)(num * 37 % 10) / 10f));
			float rate = (3.2f + 0.8f * (float)num) * ((num % 2 == 0) ? 1f : (-1f));
			float tilt = 20f * (float)(num - n / 2);
			ticks.Add((float t) =>
			{
				if (!(ball == null))
				{
					float num2 = t * rate + phase;
					ball.localPosition = Quaternion.Euler(tilt, 0f, tilt * 0.5f) * new Vector3(Mathf.Cos(num2) * r, 0.15f * r * Mathf.Sin(num2 * 1.7f), Mathf.Sin(num2) * r);
				}
			});
		}
	}

	internal static void Rising(Transform parent, int n, float radius, float height, float sizeMin, float sizeMax, List<Action<float>> ticks)
	{
		for (int i = 0; i < n; i++)
		{
			int num = i;
			float size = SizeBetween(sizeMin, sizeMax);
			float phase = (float)num * 2.1f;
			Transform ball = Ball(parent, size, phase, ticks);
			float num2 = UnityEngine.Random.Range(0.5f, 1.2f);
			float top = height * UnityEngine.Random.Range(0.7f, 1f);
			float offset = UnityEngine.Random.value * 10f;
			float sway = UnityEngine.Random.Range(0.1f, 0.25f);
			float cycle = top / num2;
			int last = -1;
			Vector2 at = Vector2.zero;
			ticks.Add((float t) =>
			{
				if (!(ball == null))
				{
					float num3 = (t + offset) / cycle;
					int num4 = Mathf.FloorToInt(num3);
					float num5 = num3 - (float)num4;
					if (num4 != last)
					{
						last = num4;
						float f = UnityEngine.Random.value * (MathF.PI * 2f);
						float num6 = radius * Mathf.Sqrt(UnityEngine.Random.value);
						at = new Vector2(Mathf.Cos(f) * num6, Mathf.Sin(f) * num6);
					}
					ball.localPosition = new Vector3(at.x + Mathf.Sin(t * 1.3f + phase) * sway, 0.15f + num5 * top, at.y + Mathf.Cos(t * 1.1f + phase) * sway);
					ball.localScale = Vector3.one * (Mathf.Clamp01(num5 / 0.12f) * Mathf.Clamp01((1f - num5) / 0.3f) + 0.001f);
				}
			});
		}
	}
}
