using System;
using TMPro;
using UnityEngine;

namespace AllInOne.SkillFeatures;

internal static class SkillFontResolver
{
	private static TMP_FontAsset s_norseBold;

	private static bool s_loggedSuccess;

	private static bool s_loggedFailure;

	internal static TMP_FontAsset Resolve()
	{
		if (IsUsable(s_norseBold))
		{
			return s_norseBold;
		}
		if (Hud.instance != null)
		{
			TMP_Text[] componentsInChildren = Hud.instance.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			TMP_FontAsset font = FindBestNorseBold(componentsInChildren);
			if (IsUsable(font))
			{
				Cache(font);
				return s_norseBold;
			}
		}
		TMP_FontAsset[] fonts = Resources.FindObjectsOfTypeAll<TMP_FontAsset>();
		TMP_FontAsset font2 = FindBestNorseBold(fonts);
		if (IsUsable(font2))
		{
			Cache(font2);
			return s_norseBold;
		}
		if (Hud.instance != null)
		{
			TMP_Text[] componentsInChildren2 = Hud.instance.GetComponentsInChildren<TMP_Text>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				TMP_FontAsset font3 = ((componentsInChildren2[i] != null) ? componentsInChildren2[i].font : null);
				if (IsUsable(font3))
				{
					Cache(font3);
					return s_norseBold;
				}
			}
		}
		if (!s_loggedFailure)
		{
			s_loggedFailure = true;
			SkillServices.Log?.LogWarning("[BES HUD] Could not resolve a usable Valheim TMP font yet. HUD font binding will retry.");
		}
		return null;
	}

	internal static bool ApplyToHierarchy(GameObject root)
	{
		if (root == null)
		{
			return false;
		}
		TMP_FontAsset tMP_FontAsset = Resolve();
		if (!IsUsable(tMP_FontAsset))
		{
			return false;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		foreach (TMP_Text tMP_Text in componentsInChildren)
		{
			if (tMP_Text == null)
			{
				continue;
			}
			try
			{
				bool flag = false;
				if (tMP_Text.font != tMP_FontAsset)
				{
					tMP_Text.font = tMP_FontAsset;
					flag = true;
				}
				if (tMP_FontAsset.material != null && tMP_Text.fontSharedMaterial != tMP_FontAsset.material)
				{
					tMP_Text.fontSharedMaterial = tMP_FontAsset.material;
					flag = true;
				}
				if (tMP_Text.raycastTarget)
				{
					tMP_Text.raycastTarget = false;
				}
				if (flag)
				{
					tMP_Text.SetAllDirty();
				}
			}
			catch (Exception ex)
			{
				SkillServices.Log?.LogWarning("[BES HUD] Failed to bind game font to '" + tMP_Text.name + "': " + ex.Message);
			}
		}
		return true;
	}

	private static TMP_FontAsset FindBestNorseBold(TMP_Text[] texts)
	{
		if (texts == null)
		{
			return null;
		}
		TMP_FontAsset tMP_FontAsset = null;
		int num = -1;
		for (int i = 0; i < texts.Length; i++)
		{
			TMP_FontAsset tMP_FontAsset2 = ((texts[i] != null) ? texts[i].font : null);
			int num2 = Score(tMP_FontAsset2);
			if (num2 > num)
			{
				num = num2;
				tMP_FontAsset = tMP_FontAsset2;
			}
		}
		return (num > 0) ? tMP_FontAsset : null;
	}

	private static TMP_FontAsset FindBestNorseBold(TMP_FontAsset[] fonts)
	{
		if (fonts == null)
		{
			return null;
		}
		TMP_FontAsset tMP_FontAsset = null;
		int num = -1;
		for (int i = 0; i < fonts.Length; i++)
		{
			int num2 = Score(fonts[i]);
			if (num2 > num)
			{
				num = num2;
				tMP_FontAsset = fonts[i];
			}
		}
		return (num > 0) ? tMP_FontAsset : null;
	}

	private static int Score(TMP_FontAsset font)
	{
		if (!IsUsable(font))
		{
			return -1;
		}
		string text = (font.name ?? string.Empty).Replace(" ", string.Empty).Replace("_", string.Empty).Replace("-", string.Empty)
			.ToLowerInvariant();
		if (text == "norsebold" || text == "norseboldsdf")
		{
			return 100;
		}
		if (text.Contains("norsebold"))
		{
			return 90;
		}
		if (text.Contains("norse") && text.Contains("bold"))
		{
			return 80;
		}
		if (text.Contains("norse"))
		{
			return 60;
		}
		return 0;
	}

	private static bool IsUsable(TMP_FontAsset font)
	{
		if (font == null)
		{
			return false;
		}
		try
		{
			return font.material != null && font.atlasTexture != null;
		}
		catch
		{
			return false;
		}
	}

	private static void Cache(TMP_FontAsset font)
	{
		s_norseBold = font;
		if (!s_loggedSuccess)
		{
			s_loggedSuccess = true;
			SkillServices.Log?.LogInfo("[BES HUD] Runtime TMP font resolved from Valheim: " + font.name);
		}
	}
}
