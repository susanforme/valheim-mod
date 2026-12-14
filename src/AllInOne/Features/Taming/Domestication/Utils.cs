// Adapted from Meldurson, LetMeTameYou 0.1.1.
using System;
using System.Globalization;
using UnityEngine;

namespace AllInOne.Domestication;

internal static class Utils
{
	public static string GetPrefabName(string name)
	{
		int num = name.IndexOf('(');
		if (num != -1)
		{
			return name.Remove(num);
		}
		return name;
	}

	public static bool addToZNS(GameObject go)
	{
		ZNetScene instance = ZNetScene.instance;
		if (!instance)
		{
			return false;
		}
		int stableHashCode = go.name.GetStableHashCode();
		if (instance.m_namedPrefabs.ContainsKey(stableHashCode))
		{
			return false;
		}
		if ((bool)go.GetComponent<ZNetView>())
		{
			instance.m_prefabs.Add(go);
		}
		else
		{
			instance.m_nonNetViewPrefabs.Add(go);
		}
		instance.m_namedPrefabs.Add(stableHashCode, go);
		TameManager.OnExit(() =>
		{
			if (!instance) return;
			instance.m_prefabs.Remove(go);
			instance.m_nonNetViewPrefabs.Remove(go);
			if (instance.m_namedPrefabs.TryGetValue(stableHashCode,out var entry) && entry == go)
				instance.m_namedPrefabs.Remove(stableHashCode);
		});

		return true;
	}

	public static bool addItemToODB(GameObject go, ObjectDB odb)
	{
		int stableHashCode = go.name.GetStableHashCode();
		if (go.GetComponent<ItemDrop>() == null)
		{
			return false;
		}
		if (odb.m_itemByHash.ContainsKey(stableHashCode))
		{
			return false;
		}
		addToZNS(go);
		odb.m_items.Add(go);
		odb.m_itemByHash.Add(stableHashCode, go);
		TameManager.OnExit(() =>
		{
			if (!odb) return;
			odb.m_items.Remove(go);
			if (odb.m_itemByHash.TryGetValue(stableHashCode,out var entry) && entry == go)
				odb.m_itemByHash.Remove(stableHashCode);
		});
		return true;
	}

	public static Color colFromHex(string hexStr)
	{
		try
		{
			int num = int.Parse(hexStr.Replace("#", ""), NumberStyles.HexNumber);
			float num2 = num & 0xFF;
			float num3 = (num >> 8) & 0xFF;
			float num4 = (num >> 16) & 0xFF;

			return new Color(num4 / 255f, num3 / 255f, num2 / 255f);
		}
		catch
		{
			DBG.blogWarning(Loc.T("Utils.Invalid_egg_color_format"));
			return Color.white;
		}
	}

	public static Texture2D changeEggTex(Texture2D oldTex, Color col, bool invertShadow)
	{
		Texture2D texture2D = UnityEngine.Object.Instantiate(oldTex);

		int num = Mathf.Min(3, texture2D.mipmapCount);
		for (int i = 0; i < num; i++)
		{
			Color[] pixels = texture2D.GetPixels(i);

			for (int j = 0; j < pixels.Length; j++)
			{
				Color color = pixels[j];
				if (invertShadow)
				{
					Color color2 = new Color(1f - color.r, 1f - color.g, 1f - color.b);
					Color color3 = color2 - new Color(Mathf.Min(color2.r, 0.6f), Mathf.Min(color2.g, 0.6f), Mathf.Min(color2.b, 0.6f));
					Color color4 = pixels[j] * col;
					pixels[j] = color4 - color4 * color3 * 1f;
					pixels[j] = changeHue(color4, 0.5f) * color2 * 1.3f + pixels[j];
				}
				else
				{
					pixels[j] *= col;
				}
				pixels[j].a = color.a;
			}
			texture2D.SetPixels(pixels, i);
		}
		texture2D.Apply(updateMipmaps: false);
		return texture2D;
	}

	public static Color changeHue(Color col, float hue)
	{
		Color.RGBToHSV(col, out var H, out var S, out var V);
		H = (H + hue) % 1f;
		return Color.HSVToRGB(H, S, V);
	}
}
