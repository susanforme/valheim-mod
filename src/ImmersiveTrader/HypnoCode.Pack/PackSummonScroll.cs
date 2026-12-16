using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Pack;

internal static class PackSummonScroll
{
	internal static void Build(string donor, Transform root, float radius, float height, List<Action<float>> ticks)
	{
		Transform mid = new GameObject("TD summon mid").transform;
		mid.SetParent(root, worldPositionStays: false);
		mid.localPosition = Vector3.up * height * 0.5f;
		switch (donor)
		{
		case "Boar":
			FxKit.Try("juki scroll", "wanderer", () =>
			{
				Wanderer(root, mid, radius, height, ticks);
			});
			break;
		case "Wolf":
			FxKit.Try("juki scroll", "frost ward", () =>
			{
				FrostWard(mid, radius, height, ticks);
			});
			break;
		case "Lox":
			FxKit.Try("juki scroll", "blunt ward", () =>
			{
				BluntWard(mid, radius, ticks);
			});
			break;
		}
	}

	private static void Wanderer(Transform root, Transform mid, float radius, float height, List<Action<float>> ticks)
	{
		Gradient[] ribbons = new Gradient[3]
		{
			FxKit.Soft(new Color(1f, 0.85f, 0.25f), 0.8f),
			FxKit.Soft(new Color(1f, 0.5f, 0.1f), 0.8f),
			FxKit.Soft(new Color(1f, 0.22f, 0.12f), 0.8f)
		};
		float round = radius * 0.6f;
		float width = 0.02f + 0.012f * radius;
		FxKit.Try("wanderer", "ribbons", () =>
		{
			FxKit.Wirek(root, FxKit.Ribbons(), ribbons, round, height * 0.5f, 6f, 0.6f, width, 0f, height * 0.45f);
		});
		FxKit.Try("wanderer", "ring", () =>
		{
			Px.Flare(root, new Color(1f, 0.55f, 0.15f, 0.2f), radius * 2.2f, new Vector3(0f, 0.04f, 0f), "summon ring", ticks, flat: true);
		});
		FxKit.Try("wanderer", "sparkles", () =>
		{
			ScrollFx.Motes(mid, "summon sparkles", new Color(1f, 0.7f, 0.2f, 0.9f), new Color(1f, 0.95f, 0.6f, 0.9f), round, Mathf.Max(1.2f, height / (2f * round)), 14f, 0.5f, 0.03f + 0.01f * radius, 0.06f + 0.02f * radius, Vector3.zero);
		});
	}

	private static void FrostWard(Transform mid, float radius, float height, List<Action<float>> ticks)
	{
		Color cyan = new Color(0.35f, 0.85f, 1f);
		float[] speeds = new float[5] { 3f, -3.4f, 2.6f, -3.8f, 3.2f };
		float[] tilts = new float[5] { 14f, -16f, 8f, -10f, 18f };
		float width = 0.022f + 0.01f * radius;
		FxKit.Try("frostward", "streaks", () =>
		{
			Material material = FxKit.SoftRibbons();
			Gradient colour = FxKit.Soft(cyan, 0.85f);
			for (int i = 0; i < speeds.Length; i++)
			{
				FxKit.Wirek(mid, material, colour, 1, radius * (0.55f + 0.03f * (float)i), height * (-0.32f + 0.16f * (float)i), speeds[i], 0.45f, width, tilts[i], 0f);
			}
		});
		HandPotion.Spec spec = HandPotion.Chest;
		float num = Mathf.Max(1f, radius / 0.4f);
		spec.Radius = radius * 0.5f;
		spec.Tall = Mathf.Max(1.45f, height / (2f * spec.Radius));
		spec.Speed0 = 0.3f * num;
		spec.Speed1 = 0.55f * num;
		spec.Rate = 16f;
		spec.Width = width;
		spec.SparkRate = 9f;
		spec.SparkSize = 0.06f;
		spec.SparkWorld = false;
		spec.GlowSize = Mathf.Max(1.1f, radius * 2f);
		FxKit.Try("frostward", "sparks", () =>
		{
			HandPotion.Sparks("fx_Potion_frostresist", mid, spec, null);
		});
		FxKit.Try("frostward", "glow", () =>
		{
			HandPotion.Glow("fx_Potion_frostresist", mid, spec, null, steady: true);
		});
		FxKit.Try("frostward", "light", () =>
		{
			Px.Lamp(mid, new Color(0.69f, 0.97f, 1f), Mathf.Max(4f, radius * 3.5f), 0.8f, Vector3.zero, ticks, steady: true);
		});
	}

	private static void BluntWard(Transform mid, float radius, List<Action<float>> ticks)
	{
		Color amber = new Color(1f, 0.7f, 0.3f);
		FxKit.Try("bluntward", "glow", () =>
		{
			Px.Flare(mid, new Color(amber.r, amber.g, amber.b, 0.1f), Mathf.Max(1.3f, radius * 2.2f), Vector3.zero, "summon ward glow", ticks, flat: false, steady: true);
		});
		FxKit.Try("bluntward", "light", () =>
		{
			Px.Lamp(mid, amber, Mathf.Max(3.5f, radius * 3f), 0.7f, Vector3.zero, ticks, steady: true);
		});
		FxKit.Try("bluntward", "orbs", () =>
		{
			Transform parent = FxKit.Pivot(mid, Vector3.zero, 0f, 1.5f);
			for (int i = 0; i < 2; i++)
			{
				GameObject gameObject = new GameObject("TD summon orb " + i);
				gameObject.transform.SetParent(parent, worldPositionStays: false);
				gameObject.transform.localPosition = Quaternion.Euler(0f, (float)i * 180f, 0f) * new Vector3(radius * 0.6f, 0f, 0f);
				Px.Flare(gameObject.transform, new Color(amber.r, amber.g, amber.b, 0.5f), 0.26f + 0.12f * radius, Vector3.zero, "summon orb " + i, ticks, flat: false, steady: true);
				FxKit.Trail(gameObject.transform, FxKit.SoftRibbons(), FxKit.Soft(new Color(1f, 0.65f, 0.25f), 0.5f), 0.6f, 0.05f + 0.02f * radius);
			}
		});
	}
}
