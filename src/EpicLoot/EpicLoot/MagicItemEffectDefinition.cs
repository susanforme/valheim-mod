using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using EpicLoot.General;
using UnityEngine;

namespace EpicLoot;

[Serializable]
public class MagicItemEffectDefinition
{
	[Serializable]
	public class ValueDef
	{
		public float MinValue;

		public float MaxValue;

		public float Increment;

		public int GetStepCount()
		{
			if (!(Increment > 0f))
			{
				return 0;
			}
			return Mathf.FloorToInt((MaxValue - MinValue) / Increment + 0.001f);
		}
	}

	[Serializable]
	public class ValuesPerRarityDef
	{
		public ValueDef Magic;

		public ValueDef Rare;

		public ValueDef Epic;

		public ValueDef Legendary;

		public ValueDef Mythic;

		public ValueDef Ancient;

		public ValueDef GetValueDefForRarity(ItemRarity rarity)
		{
			switch (rarity)
			{
			case ItemRarity.Magic:
				return Magic;
			case ItemRarity.Rare:
				return Rare;
			case ItemRarity.Epic:
				return Epic;
			case ItemRarity.Legendary:
				return Legendary;
			case ItemRarity.Mythic:
				return Mythic;
			case ItemRarity.Ancient:
				return Ancient;
			default:
				EpicLoot.LogWarning($"Unknown rarity: {rarity}, returning Magic values");
				return Magic;
			}
		}
	}

	public string DisplayText = "";

	public string Description = "";

	public MagicItemEffectRequirements Requirements = new MagicItemEffectRequirements();

	public ValuesPerRarityDef ValuesPerRarity = new ValuesPerRarityDef();

	public float SelectionWeight = 1f;

	public bool CanBeAugmented = true;

	public bool CanBeDisenchanted = true;

	public bool CanBeRunified = true;

	public string Comment;

	public List<string> Prefixes = new List<string>();

	public List<string> Suffixes = new List<string>();

	public string EquipFx;

	public FxAttachMode EquipFxMode = FxAttachMode.Player;

	public string Ability;

	public Dictionary<string, float> Config = new Dictionary<string, float>();

	private static readonly Regex PascalCaseBoundary = new Regex("(?<=[a-z0-9])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])", RegexOptions.Compiled);

	public string Type { get; set; }

	public string GetConfigLabel(string key)
	{
		string text = key.ToLowerInvariant();
		if (Extensions.TryLocalize("mod_epicloot_me_" + Type.ToLowerInvariant() + "_config_" + text, out var localized))
		{
			return localized;
		}
		if (Extensions.TryLocalize("mod_epicloot_config_" + text, out var localized2))
		{
			return localized2;
		}
		return key;
	}

	public string GetName()
	{
		if (!string.IsNullOrEmpty(Type) && Extensions.TryLocalize("mod_epicloot_me_" + Type.ToLowerInvariant() + "_name", out var localized))
		{
			return localized;
		}
		if (!string.IsNullOrEmpty(Type))
		{
			return PascalCaseBoundary.Replace(Type, " ");
		}
		return string.Empty;
	}

	public bool CheckRequirements(ItemDrop.ItemData itemData, MagicItem magicItem, bool lootroll = true, bool augmentroll = false, bool runeroll = false)
	{
		if (Requirements == null)
		{
			return true;
		}
		return Requirements.CheckRequirements(itemData, magicItem, Type, lootroll, augmentroll, runeroll);
	}

	public ValueDef GetValuesForRarity(ItemRarity itemRarity)
	{
		return itemRarity switch
		{
			ItemRarity.Magic => ValuesPerRarity.Magic,
			ItemRarity.Rare => ValuesPerRarity.Rare,
			ItemRarity.Epic => ValuesPerRarity.Epic,
			ItemRarity.Legendary => ValuesPerRarity.Legendary,
			ItemRarity.Mythic => ValuesPerRarity.Mythic,
			ItemRarity.Ancient => ValuesPerRarity.Ancient,
			_ => throw new ArgumentOutOfRangeException("itemRarity", itemRarity, null),
		};
	}

	public override string ToString()
	{
		return "MagicItemEffectDefinition|" + Type;
	}
}
