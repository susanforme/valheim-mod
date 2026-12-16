using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class WraithLook
{
	internal static readonly Color Normal = new Color(1.15f, 1.15f, 1.25f, 1f);

	internal static readonly Color Glow = new Color(1.9f, 2.3f, 3.2f, 1f);

	internal static readonly Color Blue = new Color(0.42f, 0.8f, 1.9f, 1f);

	internal static readonly Color Frost = new Color(1.1f, 1.8f, 2.6f, 1f);

	private static Shader shader;

	private static Material line;

	private static Shader Pick()
	{
		if (shader != null)
		{
			return shader;
		}
		string[] array = new string[3] { "Sprites/Default", "UI/Default", "Unlit/Transparent" };
		foreach (string text in array)
		{
			shader = Shader.Find(text);
			if (shader != null)
			{
				Host.Log.LogInfo("IT dung wraith: the see-through shader is " + text + ".");
				return shader;
			}
		}
		Host.Log.LogWarning("IT dung wraith: no see-through shader found.");
		return shader;
	}

	internal static Material NewMaterial()
	{
		Material material = new Material(Pick())
		{
			name = "IT dung wraith"
		};
		Texture2D texture2D = Models.SmoothTexture("ghost");
		if (texture2D != null)
		{
			material.mainTexture = texture2D;
		}
		return material;
	}

	internal static Material LineMaterial()
	{
		if (line == null)
		{
			line = new Material(Pick())
			{
				name = "IT dung wraith line"
			};
		}
		return line;
	}
}
