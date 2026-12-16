using UnityEngine;
using UnityEngine.Rendering;

namespace ImmersiveTrader.Roots;

internal static class IconSizing
{
	internal static bool NoGpu => SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null;

	internal static Sprite Fit(Texture2D input, Sprite original, float fill = 0f)
	{
		Clean(input);
		if (!original || NoGpu)
		{
			return Sprite.Create(input, new Rect(0f, 0f, input.width, input.height), new Vector2(0.5f, 0.5f));
		}
		int num = Mathf.RoundToInt(original.rect.width);
		int num2 = Mathf.RoundToInt(original.rect.height);
		Rect textureRect = original.textureRect;
		RenderTexture temporary = RenderTexture.GetTemporary(num, num2, 0, RenderTextureFormat.ARGB32);
		RenderTexture active = RenderTexture.active;
		Texture2D texture2D = null;
		try
		{
			Graphics.Blit(original.texture, temporary, new Vector2(textureRect.width / (float)original.texture.width, textureRect.height / (float)original.texture.height), new Vector2(textureRect.x / (float)original.texture.width, textureRect.y / (float)original.texture.height));
			RenderTexture.active = temporary;
			texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D.ReadPixels(new Rect(0f, 0f, num, num2), 0, 0);
			texture2D.Apply();
			RectInt rectInt = Bounds(texture2D);
			RectInt rectInt2 = Bounds(input);
			if (fill > 0f)
			{
				int num3 = Mathf.RoundToInt((float)num * fill);
				int num4 = Mathf.RoundToInt((float)num2 * fill);
				rectInt = new RectInt((num - num3) / 2, (num2 - num4) / 2, num3, num4);
			}
			float num5 = Mathf.Min((float)rectInt.width / (float)rectInt2.width, (float)rectInt.height / (float)rectInt2.height);
			int num6 = Mathf.Max(1, Mathf.RoundToInt((float)rectInt2.width * num5));
			int num7 = Mathf.Max(1, Mathf.RoundToInt((float)rectInt2.height * num5));
			int num8 = rectInt.x + (rectInt.width - num6) / 2;
			int num9 = rectInt.y + (rectInt.height - num7) / 2;
			Color32[] array = new Color32[num * num2];
			Color32[] pixels = input.GetPixels32();
			for (int i = 0; i < num7; i++)
			{
				for (int j = 0; j < num6; j++)
				{
					int num10 = num8 + j;
					int num11 = num9 + i;
					if (num10 < 0 || num11 < 0 || num10 >= num || num11 >= num2)
					{
						continue;
					}
					int num12 = rectInt2.x + j * rectInt2.width / num6;
					int num13 = Mathf.Max(num12 + 1, rectInt2.x + (j + 1) * rectInt2.width / num6);
					int num14 = rectInt2.y + i * rectInt2.height / num7;
					int num15 = Mathf.Max(num14 + 1, rectInt2.y + (i + 1) * rectInt2.height / num7);
					float num16 = 0f;
					float num17 = 0f;
					float num18 = 0f;
					float num19 = 0f;
					int num20 = 0;
					for (int k = num14; k < num15 && k < input.height; k++)
					{
						for (int l = num12; l < num13 && l < input.width; l++)
						{
							Color32 color = pixels[k * input.width + l];
							num16 += (float)(color.r * color.a);
							num17 += (float)(color.g * color.a);
							num18 += (float)(color.b * color.a);
							num19 += (float)(int)color.a;
							num20++;
						}
					}
					if (num19 > 0f)
					{
						array[num11 * num + num10] = new Color32((byte)(num16 / num19), (byte)(num17 / num19), (byte)(num18 / num19), (byte)(num19 / (float)num20));
					}
				}
			}
			Texture2D texture2D2 = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
			texture2D2.SetPixels32(array);
			Clean(texture2D2);
			texture2D2.Apply();
			texture2D2.filterMode = FilterMode.Point;
			texture2D2.wrapMode = TextureWrapMode.Clamp;
			return Sprite.Create(texture2D2, new Rect(0f, 0f, num, num2), new Vector2(original.pivot.x / original.rect.width, original.pivot.y / original.rect.height), original.pixelsPerUnit);
		}
		finally
		{
			RenderTexture.active = active;
			RenderTexture.ReleaseTemporary(temporary);
			if ((bool)texture2D)
			{
				Object.Destroy(texture2D);
			}
		}
	}

	private static void Clean(Texture2D texture)
	{
		Color32[] pixels = texture.GetPixels32();
		byte[] array = new byte[pixels.Length * 4];
		for (int i = 0; i < pixels.Length; i++)
		{
			array[i * 4] = pixels[i].r;
			array[i * 4 + 1] = pixels[i].g;
			array[i * 4 + 2] = pixels[i].b;
			array[i * 4 + 3] = pixels[i].a;
		}
		array = IconMatte.Clean(array, texture.width, texture.height);
		for (int j = 0; j < pixels.Length; j++)
		{
			pixels[j] = new Color32(array[j * 4], array[j * 4 + 1], array[j * 4 + 2], array[j * 4 + 3]);
		}
		texture.SetPixels32(pixels);
		texture.Apply();
	}

	private static RectInt Bounds(Texture2D texture)
	{
		Color32[] pixels = texture.GetPixels32();
		int num = texture.width;
		int num2 = -1;
		int num3 = texture.height;
		int num4 = -1;
		for (int i = 0; i < texture.height; i++)
		{
			for (int j = 0; j < texture.width; j++)
			{
				if (pixels[i * texture.width + j].a > 16)
				{
					num = Mathf.Min(num, j);
					num2 = Mathf.Max(num2, j);
					num3 = Mathf.Min(num3, i);
					num4 = Mathf.Max(num4, i);
				}
			}
		}
		if (num2 >= num)
		{
			return new RectInt(num, num3, num2 - num + 1, num4 - num3 + 1);
		}
		return new RectInt(0, 0, texture.width, texture.height);
	}
}
