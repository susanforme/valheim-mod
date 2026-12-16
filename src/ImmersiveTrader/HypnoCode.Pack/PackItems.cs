using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using HypnoCode.Dungeons;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.Rendering;

namespace HypnoCode.Pack;

internal static class PackItems
{
	private static bool done;

	internal static void Register()
	{
		if (done)
		{
			return;
		}
		done = true;
		int num = 0;
		PackKind[] all = PackKind.All;
		foreach (PackKind packKind in all)
		{
			try
			{
				Add(packKind);
				num++;
			}
			catch (Exception ex)
			{
				Host.Log.LogError("[juki] the item " + packKind.Item + " was not made: " + ex);
			}
		}
		Host.Log.LogInfo("[juki] registered " + num + " items.");
	}

	private static void Add(PackKind kind)
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab(kind.Donor);
		if (prefab == null)
		{
			throw new InvalidOperationException("the game's " + kind.Donor + " is missing");
		}
		CustomItem customItem = new CustomItem(kind.Item, "Trophy" + kind.Donor);
		ItemDrop.ItemData.SharedData shared = customItem.ItemDrop.m_itemData.m_shared;
		Sprite trophy = ((shared.m_icons != null && shared.m_icons.Length != 0) ? shared.m_icons[0] : null);
		Sprite sprite = Icon(kind, trophy, active: false);
		Sprite sprite2 = Icon(kind, trophy, active: true);
		float runSpeed = prefab.GetComponent<Character>().m_runSpeed;
		shared.m_name = kind.Title;
		shared.m_description = "$td_juki_speed: " + runSpeed.ToString("0.#", CultureInfo.InvariantCulture) + "\n$td_juki_carry: " + kind.Capacity.ToString("0", CultureInfo.InvariantCulture) + "\n$td_juki_slots: " + kind.Width * kind.Height + " (" + kind.Width + "x" + kind.Height + ")\n\n$td_juki_summonhint";
		shared.m_icons = new Sprite[2] { sprite, sprite2 };
		shared.m_variants = 2;
		shared.m_itemType = ItemDrop.ItemData.ItemType.Misc;
		shared.m_weight = 1f;
		shared.m_maxStackSize = 1;
		shared.m_maxQuality = 1;
		shared.m_useDurability = false;
		shared.m_teleportable = true;
		shared.m_questItem = false;
		shared.m_equipDuration = 0f;
		shared.m_value = 0;
		Transform transform = customItem.ItemPrefab.transform.Find("attach");
		if (transform != null)
		{
			transform.name = "juki_model";
		}
		if (!ItemManager.Instance.AddItem(customItem))
		{
			throw new InvalidOperationException("Jotunn refused the item");
		}
	}

	private static Texture2D Embedded(string name)
	{
		using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ImmersiveTrader.Dungeons.assets." + name + ".png");
		if (stream == null)
		{
			throw new InvalidOperationException("no embedded " + name + ".png");
		}
		MemoryStream memoryStream = new MemoryStream();
		stream.CopyTo(memoryStream);
		Texture2D texture2D = new Texture2D(2, 2, TextureFormat.RGBA32, mipChain: false)
		{
			name = name,
			wrapMode = TextureWrapMode.Clamp
		};
		texture2D.LoadImage(memoryStream.ToArray(), markNonReadable: false);
		return texture2D;
	}

	internal static Sprite Picture(string name)
	{
		Texture2D texture2D = Embedded(name);
		return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Sprite Icon(PackKind kind, Sprite trophy, bool active)
	{
		Color[] array = new Color[4096];
		bool flag = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null;
		if (flag)
		{
			try
			{
				Stamp(array, 64, Read(trophy), 0, 0, 64, trim: false, right: false);
			}
			catch (Exception ex)
			{
				Host.Log.LogError("[juki] the trophy picture of " + kind.Donor + " could not be read: " + ex.Message);
			}
		}
		if (active)
		{
			for (int i = 0; i < array.Length; i++)
			{
				Color color = array[i];
				float b = color.r * 0.3f + color.g * 0.59f + color.b * 0.11f;
				array[i] = new Color(Mathf.Lerp(color.r, b, 0.7f) * 0.75f, Mathf.Lerp(color.g, b, 0.7f) * 0.75f, Mathf.Lerp(color.b, b, 0.7f) * 0.75f, color.a);
			}
		}
		if (flag)
		{
			int num = 28;
			if (kind.Saddle)
			{
				GameObject prefab = PrefabManager.Instance.GetPrefab("Saddle" + kind.Donor);
				ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
				Sprite sprite = ((itemDrop != null && itemDrop.m_itemData.m_shared.m_icons.Length != 0) ? itemDrop.m_itemData.m_shared.m_icons[0] : null);
				if (sprite != null)
				{
					Stamp(array, 64, Read(sprite), 64 - num, 64 - num, num, trim: false, right: false);
				}
				else
				{
					Host.Log.LogWarning("[juki] no saddle picture for " + kind.Donor);
				}
			}
			Stamp(array, 64, Embedded("juki_crates"), 64 - num - 2, 0, num + 2, trim: true, right: true);
			if (active)
			{
				Stamp(array, 64, Embedded("juki_check"), 0, 0, num, trim: true, right: false);
			}
		}
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = kind.Item + (active ? "_out" : "");
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.SetPixels(array);
		texture2D.Apply();
		return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static Texture2D Read(Sprite sprite)
	{
		Texture2D texture = sprite.texture;
		RenderTexture temporary = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
		RenderTexture active = RenderTexture.active;
		Graphics.Blit(texture, temporary);
		RenderTexture.active = temporary;
		Rect textureRect = sprite.textureRect;
		Texture2D texture2D = new Texture2D((int)textureRect.width, (int)textureRect.height, TextureFormat.RGBA32, mipChain: false);
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.ReadPixels(textureRect, 0, 0);
		texture2D.Apply();
		RenderTexture.active = active;
		RenderTexture.ReleaseTemporary(temporary);
		return texture2D;
	}

	private static void Stamp(Color[] pixels, int size, Texture2D stamp, int left, int bottom, int side, bool trim, bool right)
	{
		float a = 0f;
		float a2 = 0f;
		float b = 1f;
		float b2 = 1f;
		int num = side;
		int num2 = side;
		if (trim)
		{
			Color[] pixels2 = stamp.GetPixels();
			int num3 = stamp.width;
			int num4 = stamp.height;
			int num5 = -1;
			int num6 = -1;
			for (int i = 0; i < stamp.height; i++)
			{
				for (int j = 0; j < stamp.width; j++)
				{
					if (pixels2[i * stamp.width + j].a > 0.04f)
					{
						num3 = Mathf.Min(num3, j);
						num4 = Mathf.Min(num4, i);
						num5 = Mathf.Max(num5, j);
						num6 = Mathf.Max(num6, i);
					}
				}
			}
			if (num5 >= 0)
			{
				a = (float)num3 / (float)stamp.width;
				b = ((float)num5 + 1f) / (float)stamp.width;
				a2 = (float)num4 / (float)stamp.height;
				b2 = ((float)num6 + 1f) / (float)stamp.height;
				float num7 = (float)side / (float)Mathf.Max(num5 - num3 + 1, num6 - num4 + 1);
				num = Mathf.Max(1, Mathf.RoundToInt((float)(num5 - num3 + 1) * num7));
				num2 = Mathf.Max(1, Mathf.RoundToInt((float)(num6 - num4 + 1) * num7));
				if (right)
				{
					left += side - num;
				}
			}
		}
		for (int k = 0; k < num2; k++)
		{
			for (int l = 0; l < num; l++)
			{
				float num8 = 0f;
				float num9 = 0f;
				float num10 = 0f;
				float num11 = 0f;
				for (int m = 0; m < 4; m++)
				{
					for (int n = 0; n < 4; n++)
					{
						Color pixelBilinear = stamp.GetPixelBilinear(Mathf.Lerp(a, b, ((float)l + ((float)n + 0.5f) / 4f) / (float)num), Mathf.Lerp(a2, b2, ((float)k + ((float)m + 0.5f) / 4f) / (float)num2));
						num8 += pixelBilinear.r * pixelBilinear.a;
						num9 += pixelBilinear.g * pixelBilinear.a;
						num10 += pixelBilinear.b * pixelBilinear.a;
						num11 += pixelBilinear.a;
					}
				}
				if (!(num11 <= 0f))
				{
					Color color = new Color(num8 / num11, num9 / num11, num10 / num11, num11 / 16f);
					int num12 = (bottom + k) * size + left + l;
					Color color2 = pixels[num12];
					float num13 = color.a + color2.a * (1f - color.a);
					if (!(num13 <= 0f))
					{
						Color color3 = new Color(color.r, color.g, color.b) * (color.a / num13) + new Color(color2.r, color2.g, color2.b) * (color2.a * (1f - color.a) / num13);
						color3.a = num13;
						pixels[num12] = color3;
					}
				}
			}
		}
	}
}
