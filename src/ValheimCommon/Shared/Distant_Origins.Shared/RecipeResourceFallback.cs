using System.Collections.Generic;
using BepInEx.Bootstrap;
using UnityEngine;

namespace Distant_Origins.Shared;

internal static class RecipeResourceFallback
{
	private readonly struct Fallback
	{
		internal readonly string ItemName;
		internal readonly float Ratio;
		internal readonly string OwnerGuid;
		internal Fallback(string itemName, float ratio, string ownerGuid)
		{
			ItemName = itemName;
			Ratio = ratio;
			OwnerGuid = ownerGuid;
		}
	}

	private static readonly Dictionary<string, Fallback> Fallbacks = new Dictionary<string, Fallback>
	{
		["CoarseThread_DO"] = new Fallback("LeatherScraps", 2f, "Dreanegade.Hunter_Legacy"),
		["FittingsBronze_DO"] = new Fallback("Bronze", 5f, "Dreanegade.Warrior_Glory"),
		["FittingsIron_DO"] = new Fallback("Iron", 5f, "Dreanegade.Warrior_Glory"),
		["FittingsSilver_DO"] = new Fallback("Silver", 5f, "Dreanegade.Warrior_Glory"),
		["FittingsBlackmetal_DO"] = new Fallback("BlackMetal", 5f, "Dreanegade.Warrior_Glory"),
		["FittingsFlametal_DO"] = new Fallback("FlametalNew", 5f, "Dreanegade.Warrior_Glory"),
		["GemstoneCelestine_DO"] = new Fallback("GemstoneGreen", 1f, "Dreanegade.Hunter_Legacy"),
		["GemstoneCryolite_DO"] = new Fallback("GemstoneBlue", 1f, "Dreanegade.Hunter_Legacy"),
		["LeatherResined_DO"] = new Fallback("DeerHide", 2f, "Dreanegade.Hunter_Legacy"),
		["LeatherGreased_DO"] = new Fallback("TrollHide", 2f, "Dreanegade.Hunter_Legacy"),
		["LeatherFrosted_DO"] = new Fallback("WolfPelt", 2f, "Dreanegade.Hunter_Legacy"),
		["LeatherTarred_DO"] = new Fallback("LoxPelt", 2f, "Dreanegade.Hunter_Legacy"),
		["LeatherSapped_DO"] = new Fallback("ScaleHide", 2f, "Dreanegade.Hunter_Legacy"),
		["LeatherCharred_DO"] = new Fallback("AskHide", 1f, "Dreanegade.Hunter_Legacy"),
		["WoodResined_DO"] = new Fallback("Wood", 1f, "Dreanegade.Artisan_Mastery"),
		["WoodTarred_DO"] = new Fallback("FineWood", 1f, "Dreanegade.Artisan_Mastery"),
		["DimEitr_DO"] = new Fallback("GreydwarfEye", 1f / 3f, "Dreanegade.Magic_Supremacy")
	};
	internal static (string itemName, int amount) Resolve(string itemName, int amount, bool useCustomResources)
	{
		if (!Fallbacks.TryGetValue(itemName, out var value))
		{
			return (itemName: itemName, amount: amount);
		}
		if (useCustomResources && Chainloader.PluginInfos.ContainsKey(value.OwnerGuid))
		{
			return (itemName: itemName, amount: amount);
		}
		int item = Mathf.CeilToInt((float)amount / value.Ratio);
		return (itemName: value.ItemName, amount: item);
	}
}
