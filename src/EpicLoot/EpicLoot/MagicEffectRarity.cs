using System.Collections.Generic;
using System.Linq;
using EpicLoot.Compendium;
using EpicLoot.Config;
using EpicLoot.Crafting;
using TMPro;
using UnityEngine;

namespace EpicLoot;

public static class MagicEffectRarity
{
	public const string LinkIdPrefix = "elrare";

	public const int MaxTier = 3;

	private static readonly char[] GlyphCandidates = new char[4] { '★', '✦', '◈', '◆' };

	private static char _tierGlyph = '◆';

	private static bool _glyphResolved;

	private static readonly float[] TierRatioCeilings = new float[3] { 0.35f, 0.125f, 0.0625f };

	private static readonly string[] TierColors = new string[3] { "#8FD8FF", "#C79BFF", "#FFD24A" };

	private static float _anchorWeight = float.NaN;

	private static float[] _rungsBelowAnchor = new float[0];

	private static void ResolveGlyph()
	{
		if (_glyphResolved)
		{
			return;
		}
		TMP_FontAsset tMP_FontAsset = MagicFontManager.GetTMPFont(MagicFontManager.TMP_FontOptions.AveriaSansLibre)?.font;
		TMP_FontAsset tMP_FontAsset2 = MagicFontManager.GetTMPFont(MagicFontManager.TMP_FontOptions.AveriaSerifLibre)?.font;
		if (tMP_FontAsset == null || tMP_FontAsset2 == null)
		{
			return;
		}
		_glyphResolved = true;
		char[] glyphCandidates = GlyphCandidates;
		foreach (char c in glyphCandidates)
		{
			if (tMP_FontAsset.HasCharacter(c, searchFallbacks: true, tryAddCharacter: true) && tMP_FontAsset2.HasCharacter(c, searchFallbacks: true, tryAddCharacter: true))
			{
				_tierGlyph = c;
				break;
			}
		}
		EpicLoot.Log($"Effect rarity marker: U+{(int)_tierGlyph:X4}");
	}

	public static void InvalidateAnchor()
	{
		_anchorWeight = float.NaN;
	}

	private static void EnsureAnchor()
	{
		if (float.IsNaN(_anchorWeight))
		{
			List<float> list = (from x in MagicItemEffectDefinitions.AllDefinitions.Values.Where(CanRoll)
				select x.SelectionWeight into x
				where x > 0f
				orderby x
				select x).ToList();
			_anchorWeight = ((list.Count > 0) ? list[list.Count / 2] : 0f);
			_rungsBelowAnchor = (from x in list.Where((float x) => x < _anchorWeight).Distinct()
				orderby x
				select x).ToArray();
		}
	}

	private static int GetRankTier(float weight)
	{
		for (int i = 0; i < _rungsBelowAnchor.Length && i < 3; i++)
		{
			if (Mathf.Approximately(weight, _rungsBelowAnchor[i]))
			{
				return 3 - i;
			}
		}
		return 0;
	}

	private static int GetRatioTier(float weight)
	{
		float num = weight / _anchorWeight;
		for (int num2 = TierRatioCeilings.Length - 1; num2 >= 0; num2--)
		{
			if (num < TierRatioCeilings[num2])
			{
				return num2 + 1;
			}
		}
		return 0;
	}

	public static float GetAnchorWeight()
	{
		EnsureAnchor();
		return _anchorWeight;
	}

	private static bool CanRoll(MagicItemEffectDefinition effectDef)
	{
		if (effectDef != null)
		{
			MagicItemEffectRequirements requirements = effectDef.Requirements;
			if (requirements == null || !requirements.NoRoll)
			{
				return !EnchantCostsHelper.EffectIsDeprecated(effectDef);
			}
		}
		return false;
	}

	public static int GetTier(MagicItemEffectDefinition effectDef)
	{
		if (!CanRoll(effectDef) || effectDef.SelectionWeight <= 0f)
		{
			return 0;
		}
		EnsureAnchor();
		if (_anchorWeight <= 0f)
		{
			return 0;
		}
		return Mathf.Min(GetRankTier(effectDef.SelectionWeight), GetRatioTier(effectDef.SelectionWeight));
	}

	public static int GetBestTier(MagicItem magicItem)
	{
		int num = 0;
		if (magicItem == null)
		{
			return num;
		}
		foreach (MagicItemEffect effect in magicItem.Effects)
		{
			MagicItemEffectDefinitions.AllDefinitions.TryGetValue(effect.EffectType, out var value);
			int tier = GetTier(value);
			if (tier > num)
			{
				num = tier;
			}
		}
		return num;
	}

	public static string Decorate(MagicItemEffectDefinition effectDef, string effectText, bool allowAnimation)
	{
		return Decorate(GetTier(effectDef), effectText, allowAnimation);
	}

	public static string Decorate(string effectType, string effectText, bool allowAnimation)
	{
		MagicItemEffectDefinitions.AllDefinitions.TryGetValue(effectType, out var value);
		return Decorate(value, effectText, allowAnimation);
	}

	public static string Decorate(int tier, string effectText, bool allowAnimation)
	{
		if (tier <= 0 || tier > 3 || ELConfig.EffectRarityFlareMode == null || ELConfig.EffectRarityFlareMode.Value == EffectRarityFlare.Off)
		{
			return effectText;
		}
		ResolveGlyph();
		string text = "<color=" + TierColors[tier - 1] + ">" + new string(_tierGlyph, tier) + "</color>";
		string text2 = effectText + " " + text;
		if (!allowAnimation || ELConfig.EffectRarityFlareMode.Value != EffectRarityFlare.Animated)
		{
			return text2;
		}
		return string.Format("<link=\"{0}{1}\">{2}</link>", "elrare", tier, text2);
	}
}
