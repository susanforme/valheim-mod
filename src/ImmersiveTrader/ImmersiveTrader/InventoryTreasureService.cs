using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

public static class InventoryTreasureService
{
	public sealed record CarriedTreasure(ItemDrop.ItemData Item, string TreasureId, string SourceTraderId, int SourceBiomeTier, string ShipmentId);

	public static IReadOnlyList<CarriedTreasure> GetCarried(Player player)
	{
		List<CarriedTreasure> list = new List<CarriedTreasure>();
		foreach (ItemDrop.ItemData allItem in player.GetInventory().GetAllItems())
		{
			if (TryGetTreasureId(allItem, out string treasureId) && TreasureMetadata.TryRead(allItem, out string sourceTraderId, out int sourceBiomeTier))
			{
				list.Add(new CarriedTreasure(allItem, treasureId, sourceTraderId, sourceBiomeTier, TreasureMetadata.GetShipmentId(allItem)));
			}
		}
		return list;
	}

	public static int Count(Player player)
	{
		return GetCarried(player).Count;
	}

	public static bool TryGetTreasureId(ItemDrop.ItemData item, out string treasureId)
	{
		treasureId = string.Empty;
		string text = ((item.m_dropPrefab != null) ? item.m_dropPrefab.name : string.Empty);
		if (!text.StartsWith("ImmersiveTrader_"))
		{
			return false;
		}
		string candidate = text.Substring("ImmersiveTrader_".Length).Replace("(Clone)", string.Empty);
		bool flag = TreasureRegistry.Treasures.Any((TreasureDefinition x) => x.Id == candidate);
		if (flag)
		{
			treasureId = candidate;
		}
		return flag;
	}
}
