using UnityEngine;

namespace HypnoCode.Crafting;

internal static class Icons
{
	private static Texture2D Readable(Texture source)
	{
		RenderTexture temporary = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default);
		Graphics.Blit(source, temporary);
		RenderTexture active = RenderTexture.active;
		RenderTexture.active = temporary;
		Texture2D texture2D = new Texture2D(source.width, source.height, TextureFormat.RGBA32, mipChain: false);
		texture2D.ReadPixels(new Rect(0f, 0f, source.width, source.height), 0, 0);
		texture2D.Apply();
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		return texture2D;
	}

	internal static Sprite WhiteOf(Sprite source)
	{
		if (source == null)
		{
			return null;
		}
		Rect textureRect = source.textureRect;
		int x = (int)textureRect.x;
		int y = (int)textureRect.y;
		int num = (int)textureRect.width;
		int num2 = (int)textureRect.height;
		Texture2D texture2D = Readable(source.texture);
		Color[] pixels = texture2D.GetPixels(x, y, num, num2);
		Object.Destroy(texture2D);
		for (int i = 0; i < pixels.Length; i++)
		{
			Color color = pixels[i];
			float num3 = Mathf.Clamp01(0.5f + 0.6f * (0.299f * color.r + 0.587f * color.g + 0.114f * color.b));
			pixels[i] = new Color(num3, num3, num3, color.a);
		}
		Texture2D texture2D2 = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
		texture2D2.filterMode = FilterMode.Bilinear;
		texture2D2.hideFlags = HideFlags.HideAndDontSave;
		texture2D2.SetPixels(pixels);
		texture2D2.Apply();
		Sprite sprite = Sprite.Create(texture2D2, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f), 100f);
		sprite.hideFlags = HideFlags.HideAndDontSave;
		return sprite;
	}
}
