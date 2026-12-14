using VNEI.Logic;

namespace VNEI.UI;

public static class StationOrder
{
	public static int ByType(Item item)
	{
		if (item == Plugin.Instance.allStations)
		{
			return 10;
		}
		if (item == Plugin.Instance.noStation)
		{
			return 15;
		}
		if (item == Plugin.Instance.handStation)
		{
			return 20;
		}
		if (!item.prefab)
		{
			return 100;
		}
		if ((bool)item.prefab.GetComponent<CraftingStation>())
		{
			return 30;
		}
		if (item.prefab.TryGetComponent<ItemDrop>(out var component) && (bool)component.m_itemData.m_shared.m_buildPieces)
		{
			return 40;
		}
		if ((bool)item.prefab.GetComponent<Smelter>())
		{
			return 50;
		}
		if ((bool)item.prefab.GetComponent<CookingStation>())
		{
			return 60;
		}
		if ((bool)item.prefab.GetComponent<Fermenter>())
		{
			return 70;
		}
		if ((bool)item.prefab.GetComponent<Incinerator>())
		{
			return 80;
		}
		return 100;
	}

	public static int ByName(Item item)
	{
		if (!item.prefab)
		{
			return 100 + item.preLocalizeName.Length;
		}
		return item.prefab.name switch
		{
			"piece_workbench" => 10,
			"forge" => 20,
			"piece_stonecutter" => 30,
			"piece_cauldron" => 40,
			"piece_artisanstation" => 50,
			"blackforge" => 60,
			"piece_magetable" => 70,
			_ => item.prefab.name switch
			{
				"Hammer" => 10,
				"Hoe" => 20,
				"Cultivator" => 30,
				_ => 100 + item.prefab.name.Length,
			},
		};
	}
}
