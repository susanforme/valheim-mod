using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShipIcons
{
	private const int BaseCell = 8;

	private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

	internal static readonly Color Green = new Color(0.31f, 0.62f, 0.3f);

	internal static readonly Color Yellow = new Color(0.85f, 0.68f, 0.16f);

	internal static readonly Color Red = new Color(0.74f, 0.26f, 0.22f);

	internal static readonly Color Amber = new Color(0.9f, 0.58f, 0.18f);

	internal static Color ColourOf(ShipUpgrade u)
	{
		if (u.Part != ShipPart.Lantern)
		{
			return ShipUpgrades.BiomeColors[Math.Max(0, Array.IndexOf(ShipUpgrades.Biomes, ShipUpgrades.SellerBiome(u)))];
		}
		return Amber;
	}

	private static int BiomeOf(ShipUpgrade u)
	{
		return Math.Max(0, Array.IndexOf(ShipUpgrades.Biomes, ShipUpgrades.SellerBiome(u)));
	}

	internal static Sprite? Of(ShipUpgrade u)
	{
		string text = u.Part.ToString() + "|" + u.Variant + "|" + u.Level + "|" + ((u.Part == ShipPart.Lantern) ? "" : ShipUpgrades.SellerBiome(u));
		if (Cache.TryGetValue(text, out Sprite value) && value != null)
		{
			return value;
		}
		try
		{
			Sprite sprite = ((u.Part == ShipPart.Lantern) ? LanternIcon(u.Variant, u.Level) : Draw(u));
			if (sprite != null)
			{
				Cache[text] = sprite;
			}
			return sprite;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Ship scroll icon " + text + " could not be drawn: " + ex.Message);
			return null;
		}
	}

	private static Sprite? LanternIcon(string variant, int level)
	{
		string name = ShipUpgrades.VanillaLantern(variant);
		GameObject gameObject = ((PrefabManager.Instance != null) ? PrefabManager.Instance.GetPrefab(name) : null) ?? ((ObjectDB.instance != null) ? ObjectDB.instance.GetItemPrefab(name) : null);
		Sprite[] array = ((!(gameObject != null)) ? null : gameObject.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_icons);
		if (array == null || array.Length == 0 || array[0] == null)
		{
			return null;
		}
		Sprite sprite = array[0];
		Rect textureRect = sprite.textureRect;
		int num = (int)textureRect.width;
		int num2 = (int)textureRect.height;
		RenderTexture temporary = RenderTexture.GetTemporary(sprite.texture.width, sprite.texture.height, 0, RenderTextureFormat.ARGB32);
		Graphics.Blit(sprite.texture, temporary);
		RenderTexture active = RenderTexture.active;
		RenderTexture.active = temporary;
		Texture2D texture2D = new Texture2D(num, num2, TextureFormat.RGBA32, mipChain: false);
		texture2D.ReadPixels(new Rect(textureRect.x, textureRect.y, num, num2), 0, 0);
		texture2D.Apply();
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		Color[] pixels = texture2D.GetPixels();
		float[] array2 = new float[pixels.Length * 4];
		for (int i = 0; i < pixels.Length; i++)
		{
			array2[i * 4] = pixels[i].r;
			array2[i * 4 + 1] = pixels[i].g;
			array2[i * 4 + 2] = pixels[i].b;
			array2[i * 4 + 3] = pixels[i].a;
		}
		ShipScrollPainter.CornerNumeral(array2, num, num2, level);
		for (int j = 0; j < pixels.Length; j++)
		{
			pixels[j] = new Color(array2[j * 4], array2[j * 4 + 1], array2[j * 4 + 2], array2[j * 4 + 3]);
		}
		texture2D.SetPixels(pixels);
		texture2D.Apply();
		texture2D.name = "IT_ShipLantern_" + variant + level;
		texture2D.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		Sprite sprite2 = Sprite.Create(texture2D, new Rect(0f, 0f, num, num2), new Vector2(0.5f, 0.5f));
		sprite2.name = texture2D.name;
		sprite2.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		return sprite2;
	}

	private static Sprite? Draw(ShipUpgrade u)
	{
		Texture2D texture2D = EnhancementScrollItems.Atlas();
		if (texture2D == null || texture2D.width < 1152 || texture2D.height < 128)
		{
			return null;
		}
		Color[] pixels = texture2D.GetPixels(1024, 0, 128, 128);
		float[] array = new float[pixels.Length * 4];
		for (int i = 0; i < pixels.Length; i++)
		{
			array[i * 4] = pixels[i].r;
			array[i * 4 + 1] = pixels[i].g;
			array[i * 4 + 2] = pixels[i].b;
			array[i * 4 + 3] = pixels[i].a;
		}
		int part = ((u.Part != ShipPart.Sail) ? ((u.Part == ShipPart.Oars) ? 1 : ((u.Part == ShipPart.Hull) ? 2 : 3)) : 0);
		float[] array2 = ShipScrollPainter.Paint(array, part, u.Level, BiomeOf(u));
		Color[] array3 = new Color[pixels.Length];
		for (int j = 0; j < array3.Length; j++)
		{
			array3[j] = new Color(array2[j * 4], array2[j * 4 + 1], array2[j * 4 + 2], array2[j * 4 + 3]);
		}
		Texture2D texture2D2 = new Texture2D(128, 128, TextureFormat.RGBA32, mipChain: true)
		{
			name = "IT_ShipScroll_" + u.Part.ToString() + u.Variant + u.Level,
			filterMode = FilterMode.Trilinear,
			wrapMode = TextureWrapMode.Clamp
		};
		texture2D2.SetPixels(array3);
		texture2D2.Apply(updateMipmaps: true);
		texture2D2.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		Sprite sprite = Sprite.Create(texture2D2, new Rect(0f, 0f, 128f, 128f), new Vector2(0.5f, 0.5f));
		sprite.name = texture2D2.name;
		sprite.hideFlags |= HideFlags.DontUnloadUnusedAsset;
		return sprite;
	}
}
