using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class ObjectFx
{
	internal enum Kind
	{
		Blades,
		Swirl,
		Spiral,
		Hunter
	}

	internal static float HeightOf(Kind kind)
	{
		if (kind != Kind.Blades)
		{
			return 1f;
		}
		return 1.5f;
	}

	internal static GameObject Attach(Transform parent, Kind kind, Color colour, float size, Vector3 at)
	{
		GameObject gameObject = new GameObject("IT quest vfx " + kind);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		gameObject.transform.localPosition = at;
		FxRig fxRig = gameObject.AddComponent<FxRig>();
		fxRig.Fixed = true;
		fxRig.Effect = "object " + kind;
		Transform transform = new GameObject("mid").transform;
		float num = HeightOf(kind);
		transform.SetParent(gameObject.transform, worldPositionStays: false);
		transform.localPosition = new Vector3(0f, num * 0.5f, 0f);
		string who = "object " + kind;
		switch (kind)
		{
		case Kind.Blades:
			Blades(fxRig, transform, who, colour, size / 0.38f, num);
			break;
		case Kind.Swirl:
			Swirl(fxRig, transform, who, colour, size / 0.38f, num);
			break;
		case Kind.Spiral:
			Spiral(fxRig, transform, who, colour, size / 0.3f, num);
			break;
		default:
			Hunter(fxRig, transform, who, colour, size / 0.5f, num);
			break;
		}
		return gameObject;
	}

	private static Color Lighter(Color c, float t)
	{
		return Color.Lerp(c, Color.white, t);
	}

	private static Color Darker(Color c, float t)
	{
		return Color.Lerp(c, Color.black, t);
	}

	private static float Thick(float k, float width)
	{
		return width * Mathf.Clamp(k, 0.9f, 1.5f) * 1.7f;
	}

	private static void Column(FxRig rig, string who, Color c, float height, float k, float intensity)
	{
		float range = Mathf.Max(3f, 3.5f * k);
		float[] array = new float[3] { 0.2f, 0.55f, 0.9f };
		for (int i = 0; i < array.Length; i++)
		{
			float y = height * array[i] * ((height > 1.2f) ? 1.05f : 1f);
			FxKit.Try(who, "light " + i, () =>
			{
				Px.Lamp(rig.transform, c, range, intensity, new Vector3(0f, y, 0f), rig.Ticks);
			});
		}
	}

	private static void Blades(FxRig rig, Transform mid, string who, Color c, float k, float height)
	{
		FxKit.Try(who, "glow", () =>
		{
			Px.Flare(mid, new Color(c.r, c.g, c.b, 0.14f), Mathf.Max(1.3f * k, height * 0.9f), Vector3.zero, "object glow", rig.Ticks);
		});
		Column(rig, who, c, height, k, 0.7f);
		FxKit.Try(who, "streaks", () =>
		{
			Gradient colour = FxKit.Soft(Lighter(c, 0.2f), 0.95f);
			Material material = FxKit.SoftRibbons();
			float[] array = new float[9] { 0.06f, 0.17f, 0.28f, 0.39f, 0.5f, 0.61f, 0.72f, 0.83f, 0.94f };
			float[] array2 = new float[9] { 3f, -3.4f, 2.6f, -3.8f, 3.2f, -2.8f, 3.6f, -3.1f, 2.9f };
			float[] array3 = new float[9] { 14f, -16f, 8f, -10f, 18f, -12f, 10f, -18f, 6f };
			for (int i = 0; i < array.Length; i++)
			{
				FxKit.Wirek(rig.transform, material, colour, 1, (0.32f + 0.015f * (float)i) * k, array[i] * height, array2[i], 0.45f, Thick(k, 0.024f), array3[i], 0f);
			}
		});
	}

	private static void Swirl(FxRig rig, Transform mid, string who, Color c, float k, float height)
	{
		HandPotion.Spec spec = HandPotion.Rested;
		float num = 0.2f * k;
		spec.Radius = num;
		spec.Tall = Mathf.Max(1.25f, height / (2f * num));
		spec.SparkWorld = false;
		spec.GlowSize = Mathf.Max(1.3f * k, height * 0.9f);
		spec.GlowCap = 0.3f;
		spec.Speed0 = 0.08f * k;
		spec.Speed1 = 0.18f * k;
		spec.Life0 = 1.4f;
		spec.Life1 = 2f;
		spec.SparkSpeed = 0.5f * Mathf.Max(0.5f, k);
		spec.SparkSize = 0.06f;
		spec.Width = Thick(k, 0.018f);
		spec.Rate = 16f;
		spec.SparkRate = 9f;
		FxKit.Try(who, "swirl", () =>
		{
			HandPotion.Swirl("vfx_MeadHasty", mid, spec, Lighter(c, 0.45f));
		});
		FxKit.Try(who, "sparks", () =>
		{
			HandPotion.Sparks("vfx_MeadHasty", mid, spec, Lighter(c, 0.3f));
		});
		FxKit.Try(who, "glow", () =>
		{
			HandPotion.Glow("vfx_MeadHasty", mid, spec, c);
		});
		Column(rig, who, c, height, k, 0.8f);
	}

	private static void Spiral(FxRig rig, Transform mid, string who, Color c, float k, float height)
	{
		Transform root = rig.transform;
		Gradient[] ribbons = new Gradient[3]
		{
			FxKit.Soft(Lighter(c, 0.4f), 0.9f),
			FxKit.Soft(c, 0.9f),
			FxKit.Soft(Darker(c, 0.3f), 0.9f)
		};
		FxKit.Try(who, "ribbons", () =>
		{
			FxKit.Wirek(root, FxKit.SoftRibbons(), ribbons, 0.12f * k, height * 0.5f, 6f, 0.7f, Thick(k, 0.022f), 0f, height * 0.45f);
		});
		FxKit.Try(who, "ring", () =>
		{
			Px.Flare(root, new Color(c.r, c.g, c.b, 0.25f), Mathf.Max(0.8f * k, 0.7f), new Vector3(0f, 0.04f, 0f), "object ring", rig.Ticks, flat: true);
		});
		FxKit.Try(who, "sparkles", () =>
		{
			float num = 0.2f * k;
			Color color = Lighter(c, 0.6f);
			ScrollFx.Motes(mid, "object sparkles", new Color(c.r, c.g, c.b, 0.95f), new Color(color.r, color.g, color.b, 0.95f), num, Mathf.Max(1.2f, height / (2f * num)), 14f, 0.5f, 0.03f, 0.06f, Vector3.zero);
		});
		Column(rig, who, c, height, k, 0.7f);
	}

	private static void Hunter(FxRig rig, Transform mid, string who, Color c, float k, float height)
	{
		HandPotion.Spec spec = HandPotion.Hand;
		float num = 0.1f * k;
		spec.Rate = 22f;
		spec.Radius = num;
		spec.Tall = Mathf.Max(1.5f, height / (2f * num));
		spec.Speed0 = 0.3f * k;
		spec.Speed1 = 0.6f * k;
		spec.GlowSize = Mathf.Max(0.8f * k, height * 0.8f);
		spec.Width = Thick(k, 0.016f);
		spec.SparkWorld = false;
		spec.SparkSize = 0.06f;
		spec.SparkRate = 12f;
		spec.GlowCap = 0.35f;
		FxKit.Try(who, "swirl", () =>
		{
			HandPotion.Swirl("vfx_Potion_stamina_medium", mid, spec, c);
		});
		FxKit.Try(who, "sparks", () =>
		{
			HandPotion.Sparks("vfx_Potion_stamina_medium", mid, spec, Lighter(c, 0.45f));
		});
		FxKit.Try(who, "glow", () =>
		{
			HandPotion.Glow("vfx_Potion_stamina_medium", mid, spec, c);
		});
		Column(rig, who, c, height, k, 1f);
		FxKit.Try(who, "wake", () =>
		{
			FxKit.Wirek(rig.transform, FxKit.SoftRibbons(), FxKit.Soft(Lighter(c, 0.35f), 0.9f), 1, 0.1f * k, height * 0.5f, 6.5f, 0.5f, Thick(k, 0.03f), 0f, height * 0.4f);
		});
	}
}
