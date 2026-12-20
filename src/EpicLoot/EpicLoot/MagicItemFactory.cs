using System.Collections.Generic;
using System.Linq;
using EpicLoot.GatedItemType;
using EpicLoot.LegendarySystem;
using UnityEngine;

namespace EpicLoot;

internal static class MagicItemFactory
{
	internal static ItemDrop.ItemData Create(MagicItemRequest request, out string error)
	{
		error = null;
		if (request == null)
		{
			error = "no request";
			return null;
		}
		if (request.Rarity < 0 || request.Rarity >= Rarities.Count)
		{
			error = $"no rarity {request.Rarity} (0 to {Rarities.Count - 1})";
			return null;
		}
		ItemRarity rarity = (ItemRarity)request.Rarity;
		if (ObjectDB.instance == null)
		{
			error = "ObjectDB is not ready yet";
			return null;
		}
		string text = (request.Runestone ? $"EtchedRunestone{rarity}" : request.Prefab);
		GameObject gameObject = (string.IsNullOrEmpty(text) ? null : ObjectDB.instance.GetItemPrefab(text));
		ItemDrop.ItemData item = ((gameObject != null) ? LootRoller.CreateLootItemData(gameObject) : null);
		if (item == null)
		{
			error = (string.IsNullOrEmpty(text) ? "no Prefab named" : ("no item prefab named '" + text + "'"));
			return null;
		}
		MagicItem magicItem = new MagicItem
		{
			Rarity = rarity,
			LegendaryID = (string.IsNullOrEmpty(request.LegendaryID) ? null : request.LegendaryID),
			SetID = (string.IsNullOrEmpty(request.SetID) ? null : request.SetID)
		};
		string text2 = (request.Runestone ? null : ResolveUniqueAndSet(item, magicItem));
		foreach (RequestedEffect item2 in request.Effects ?? new List<RequestedEffect>())
		{
			if (string.IsNullOrEmpty(item2?.EffectType))
			{
				error = "an effect has no EffectType";
				return null;
			}
			float num;
			if (item2.EffectValue.HasValue)
			{
				num = item2.EffectValue.Value;
				if (float.IsNaN(num) || float.IsInfinity(num))
				{
					error = item2.EffectType + " has no finite value";
					return null;
				}
			}
			else
			{
				num = RollValue(item2.EffectType, rarity, request.Runestone ? null : magicItem.LegendaryID);
			}
			magicItem.Effects.Add(new MagicItemEffect(item2.EffectType, num));
		}
		if (request.Runestone)
		{
			magicItem.SocketCount = 0;
		}
		else if (request.SocketCount.HasValue)
		{
			magicItem.SocketCount = Mathf.Clamp(request.SocketCount.Value, 0, 6);
		}
		else
		{
			magicItem.SocketCount = (GatedItemTypeHelper.IsSocketable(item) ? LootRoller.RollSocketCountPerRarity(rarity) : 0);
		}
		if (!string.IsNullOrEmpty(request.DisplayName))
		{
			magicItem.DisplayName = request.DisplayName;
		}
		else if (!request.Runestone)
		{
			magicItem.DisplayName = text2 ?? MagicItemNames.GetNameForItem(item, magicItem);
		}
		API.WithChangeReason("Create", () =>
		{
			item.SaveMagicItem(magicItem);
		});
		return item;
	}

	private static string ResolveUniqueAndSet(ItemDrop.ItemData item, MagicItem magicItem)
	{
		if (!string.IsNullOrEmpty(magicItem.LegendaryID))
		{
			if (!UniqueLegendaryHelper.TryGetLegendaryInfo(magicItem.LegendaryID, out var legendaryInfo))
			{
				return null;
			}
			if (magicItem.SetID == null)
			{
				magicItem.SetID = UniqueLegendaryHelper.GetSetForLegendaryItem(legendaryInfo);
			}
			return legendaryInfo.Name;
		}
		if (string.IsNullOrEmpty(magicItem.SetID) || !UniqueLegendaryHelper.TryGetLegendarySetInfo(magicItem.SetID, out var legendarySetInfo))
		{
			return null;
		}
		if (!UniqueLegendaryHelper.TryGetSetPieceForItem(legendarySetInfo, item, magicItem.Rarity, null, out var piece))
		{
			piece = UniqueLegendaryHelper.GetDefinedSetPieces(legendarySetInfo).FirstOrDefault();
		}
		if (piece == null)
		{
			return null;
		}
		magicItem.LegendaryID = piece.ID;
		return piece.Name;
	}

	private static float RollValue(string effectType, ItemRarity rarity, string legendaryID)
	{
		if (!MagicItemEffectDefinitions.TryGet(effectType, out var effectDef))
		{
			return 1f;
		}
		return LootRoller.RollEffect(effectDef, rarity, MagicItemEffectDefinitions.GetRollRange(effectDef, rarity, legendaryID)).EffectValue;
	}
}
