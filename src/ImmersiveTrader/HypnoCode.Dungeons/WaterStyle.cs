using System;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal sealed class WaterStyle
{
	internal string Name;

	internal bool Game;

	internal float DepthFade;

	internal float NormalPower;

	internal float NormalScale;

	internal float RefractionScale;

	internal float FoamDepth;

	internal float Glossiness;

	internal Color Top;

	internal Color Bottom;

	internal Color Shallow;

	internal Color Surface;

	internal Color Foam;

	internal Color Tint;

	internal float Pulse;

	internal float PulseSpeed = 0.35f;

	internal static readonly WaterStyle[] All = new WaterStyle[5]
	{
		new WaterStyle
		{
			Name = "Game",
			Game = true,
			Tint = C(0.75f, 0.88f, 1f)
		},
		new WaterStyle
		{
			Name = "Tropical",
			DepthFade = 18f,
			NormalPower = 0.35f,
			NormalScale = 0.05f,
			RefractionScale = 0.06f,
			FoamDepth = 0.04f,
			Glossiness = 0.97f,
			Top = C(0.34f, 0.8f, 0.74f),
			Bottom = C(0.08f, 0.42f, 0.48f),
			Shallow = C(0.55f, 0.88f, 0.76f),
			Surface = C(0.85f, 0.97f, 0.97f),
			Foam = C(0.9f, 0.97f, 0.97f, 0.12f),
			Tint = C(0.8f, 0.96f, 0.96f)
		},
		new WaterStyle
		{
			Name = "Lake",
			DepthFade = 10f,
			NormalPower = 0.5f,
			NormalScale = 0.06f,
			RefractionScale = 0.06f,
			FoamDepth = 0.04f,
			Glossiness = 0.95f,
			Top = C(0.12f, 0.33f, 0.45f),
			Bottom = C(0.02f, 0.1f, 0.2f),
			Shallow = C(0.2f, 0.45f, 0.5f),
			Surface = C(0.6f, 0.75f, 0.85f),
			Foam = C(0.8f, 0.9f, 0.95f, 0.12f),
			Tint = C(0.7f, 0.85f, 0.95f)
		},
		new WaterStyle
		{
			Name = "Swamp",
			DepthFade = 3f,
			NormalPower = 0.8f,
			NormalScale = 0.08f,
			RefractionScale = 0.05f,
			FoamDepth = 0.06f,
			Glossiness = 0.9f,
			Top = C(0.22f, 0.3f, 0.1f),
			Bottom = C(0.07f, 0.12f, 0.06f),
			Shallow = C(0.3f, 0.3f, 0.12f),
			Surface = C(0.6f, 0.65f, 0.4f),
			Foam = C(0.7f, 0.75f, 0.55f, 0.2f),
			Tint = C(0.6f, 0.75f, 0.45f)
		},
		new WaterStyle
		{
			Name = "Ashlands",
			DepthFade = 6f,
			NormalPower = 0.6f,
			NormalScale = 0.08f,
			RefractionScale = 0.05f,
			FoamDepth = 0.05f,
			Glossiness = 0.92f,
			Top = C(0.55f, 0.2f, 0.2f),
			Bottom = C(0.34f, 0f, 0.06f),
			Shallow = C(0.45f, 0.15f, 0.15f),
			Surface = C(0.35f, 0.15f, 0.12f),
			Foam = C(0.9f, 0.5f, 0.4f, 0.25f),
			Tint = C(1f, 0.5f, 0.35f),
			Pulse = 0.18f
		}
	};

	internal static readonly string[] Names = new string[5] { "Game", "Tropical", "Lake", "Swamp", "Ashlands" };

	private static Color C(float r, float g, float b, float a = 1f)
	{
		return new Color(r, g, b, a);
	}

	internal static WaterStyle Get(string name)
	{
		WaterStyle[] all = All;
		foreach (WaterStyle waterStyle in all)
		{
			if (string.Equals(waterStyle.Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return waterStyle;
			}
		}
		return All[0];
	}

	internal void Apply(Material m, float pulse01 = 1f)
	{
		if (!Game && !(m == null))
		{
			Set(m, "_DepthFade", DepthFade);
			Set(m, "_NormalPower", NormalPower);
			Set(m, "_NormalScale", NormalScale);
			Set(m, "_RefractionScale", RefractionScale);
			Set(m, "_FoamDepth", FoamDepth);
			Set(m, "_Glossiness", Glossiness);
			Color c = Top * pulse01;
			c.a = Top.a;
			SetC(m, "_ColorTop", c);
			SetC(m, "_ColorBottom", Bottom);
			SetC(m, "_ColorBottomShallow", Shallow);
			SetC(m, "_SurfaceColor", Surface);
			SetC(m, "_FoamColor", Foam);
			SetC(m, "_AshlandsColorTop", c);
			SetC(m, "_AshlandsColorBottom", Bottom);
			SetC(m, "_AshlandsColorBottomShallow", Shallow);
			SetC(m, "_AshlandsSurfaceColor", Surface);
			SetC(m, "_AshlandsFoamColor", Foam);
		}
	}

	private static void Set(Material m, string name, float v)
	{
		if (m.HasProperty(name))
		{
			m.SetFloat(name, v);
		}
	}

	private static void SetC(Material m, string name, Color c)
	{
		if (m.HasProperty(name))
		{
			m.SetColor(name, c);
		}
	}
}
