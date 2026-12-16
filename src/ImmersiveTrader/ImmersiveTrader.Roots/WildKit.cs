using System.Collections.Generic;
using System.Reflection;
using HypnoCode.Dungeons;
using UnityEngine;

namespace ImmersiveTrader.Roots;

internal static class WildKit
{
	private static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

	private static readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();

	internal static Texture2D Texture(string file, bool linear = false)
	{
		string key = file + "|" + linear;
		if (textures.TryGetValue(key, out var value))
		{
			return value;
		}
		byte[] array = HypnoCode.Dungeons.Models.Raw(file);
		Texture2D texture2D = null;
		if (array != null)
		{
			texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false, linear)
			{
				name = "IT " + file,
				wrapMode = TextureWrapMode.Clamp,
				filterMode = FilterMode.Point,
				anisoLevel = 0
			};
			texture2D.LoadImage(array, markNonReadable: false);
		}
		textures[key] = texture2D;
		return texture2D;
	}

	internal static Sprite Icon(string file)
	{
		if (icons.TryGetValue(file, out var value))
		{
			return value;
		}
		byte[] array = HypnoCode.Dungeons.Models.Raw(file);
		Sprite sprite = null;
		if (array != null)
		{
			Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
			{
				name = "IT " + file
			};
			texture2D.LoadImage(array);
			sprite = Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
		}
		icons[file] = sprite;
		return sprite;
	}

	internal static ItemDrop.ItemData.SharedData Copy(ItemDrop.ItemData.SharedData original)
	{
		ItemDrop.ItemData.SharedData sharedData = new ItemDrop.ItemData.SharedData();
		FieldInfo[] fields = typeof(ItemDrop.ItemData.SharedData).GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			fieldInfo.SetValue(sharedData, fieldInfo.GetValue(original));
		}
		return sharedData;
	}
}
