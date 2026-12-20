using UnityEngine;

namespace EpicLoot.LootBeams;

internal static class BeamColor
{
	public static void Apply(GameObject root, Color color)
	{
		LineRenderer[] componentsInChildren = root.GetComponentsInChildren<LineRenderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material in sharedMaterials)
			{
				material.SetColor("_TintColor", KeepLuminosity(color, material.GetColor("_TintColor")));
			}
		}
		ParticleSystem[] componentsInChildren2 = root.GetComponentsInChildren<ParticleSystem>(includeInactive: true);
		foreach (ParticleSystem particleSystem in componentsInChildren2)
		{
			ParticleSystem.MainModule main = particleSystem.main;
			switch (main.startColor.mode)
			{
			case ParticleSystemGradientMode.Color:
				main.startColor = new ParticleSystem.MinMaxGradient(KeepLuminosity(color, main.startColor.color));
				break;
			case ParticleSystemGradientMode.TwoColors:
				main.startColor = new ParticleSystem.MinMaxGradient(KeepLuminosity(color, main.startColor.colorMin), KeepLuminosity(color, main.startColor.colorMax));
				break;
			}
			particleSystem.Clear();
			particleSystem.Play();
		}
	}

	private static Color KeepLuminosity(Color newColor, Color baseColor)
	{
		Color.RGBToHSV(newColor, out var H, out var S, out var V);
		Color.RGBToHSV(baseColor, out V, out var _, out var V2);
		return Color.HSVToRGB(H, S, V2);
	}
}
