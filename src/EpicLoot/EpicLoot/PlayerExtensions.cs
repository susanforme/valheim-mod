using System.Collections.Generic;
using System.Linq;
using EpicLoot.LegendarySystem;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot;

public static class PlayerExtensions
{
	public static string SuppressedEffectType;

	public static List<ItemDrop.ItemData> GetMagicEquipment(this Player player)
	{
		List<ItemDrop.ItemData> list = (from x in player.GetInventory().GetEquippedItems()
			where x.IsMagic()
			select x).ToList();
		API.AppendProviderEquipment(player, list);
		return list;
	}

	public static List<MagicItemEffect> GetAllActiveMagicEffects(this Player player, string effectType = null)
	{
		if (effectType != null && effectType == SuppressedEffectType)
		{
			return new List<MagicItemEffect>();
		}
		IEnumerable<MagicItemEffect> first = player.GetMagicEquipment().SelectMany((ItemDrop.ItemData x) => x.GetMagicItem().GetEffects(effectType, includeSocketed: true));
		List<MagicItemEffect> allActiveSetMagicEffects = player.GetAllActiveSetMagicEffects(effectType);
		return first.Concat(allActiveSetMagicEffects).ToList();
	}

	public static List<MagicItemEffect> GetAllActiveSetMagicEffects(this Player player, string effectType = null)
	{
		List<MagicItemEffect> list = new List<MagicItemEffect>();
		foreach (LegendarySetProgress item in SetBonusEvaluator.GetEquippedSetProgress(player))
		{
			foreach (SetBonusInfo setBonuse in item.Set.SetBonuses)
			{
				if (setBonuse.Effect != null && (effectType == null || !(setBonuse.Effect.Type != effectType)))
				{
					ItemRarity? tier = item.GetTier(setBonuse);
					if (tier.HasValue)
					{
						list.Add(new MagicItemEffect(setBonuse.Effect.Type, SetBonusEvaluator.GetBonusValue(setBonuse, tier.Value)));
					}
				}
			}
		}
		return list;
	}

	public static float GetTotalActiveMagicEffectValue(this Player player, string effectType, float scale = 1f, ItemDrop.ItemData ignoreThisItem = null)
	{
		if (effectType == SuppressedEffectType)
		{
			return 0f;
		}
		float num = scale * GetCachedTotal(player, effectType).GetValueOrDefault();
		if (ignoreThisItem != null && player.IsItemEquiped(ignoreThisItem) && ignoreThisItem.IsMagic(out var magicItem))
		{
			num -= magicItem.GetTotalEffectValue(effectType, scale);
		}
		else if (ignoreThisItem == null)
		{
			num += MagicEffectsHelper.GetFiringWeaponAdjustment(player, effectType, scale);
		}
		return num;
	}

	public static bool HasActiveMagicEffect(this Player player, string effectType, out float effectValue, float scale = 1f, ItemDrop.ItemData ignoreThisItem = null)
	{
		effectValue = player.GetTotalActiveMagicEffectValue(effectType, scale, ignoreThisItem);
		return effectValue != 0f;
	}

	public static bool HasActiveMagicEffect(this Player player, string effectType)
	{
		if (player == null || effectType == SuppressedEffectType)
		{
			return false;
		}
		return GetCachedTotal(player, effectType).HasValue;
	}

	private static float? GetCachedTotal(Player player, string effectType)
	{
		if (!EquipmentEffectCache.TryGetValue(player, effectType, out var value))
		{
			List<MagicItemEffect> allActiveMagicEffects = player.GetAllActiveMagicEffects(effectType);
			value = ((allActiveMagicEffects.Count > 0) ? new float?(allActiveMagicEffects.Select((MagicItemEffect x) => x.EffectValue).Sum()) : ((float?)null));
			EquipmentEffectCache.Store(player, effectType, value);
		}
		return value;
	}

	public static List<ItemDrop.ItemData> GetEquippedSetPieces(this Player player, string setName)
	{
		return (from x in player.GetInventory().GetEquippedItems()
			where x.IsPartOfSet(setName)
			select x).ToList();
	}

	public static bool HasEquipmentOfType(this Player player, ItemDrop.ItemData.ItemType type)
	{
		return player.GetMagicEquipment().Exists((ItemDrop.ItemData x) => x != null && x.m_shared.m_itemType == type);
	}

	public static ItemDrop.ItemData GetEquipmentOfType(this Player player, ItemDrop.ItemData.ItemType type)
	{
		return player.GetMagicEquipment().FirstOrDefault((ItemDrop.ItemData x) => x != null && x.m_shared.m_itemType == type);
	}

	public static Player GetPlayerWithEquippedItem(ItemDrop.ItemData itemData)
	{
		List<Player> s_players = Player.s_players;
		for (int i = 0; i < s_players.Count; i++)
		{
			if (s_players[i].IsItemEquiped(itemData))
			{
				return s_players[i];
			}
		}
		return null;
	}
}
