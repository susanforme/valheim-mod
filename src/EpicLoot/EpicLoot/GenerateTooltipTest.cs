using System.IO;
using BepInEx;
using Newtonsoft.Json;

namespace EpicLoot;

internal class GenerateTooltipTest
{
	public static string GenerateInventoryTooltips(bool magicTooltipDisable, bool details)
	{
		if (Player.m_localPlayer == null)
		{
			return null;
		}
		Inventory inventory = Player.m_localPlayer.GetInventory();
		if (inventory == null)
		{
			return null;
		}
		string tooltipDirectoryPath = GetTooltipDirectoryPath((magicTooltipDisable ? "vanilla" : "magic") + (details ? "_details" : ""));
		MagicItem.ForceEffectDetails = details;
		try
		{
			foreach (ItemDrop.ItemData allItem in inventory.GetAllItems())
			{
				ItemTooltip.Disabled = magicTooltipDisable;
				string tooltip = allItem.GetTooltip();
				ItemTooltip.Disabled = false;
				string text = Path.Combine(tooltipDirectoryPath, GetFileName(allItem));
				File.WriteAllText(text + ".txt", tooltip);
				if (!magicTooltipDisable)
				{
					File.WriteAllText(text + ".inventory.txt", ItemTooltip.GetInventoryText(allItem, out var _));
					ItemTooltipData data = ItemTooltip.GetData(allItem, allItem.m_quality, details);
					File.WriteAllText(text + ".json", JsonConvert.SerializeObject(data, Formatting.Indented, ItemTooltip.JsonSettings));
				}
			}
			return tooltipDirectoryPath;
		}
		finally
		{
			ItemTooltip.Disabled = false;
			MagicItem.ForceEffectDetails = false;
		}
	}

	private static string GetFileName(ItemDrop.ItemData item)
	{
		string text = item.m_shared.m_name;
		char[] invalidFileNameChars = Path.GetInvalidFileNameChars();
		foreach (char oldChar in invalidFileNameChars)
		{
			text = text.Replace(oldChar, '_');
		}
		return $"{item.m_gridPos.y}_{item.m_gridPos.x}_{text}";
	}

	private static string GetTooltipDirectoryPath(string mode)
	{
		return Directory.CreateDirectory(Path.Combine(Paths.ConfigPath, "EpicLoot", "TooltipTest", mode)).FullName;
	}
}
