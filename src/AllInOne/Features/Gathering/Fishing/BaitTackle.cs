using System;
using System.Collections.Generic;
using UnityEngine;

namespace AllInOne.Angling;

public static class BaitTackle
{
	public static readonly Tackle Plain = new Tackle(0f, 1f, 0f, 1f, 0f, 0, false);

	private static readonly Dictionary<string, Tackle> Baits = new Dictionary<string, Tackle>(StringComparer.Ordinal)
	{
		["FishingBaitForest"] = new Tackle(24f),
		["FishingBaitSwamp"] = new Tackle(0f, 2f / 3f),
		["FishingBaitCave"] = new Tackle(0f, 1f, 0f, 1f, 0f, 1),
		["FishingBaitOcean"] = new Tackle(0f, 1f, 0f, 0.1f),
		["FishingBaitPlains"] = new Tackle(0f, 1f, 0.2f),
		["FishingBaitMistlands"] = new Tackle(0f, 1f, 0f, 1f, 0f, 0, treasureHunter: true),
		["FishingBaitAshlands"] = new Tackle(0f, 1f, 0f, 1f, 0.25f),
		["FishingBaitDeepNorth"] = new Tackle(24f, 2f / 3f)
	};

	public static Tackle For(string? bait)
	{
		if (FishingModule.baitTackle.Value == FishingModule.Toggle.Off || bait == null)
		{
			return Plain;
		}
		if (!Baits.TryGetValue(bait, out var value))
		{
			return Plain;
		}
		return value;
	}

	public static bool Accepts(Fish fish, string? bait, Player? player)
	{
		if (bait == null)
		{
			return false;
		}
		if (IsNative(fish, bait))
		{
			return true;
		}
		if (FishingModule.flexibleBait.Value == FishingModule.Toggle.On && player != null)
		{
			return UnlockedChance(fish, player) > 0f;
		}
		return false;
	}

	public static bool IsNative(Fish fish, string? bait)
	{
		if (bait == null)
		{
			return false;
		}
		foreach (Fish.BaitSetting bait2 in fish.m_baits)
		{
			if (bait2.m_bait != null && bait2.m_bait.name == bait)
			{
				return true;
			}
		}
		return false;
	}

	public static float UnlockedChance(Fish fish, Player player)
	{
		float num = 0f;
		foreach (Fish.BaitSetting bait in fish.m_baits)
		{
			if (bait.m_bait != null && player.IsKnownMaterial(bait.m_bait.m_itemData.m_shared.m_name))
			{
				num = Mathf.Max(num, bait.m_chance);
			}
		}
		return num;
	}
}
