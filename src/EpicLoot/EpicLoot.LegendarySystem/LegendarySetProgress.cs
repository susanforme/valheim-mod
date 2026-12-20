using System;
using System.Collections.Generic;

namespace EpicLoot.LegendarySystem;

public sealed class LegendarySetProgress
{
	public LegendarySetInfo Set;

	public int FullCount;

	public readonly Dictionary<string, ItemRarity> EquippedPieces = new Dictionary<string, ItemRarity>();

	public readonly List<ItemRarity> PieceRarities = new List<ItemRarity>();

	public int Count => PieceRarities.Count;

	public bool IsFull
	{
		get
		{
			if (FullCount > 0)
			{
				return Count >= FullCount;
			}
			return false;
		}
	}

	public bool IsActive(SetBonusInfo bonus)
	{
		if (bonus != null)
		{
			return Count >= Math.Max(1, bonus.Count);
		}
		return false;
	}

	public ItemRarity? GetTier(SetBonusInfo bonus)
	{
		if (!IsActive(bonus))
		{
			return null;
		}
		return PieceRarities[Math.Max(1, bonus.Count) - 1];
	}
}
