// Adapted from Goldenrevolver’s Quick Stack Store Sort Trash Restock 1.4.16 (Copyright © Goldenrevolver 2022).
using BepInEx.Configuration;
using HarmonyLib;

namespace AllInOne.Storage;

[HarmonyPatch(typeof(FejdStartup))]
internal class FejdStartupPatch
{
	[HarmonyPatch("Awake")]
	[HarmonyPostfix]
	private static void FejdStartupAwakePatch()
	{
		StorageSettings.ConfigTemplate_SettingChanged(null, null);
	}
}

internal class LocalizationConfig
{
	public static ConfigEntry<string> RestockLabelCharacter;
	public static ConfigEntry<string> QuickStackLabelCharacter;
	public static ConfigEntry<string> SortLabelCharacter;
	public static ConfigEntry<string> QuickStackResultMessageNothing;
	public static ConfigEntry<string> QuickStackResultMessageNone;
	public static ConfigEntry<string> QuickStackResultMessageOne;
	public static ConfigEntry<string> QuickStackResultMessageMore;
	public static ConfigEntry<string> RestockResultMessageNothing;
	public static ConfigEntry<string> RestockResultMessageNone;
	public static ConfigEntry<string> RestockResultMessagePartial;
	public static ConfigEntry<string> RestockResultMessageFull;
	public static ConfigEntry<string> QuickStackLabel;
	public static ConfigEntry<string> StoreAllLabel;
	public static ConfigEntry<string> SortLabel;
	public static ConfigEntry<string> RestockLabel;
	public static ConfigEntry<string> TrashLabel;
	public static ConfigEntry<string> TakeAllLabel;
	public static ConfigEntry<string> SortByInternalNameLabel;
	public static ConfigEntry<string> SortByTranslatedNameLabel;
	public static ConfigEntry<string> SortByValueLabel;
	public static ConfigEntry<string> SortByWeightLabel;
	public static ConfigEntry<string> SortByTypeLabel;
	public static ConfigEntry<string> TrashConfirmationOkayButton;
	public static ConfigEntry<string> QuickTrashConfirmation;
	public static ConfigEntry<string> CantTrashFavoritedItemWarning;
	public static ConfigEntry<string> CantTrashFlagFavoritedItemWarning;
	public static ConfigEntry<string> CantTrashHotkeyBarItemWarning;
	public static ConfigEntry<string> CantFavoriteTrashFlaggedItemWarning;
	public static ConfigEntry<string> FavoritedItemTooltip;
	public static ConfigEntry<string> TrashFlaggedItemTooltip;

	public const string takeAllKey = "inventory_takeall";

	internal static string GetRelevantTranslation(ConfigEntry<string> config, string configName)
	{
		return !string.IsNullOrWhiteSpace(config?.Value) ? config.Value : Loc.T("token.quickstackstore_" + configName.ToLowerInvariant());
	}
}
