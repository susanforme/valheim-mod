using System.Collections.Generic;

namespace EpicLoot.LegendarySystem;

public static class SetBonusEvaluator
{
	public static float GetBonusValue(SetBonusInfo bonus, ItemRarity tier)
	{
		return UniqueLegendaryHelper.ResolveValues(bonus?.Effect, tier)?.MinValue ?? 1f;
	}

	public static LegendarySetProgress GetSetProgress(Player player, LegendarySetInfo set)
	{
		if (!(player == null))
		{
			return GetSetProgress(set, player.GetMagicEquipment());
		}
		return CreateProgress(set);
	}

	public static LegendarySetProgress GetSetProgress(LegendarySetInfo set, IEnumerable<ItemDrop.ItemData> equippedMagic)
	{
		LegendarySetProgress legendarySetProgress = CreateProgress(set);
		if (set == null || equippedMagic == null)
		{
			return legendarySetProgress;
		}
		int anonymous = 0;
		foreach (ItemDrop.ItemData item in equippedMagic)
		{
			if (item != null && item.IsMagic(out var magicItem) && magicItem.SetID == set.ID)
			{
				AddPiece(legendarySetProgress, magicItem, ref anonymous);
			}
		}
		Finish(legendarySetProgress);
		return legendarySetProgress;
	}

	public static List<LegendarySetProgress> GetEquippedSetProgress(Player player)
	{
		if (!(player == null))
		{
			return CollectSetProgress(player.GetMagicEquipment());
		}
		return new List<LegendarySetProgress>();
	}

	public static List<LegendarySetProgress> GetVisibleSetProgress(Player player)
	{
		if (player == null)
		{
			return new List<LegendarySetProgress>();
		}
		List<ItemDrop.ItemData> magicEquipment = player.GetMagicEquipment();
		magicEquipment.Add(((Humanoid)player).m_hiddenLeftItem);
		magicEquipment.Add(((Humanoid)player).m_hiddenRightItem);
		return CollectSetProgress(magicEquipment);
	}

	private static List<LegendarySetProgress> CollectSetProgress(IEnumerable<ItemDrop.ItemData> items)
	{
		List<LegendarySetProgress> list = new List<LegendarySetProgress>();
		Dictionary<string, LegendarySetProgress> dictionary = null;
		int anonymous = 0;
		foreach (ItemDrop.ItemData item in items)
		{
			if (item == null || !item.IsMagic(out var magicItem) || string.IsNullOrEmpty(magicItem.SetID))
			{
				continue;
			}
			if (dictionary == null)
			{
				dictionary = new Dictionary<string, LegendarySetProgress>();
			}
			if (!dictionary.TryGetValue(magicItem.SetID, out var value))
			{
				if (!UniqueLegendaryHelper.TryGetLegendarySetInfo(magicItem.SetID, out var legendarySetInfo))
				{
					continue;
				}
				value = CreateProgress(legendarySetInfo);
				dictionary.Add(magicItem.SetID, value);
				list.Add(value);
			}
			AddPiece(value, magicItem, ref anonymous);
		}
		foreach (LegendarySetProgress item2 in list)
		{
			Finish(item2);
		}
		return list;
	}

	private static LegendarySetProgress CreateProgress(LegendarySetInfo set)
	{
		return new LegendarySetProgress
		{
			Set = set,
			FullCount = UniqueLegendaryHelper.GetFullSetCount(set)
		};
	}

	private static void AddPiece(LegendarySetProgress progress, MagicItem magicItem, ref int anonymous)
	{
		string key = (string.IsNullOrEmpty(magicItem.LegendaryID) ? $"<unnamed {anonymous++}>" : magicItem.LegendaryID);
		if (!progress.EquippedPieces.TryGetValue(key, out var value) || magicItem.Rarity > value)
		{
			progress.EquippedPieces[key] = magicItem.Rarity;
		}
	}

	private static void Finish(LegendarySetProgress progress)
	{
		progress.PieceRarities.Clear();
		progress.PieceRarities.AddRange(progress.EquippedPieces.Values);
		progress.PieceRarities.Sort((ItemRarity a, ItemRarity b) => b.CompareTo(a));
	}
}
