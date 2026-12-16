using System.IO;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader;

internal static class EmbeddedAssets
{
	internal static Texture2D? LoadTexture(string resource, bool mipmaps = true, FilterMode filter = FilterMode.Trilinear, TextureWrapMode? wrap = null, string? name = null, string? missing = null, bool missingIsError = false)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(resource);
		if (stream == null)
		{
			if (missing != null)
			{
				if (missingIsError)
				{
					Plugin.Log.LogError(missing);
				}
				else
				{
					Plugin.Log.LogWarning(missing);
				}
			}
			return null;
		}
		using MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipmaps);
		if (!texture2D.LoadImage(memoryStream.ToArray()))
		{
			return null;
		}
		texture2D.filterMode = filter;
		if (wrap.HasValue)
		{
			texture2D.wrapMode = wrap.Value;
		}
		if (name != null)
		{
			texture2D.name = name;
		}
		return texture2D;
	}

	internal static Sprite? LoadSprite(string resource, string spriteName, TextureWrapMode? wrap = null, string? missing = null, bool missingIsError = false, bool mipmaps = true, FilterMode filter = FilterMode.Trilinear)
	{
		Texture2D texture2D = LoadTexture(resource, mipmaps, filter, wrap, null, missing, missingIsError);
		if (texture2D == null)
		{
			return null;
		}
		Sprite sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f));
		sprite.name = spriteName;
		return sprite;
	}
}
