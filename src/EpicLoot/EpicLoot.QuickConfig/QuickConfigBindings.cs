using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using BepInEx.Configuration;
using Common;
using EpicLoot.Adventure;
using EpicLoot.Biomes;
using EpicLoot.Config;
using EpicLoot.GatedItemType;
using EpicLoot.ShardStones;
using EpicLoot_UnityLib;
using Jotunn.Managers;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace EpicLoot.QuickConfig;

internal static class QuickConfigBindings
{
	internal const string PresetActionPrefix = "action:preset:";

	internal const string DiscordUrl = "https://discord.gg/ZNhYeavv3C";

	internal const string PatchNotesUrl = "https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/changelog/";

	private static readonly Dictionary<string, Binding> bindings = new Dictionary<string, Binding>(StringComparer.Ordinal);

	private static readonly List<ConfigSlot> slots = new List<ConfigSlot>();

	private static bool built;

	internal const int MinEffectCount = 1;

	internal const string EffectConfigsKey = "json:magiceffects:EffectConfigs";

	private static List<string> hotkeyNames;

	internal static IEnumerable<Binding> All
	{
		get
		{
			Ensure();
			return bindings.Values;
		}
	}

	internal static IReadOnlyList<ConfigSlot> Slots
	{
		get
		{
			Ensure();
			return slots;
		}
	}

	internal static Binding Get(string key)
	{
		Ensure();
		if (string.IsNullOrEmpty(key) || !bindings.TryGetValue(key, out var value))
		{
			return null;
		}
		return value;
	}

	internal static bool IsHost()
	{
		if (!(ZNet.instance == null))
		{
			return ZNet.instance.IsServer();
		}
		return true;
	}

	internal static bool IsRemoteAdmin()
	{
		if (ZNet.instance != null && !ZNet.instance.IsServer() && SynchronizationManager.Instance != null)
		{
			return SynchronizationManager.Instance.PlayerIsAdmin;
		}
		return false;
	}

	internal static bool CanEditFiles()
	{
		if (!IsHost())
		{
			return IsRemoteAdmin();
		}
		return true;
	}

	private static void Ensure()
	{
		if (!built && ELConfig.cfg != null && ELConfig.GlobalDropRateModifier != null)
		{
			built = true;
			try
			{
				Build();
			}
			catch (Exception arg)
			{
				EpicLoot.LogErrorForce($"Quick Configure could not build its binding registry: {arg}");
			}
			AuditTooltips();
		}
	}

	private static void AuditTooltips()
	{
		List<string> list = new List<string>();
		foreach (Binding value in bindings.Values)
		{
			if (string.IsNullOrWhiteSpace(value.TooltipText()))
			{
				list.Add(value.Key);
			}
		}
		if (list.Count > 0)
		{
			EpicLoot.LogWarning(string.Format("Quick Configure: {0} binding(s) have no tooltip: {1}", list.Count, string.Join(", ", list)));
		}
		else
		{
			EpicLoot.Log($"Quick Configure: {bindings.Count} bindings registered, every one with a tooltip.");
		}
	}

	private static void Build()
	{
		UrlAction("action:url:discord", "$mod_epicloot_cfg_welcome_discord", "https://discord.gg/ZNhYeavv3C", "Opens the Epic Loot Discord in your browser.");
		UrlAction("action:url:patchnotes", "$mod_epicloot_cfg_welcome_patchnotes", "https://thunderstore.io/c/valheim/p/RandyKnapp/EpicLoot/changelog/", "Opens the Thunderstore changelog in your browser.");
		string[] names = BalancePreset.Names;
		foreach (string text in names)
		{
			string name = text;
			Add(new Binding
			{
				Key = "action:preset:" + name,
				DisplayName = "$mod_epicloot_cfg_preset_" + name,
				Kind = BindingKind.Action,
				Scope = BindingScope.Action,
				EditsFiles = true,
				VisibleWhen = (StagedConfig _) => CanEditFiles(),
				Tooltip = () => QuickConfigTooltip.Text("Balance preset: " + name, "Sets the Balance Template and the four drop weights to this preset. On Save, magiceffects.json, shardstones.json and legendaries.json are rewritten from the preset's template and the Effect Tuning page is reset to them."),
				Act = (StagedConfig staged) => BalancePreset.ApplyToStaged(staged, name)
			});
		}
		Readout("readout:template", (StagedConfig staged) => "Current template: " + staged.Get("BalanceConfigurationType", "balanced"), "Balance Template", "The overhaul variant of magiceffects.json, shardstones.json and legendaries.json in use (balanced, minimal or legendary). Pick a preset above to change it; the files are rewritten from that template on Save.");
		TextChoice("BalanceConfigurationType", ELConfig.BalanceConfigurationType, "Balance Template", BindingScope.Server, () => BalancePreset.Names, BalancePreset.Normalize, (StagedConfig _) => !CanEditFiles());
		FloatSlider("GlobalDropRateModifier", ELConfig.GlobalDropRateModifier, "Global Drop Rate Modifier", BindingScope.Server, 0f, 4f, 0.05f);
		EnumChoice("_gatedItemTypeModeConfig", ELConfig._gatedItemTypeModeConfig, "Item Drop Limits", BindingScope.Server);
		FloatSlider("SetItemDropChance", ELConfig.SetItemDropChance, "Set Item Drop Chance", BindingScope.Server, 0f, 1f, 0.01f);
		FloatSlider("UniqueItemDropChance", ELConfig.UniqueItemDropChance, "Unique Item Drop Chance", BindingScope.Server, 0f, 1f, 0.01f);
		Readout("readout:setuniquemix", SetUniqueMixReadout, "Set and unique mix", "How the two chances above split items that can roll as either. The set roll comes first, so the unique chance only applies to what is left. An item no set piece fits rolls only the unique chance, and each unique's own Rarities in legendaries.json still limit where it can roll.");
		Toggle("HealthCriticalEffectsEnabled", ELConfig.HealthCriticalEffectsEnabled, "Health Critical Enchantments", BindingScope.Server);
		FloatSlider("ItemDropRatio", ELConfig.ItemDropRatio, "Item Drop Weight", BindingScope.Server, 0f, 1f, 0.01f, null, null, () => DropWeightTooltip(ELConfig.ItemDropRatio, "Item Drop Weight"));
		FloatSlider("ShardStoneDropRatio", ELConfig.ShardStoneDropRatio, "Shard Stone Drop Weight", BindingScope.Server, 0f, 1f, 0.01f, null, null, () => DropWeightTooltip(ELConfig.ShardStoneDropRatio, "Shard Stone Drop Weight"));
		FloatSlider("ItemsUnidentifiedDropRatio", ELConfig.ItemsUnidentifiedDropRatio, "Unidentified Drop Weight", BindingScope.Server, 0f, 1f, 0.01f, null, null, () => DropWeightTooltip(ELConfig.ItemsUnidentifiedDropRatio, "Unidentified Drop Weight"));
		FloatSlider("MaterialsDropRatio", ELConfig.MaterialsDropRatio, "Materials Drop Weight", BindingScope.Server, 0f, 1f, 0.01f, null, null, () => DropWeightTooltip(ELConfig.MaterialsDropRatio, "Materials Drop Weight"));
		Readout("readout:dropmix", DropMixReadout, "Drop mix", "How the four weights above split each loot drop. They are relative weights, so only their proportions matter; this line shows the resulting share of each category.");
		RarityCounts();
		AdvancedPagesAction("action:advanced:show", "$mod_epicloot_cfg_show_advanced", show: true, "Adds the rest of the pages after this one: loot drops, shardstones and runes, the enchanting table, the merchant and bounties, interface, item colors, rarity, effect tuning and advanced. Remembered the next time the panel opens.");
		AdvancedPagesAction("action:advanced:hide", "$mod_epicloot_cfg_hide_advanced", show: false, "Goes back to this page only. Edits already made on the other pages are kept, and Save still writes them. Remembered the next time the panel opens.");
		Toggle("_adventureModeEnabled", ELConfig._adventureModeEnabled, "Adventure Mode Enabled", BindingScope.Server);
		Toggle("EnchantingTableUpgradesActive", ELConfig.EnchantingTableUpgradesActive, "Enchanting Table Upgrades Active", BindingScope.Server);
		Flags("EnchantingTableActivatedTabs", ELConfig.EnchantingTableActivatedTabs, "Table Features Active", BindingScope.Server);
		Toggle("AutoAddEquipment", ELConfig.AutoAddEquipment, "Auto Add Equipment", BindingScope.Server);
		Func<StagedConfig, bool> enabled = (StagedConfig staged) => staged.Get("AutoAddEquipment", fallback: true);
		Toggle("AutoRemoveEquipmentNotFound", ELConfig.AutoRemoveEquipmentNotFound, "Auto Remove Equipment Not Found", BindingScope.Server, null, enabled);
		Toggle("OnlyAddEquipmentWithRecipes", ELConfig.OnlyAddEquipmentWithRecipes, "Only Add Equipment With Recipes", BindingScope.Server, null, enabled);
		Toggle("AutoAddRemoveEquipmentFromVendor", ELConfig.AutoAddRemoveEquipmentFromVendor, "Auto Add/Remove Equipment From Vendor", BindingScope.Server, null, enabled);
		Toggle("AutoAddRemoveEquipmentFromLootLists", ELConfig.AutoAddRemoveEquipmentFromLootLists, "Auto Add/Remove Equipment From Loot Lists", BindingScope.Server, null, enabled);
		Toggle("AutoAddCreaturesToLootTables", ELConfig.AutoAddCreaturesToLootTables, "Auto Add Creatures To Loot Tables", BindingScope.Server);
		Toggle("TransferMagicItemToCrafts", ELConfig.TransferMagicItemToCrafts, "Transfer Enchants to Crafted Items", BindingScope.Server);
		BossDrop("_bossTrophyDropMode", ELConfig._bossTrophyDropMode, "Boss Trophy Drop Mode", "_bossTrophyDropPlayerRange", ELConfig._bossTrophyDropPlayerRange, "Boss Trophy Drop Player Range");
		BossDrop("_bossCryptKeyDropMode", ELConfig._bossCryptKeyDropMode, "Crypt Key Drop Mode", "_bossCryptKeyDropPlayerRange", ELConfig._bossCryptKeyDropPlayerRange, "Crypt Key Drop Player Range");
		BossDrop("_bossWishboneDropMode", ELConfig._bossWishboneDropMode, "Wishbone Drop Mode", "_bossWishboneDropPlayerRange", ELConfig._bossWishboneDropPlayerRange, "Wishbone Drop Player Range");
		BossExtraDrop("ModerDropMode", ELConfig.ModerDropMode, "ModerDropPlayerRange", ELConfig.ModerDropPlayerRange, "Moder");
		BossExtraDrop("YagluthDropMode", ELConfig.YagluthDropMode, "YagluthDropPlayerRange", ELConfig.YagluthDropPlayerRange, "Yagluth");
		BossExtraDrop("QueenDropMode", ELConfig.QueenDropMode, "QueenDropPlayerRange", ELConfig.QueenDropPlayerRange, "Queen");
		BossExtraDrop("FaderDropMode", ELConfig.FaderDropMode, "FaderDropPlayerRange", ELConfig.FaderDropPlayerRange, "Fader");
		BossExtraDrop("FrozenKingDropMode", ELConfig.FrozenKingDropMode, "FrozenKingDropPlayerRange", ELConfig.FrozenKingDropPlayerRange, "Frozen King");
		Toggle("EliteRunestoneDrops", ELConfig.EliteRunestoneDrops, "Elite Runestone Drops", BindingScope.Server);
		FloatSlider("EliteRunestoneDropChance", ELConfig.EliteRunestoneDropChance, "Elite Runestone Drop Chance", BindingScope.Server, 0f, 1f, 0.01f, null, (StagedConfig staged) => staged.Get("EliteRunestoneDrops", ELConfig.EliteRunestoneDrops.Value));
		Func<StagedConfig, bool> enabled2 = (StagedConfig staged) => staged.Get("AllowRuneSocketing", ELConfig.AllowRuneSocketing.Value);
		Toggle("AllowRuneSocketing", ELConfig.AllowRuneSocketing, "Allow Rune Socketing", BindingScope.Server);
		Toggle("AllowDuplicateSocketedEffects", ELConfig.AllowDuplicateSocketedEffects, "Allow Duplicate Socketed Effects", BindingScope.Server);
		Toggle("AllowShardstoneDuplicateItemEffect", ELConfig.AllowShardstoneDuplicateItemEffect, "Allow Shardstone On Matching Item Effect", BindingScope.Server);
		Toggle("AllowRunestoneDuplicateItemEffect", ELConfig.AllowRunestoneDuplicateItemEffect, "Allow Runestone On Matching Item Effect", BindingScope.Server, null, enabled2);
		EnumChoice("ShardSocketRemovalMode", ELConfig.ShardSocketRemovalMode, "Shard Removal Mode", BindingScope.Server);
		EnumChoice("RuneSocketRemovalMode", ELConfig.RuneSocketRemovalMode, "Rune Removal Mode", BindingScope.Server, enabled2);
		EnumChoice("ShardStackingMode", ELConfig.ShardStackingMode, "Shard Stack Mode", BindingScope.Server);
		FloatSlider("ShardStackDecayFactor", ELConfig.ShardStackDecayFactor, "Shard Stack Decay Factor", BindingScope.Server, 0f, 1f, 0.01f, (StagedConfig staged) => staged.Get("ShardStackingMode", ShardStackMode.Diminishing) == ShardStackMode.Diminishing);
		Toggle("RuneDiminishingReturns", ELConfig.RuneDiminishingReturns, "Rune Diminishing Returns", BindingScope.Server, null, enabled2);
		FloatSlider("RuneStackDecayFactor", ELConfig.RuneStackDecayFactor, "Rune Stack Decay Factor", BindingScope.Server, 0f, 1f, 0.01f, (StagedConfig staged) => staged.Get("RuneDiminishingReturns", ELConfig.RuneDiminishingReturns.Value), enabled2);
		EnumChoice("RuneExtractItemMode", ELConfig.RuneExtractItemMode, "Rune Extract Mode", BindingScope.Server);
		EnumChoice("RuneSetExtractItemMode", ELConfig.RuneSetExtractItemMode, "Set Rune Extract Mode", BindingScope.Server);
		Toggle("AllowGiftOnItemsWithSlots", ELConfig.AllowGiftOnItemsWithSlots, "Allow Brokkr Gift On Items With Slots", BindingScope.Server);
		IntSlider("LegendaryGiftSlotsAdded", ELConfig.LegendaryGiftSlotsAdded, "Legendary Gift Slots Added", BindingScope.Server, 1, 6);
		IntSlider("MythicGiftSlotsAdded", ELConfig.MythicGiftSlotsAdded, "Mythic Gift Slots Added", BindingScope.Server, 1, 6);
		IntSlider("AncientGiftSlotsAdded", ELConfig.AncientGiftSlotsAdded, "Ancient Gift Slots Added", BindingScope.Server, 1, 6);
		FloatSlider("LegendaryGiftSuccessChance", ELConfig.LegendaryGiftSuccessChance, "Legendary Gift Success Chance", BindingScope.Server, 0f, 100f, 1f);
		FloatSlider("MythicGiftSuccessChance", ELConfig.MythicGiftSuccessChance, "Mythic Gift Success Chance", BindingScope.Server, 0f, 100f, 1f);
		FloatSlider("AncientGiftSuccessChance", ELConfig.AncientGiftSuccessChance, "Ancient Gift Success Chance", BindingScope.Server, 0f, 100f, 1f);
		JsonFloat("json:shardstones:Global.Values.MovementPenaltyReference", "shardstones.json", "Movement Penalty Reference", 0f, 1f, 0.01f, () => ShardGlobal("MovementPenaltyReference"), (JObject root, float value) =>
		{
			JsonConfigEdits.SetPath(root, "Global.Values.MovementPenaltyReference", value);
		}, "The movement-speed penalty (0-1) that counts as 'full' for the shard effects that scale with how encumbered your gear makes you. Lower values reach full effect on lighter armour.");
		JsonFloat("json:shardstones:Global.Values.BloodBlockSelfDamagePercent", "shardstones.json", "Blood Block Self Damage %", 0f, 100f, 1f, () => ShardGlobal("BloodBlockSelfDamagePercent"), (JObject root, float value) =>
		{
			JsonConfigEdits.SetPath(root, "Global.Values.BloodBlockSelfDamagePercent", value);
		}, "Percent of the blocked damage the blood-block shard effects turn back on the wearer.");
		FloatSlider("TemperBaseChance", ELConfig.TemperBaseChance, "Temper Base Chance", BindingScope.Server, 0f, 1f, 0.01f);
		FloatSlider("TemperDecrement", ELConfig.TemperDecrement, "Temper Decrement Amount", BindingScope.Server, 0f, 1f, 0.01f);
		Toggle("TemperFailDowngrades", ELConfig.TemperFailDowngrades, "Temper Fail Downgrades Effect", BindingScope.Server);
		Toggle("TemperDestroysItem", ELConfig.TemperDestroysItem, "Temper Fail Destroys Item", BindingScope.Server);
		FloatSlider("TemperChanceToDestroy", ELConfig.TemperChanceToDestroy, "Temper Destroy Chance", BindingScope.Server, 0f, 1f, 0.01f, (StagedConfig staged) => staged.Get("TemperDestroysItem", fallback: false));
		Toggle("ShowEnchantSelectionChance", ELConfig.ShowEnchantSelectionChance, "Show Enchant Selection Chance", BindingScope.Server);
		Toggle("ShowEquippedAndHotbarItemsInSacrificeTab", ELConfig.ShowEquippedAndHotbarItemsInSacrificeTab, "Show Equipped & Hotbar Items In Sacrifice Tab", BindingScope.Client);
		Toggle("AutoDepositMaterials", ELConfig.AutoDepositMaterials, "Auto Deposit Materials", BindingScope.Client);
		EnchantingFeature[] array = (EnchantingFeature[])Enum.GetValues(typeof(EnchantingFeature));
		foreach (EnchantingFeature enchantingFeature in array)
		{
			EnchantingFeature f = enchantingFeature;
			string defaultKey = $"json:enchantingupgrades:DefaultFeatureLevels.{f}";
			string maxKey = MaxFeatureLevelKey(f);
			JsonInt(defaultKey, "enchantingupgrades.json", "$mod_epicloot_quick_default_" + f, -1, 12, () => FeatureLevel(EnchantingTableUpgrades.Config?.DefaultFeatureLevels, f), (JObject root, int value) =>
			{
				JsonConfigEdits.SetPath(root, $"DefaultFeatureLevels.{f}", value);
			}, "$mod_epicloot_quick_default_desc", (StagedConfig staged) => FeatureLevelError(staged, f, defaultKey, maxKey));
			JsonInt(maxKey, "enchantingupgrades.json", "$mod_epicloot_quick_max_" + f, -1, 12, () => FeatureLevel(EnchantingTableUpgrades.Config?.MaximumFeatureLevels, f), (JObject root, int value) =>
			{
				JsonConfigEdits.SetPath(root, $"MaximumFeatureLevels.{f}", value);
				JsonConfigEdits.EnsureUpgradeLevels(root, f, value + 1);
			}, "$mod_epicloot_quick_max_desc", (StagedConfig staged) => FeatureLevelError(staged, f, defaultKey, maxKey));
		}
		UpgradeCosts();
		IntSlider("_andvaranautRange", ELConfig._andvaranautRange, "Andvaranaut Range", BindingScope.Server, 5, 100);
		Toggle("RemovePurchasedGambles", ELConfig.RemovePurchasedGambles, "Remove Purchased Gambles", BindingScope.Server);
		JsonInt("json:adventuredata:SecretStash.RefreshInterval", "adventuredata.json", "Secret Stash Refresh (days)", 1, 30, () => AdventureDataManager.Config?.SecretStash?.RefreshInterval, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "SecretStash.RefreshInterval", value);
		}, "In-game days between refreshes of Haldor's secret stash.");
		JsonInt("json:adventuredata:Gamble.RefreshInterval", "adventuredata.json", "Gamble Refresh (days)", 1, 30, () => AdventureDataManager.Config?.Gamble?.RefreshInterval, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Gamble.RefreshInterval", value);
		}, "In-game days between refreshes of the gamble list.");
		JsonInt("json:adventuredata:Gamble.GamblesCount", "adventuredata.json", "Gambles Offered", 0, 12, () => AdventureDataManager.Config?.Gamble?.GamblesCount, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Gamble.GamblesCount", value);
		}, "How many coin gambles the merchant offers per refresh.");
		JsonInt("json:adventuredata:Gamble.ForestTokenGamblesCount", "adventuredata.json", "Forest Token Gambles", 0, 6, () => AdventureDataManager.Config?.Gamble?.ForestTokenGamblesCount, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Gamble.ForestTokenGamblesCount", value);
		}, "How many gambles paid in Forest Tokens the merchant offers per refresh.");
		JsonInt("json:adventuredata:Gamble.IronBountyGamblesCount", "adventuredata.json", "Iron Token Gambles", 0, 6, () => AdventureDataManager.Config?.Gamble?.IronBountyGamblesCount, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Gamble.IronBountyGamblesCount", value);
		}, "How many gambles paid in Iron Bounty Tokens the merchant offers per refresh.");
		JsonInt("json:adventuredata:Gamble.GoldBountyGamblesCount", "adventuredata.json", "Gold Token Gambles", 0, 6, () => AdventureDataManager.Config?.Gamble?.GoldBountyGamblesCount, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Gamble.GoldBountyGamblesCount", value);
		}, "How many gambles paid in Gold Bounty Tokens the merchant offers per refresh.");
		JsonInt("json:adventuredata:TreasureMap.RefreshInterval", "adventuredata.json", "Treasure Map Refresh (days)", 1, 30, () => AdventureDataManager.Config?.TreasureMap?.RefreshInterval, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "TreasureMap.RefreshInterval", value);
		}, "In-game days between refreshes of the treasure maps on offer.");
		JsonFloat("json:adventuredata:TreasureMap.MinimapAreaRadius", "adventuredata.json", "Map Circle Radius", 25f, 500f, 5f, () => AdventureDataManager.Config?.TreasureMap?.MinimapAreaRadius, (JObject root, float value) =>
		{
			JsonConfigEdits.SetPath(root, "TreasureMap.MinimapAreaRadius", value);
		}, "Radius of the search circle a treasure map (and a bounty) draws on the map, in metres.");
		JsonBool("json:adventuredata:TreasureMap.ScaleRadiiToWorldSize", "adventuredata.json", "Scale Radii To World Size", () => AdventureDataManager.Config?.TreasureMap?.ScaleRadiiToWorldSize, (JObject root, bool value) =>
		{
			JsonConfigEdits.SetPath(root, "TreasureMap.ScaleRadiiToWorldSize", value);
		}, "Scale every biome's treasure-map radius band by the real world radius / 10000, so the shipped bands keep their meaning on a resized world. Turn off if the bands were retuned by hand.", new TreasureMapConfig().ScaleRadiiToWorldSize);
		BiomeCosts();
		EnumChoice("BossBountyMode", ELConfig.BossBountyMode, "Gated Bounty Mode", BindingScope.Server);
		Toggle("EnableLimitedBountiesInProgress", ELConfig.EnableLimitedBountiesInProgress, "Enable Bounty Limit", BindingScope.Server);
		IntSlider("MaxInProgressBounties", ELConfig.MaxInProgressBounties, "Max Bounties Per Player", BindingScope.Server, 1, 20, (StagedConfig staged) => staged.Get("EnableLimitedBountiesInProgress", fallback: false));
		JsonInt("json:adventuredata:Bounties.RefreshInterval", "adventuredata.json", "Bounty Refresh (days)", 1, 30, () => AdventureDataManager.Config?.Bounties?.RefreshInterval, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Bounties.RefreshInterval", value);
		}, "In-game days between refreshes of the bounty board.");
		BountyTier("Iron", () => AdventureDataManager.Config?.Bounties?.IronMinLevel, () => AdventureDataManager.Config?.Bounties?.IronMaxLevel, () => AdventureDataManager.Config?.Bounties?.IronHealthMultiplier);
		BountyTier("Gold", () => AdventureDataManager.Config?.Bounties?.GoldMinLevel, () => AdventureDataManager.Config?.Bounties?.GoldMaxLevel, () => AdventureDataManager.Config?.Bounties?.GoldHealthMultiplier);
		BountyTier("Adds", () => AdventureDataManager.Config?.Bounties?.AddsMinLevel, () => AdventureDataManager.Config?.Bounties?.AddsMaxLevel, () => AdventureDataManager.Config?.Bounties?.AddsHealthMultiplier);
		Bounties();
		Toggle("UseGeneratedMagicItemNames", ELConfig.UseGeneratedMagicItemNames, "Use Generated Magic Item Names", BindingScope.Client);
		Toggle("KeepInventoryOpenOverItems", ELConfig.KeepInventoryOpenOverItems, "Keep Inventory Open Over Items", BindingScope.Client);
		Toggle("UniqueItemEmbers", ELConfig.UniqueItemEmbers, "Unique Item Embers", BindingScope.Client);
		Toggle("ShowRarityInRecipeList", ELConfig.ShowRarityInRecipeList, "Show Rarity In Recipe List", BindingScope.Client);
		FloatSlider("UIAudioVolumeAdjustment", ELConfig.UIAudioVolumeAdjustment, "UI Audio Volume", BindingScope.Client, 0f, 1f, 0.05f);
		IntSlider("TooltipMaxWidth", ELConfig.TooltipMaxWidth, "Tooltip Max Width", BindingScope.Client, 150, 1200);
		IntSlider("TooltipMaxHeight", ELConfig.TooltipMaxHeight, "Tooltip Max Height", BindingScope.Client, 350, 4000);
		IntSlider("LootBeamLimit", ELConfig.LootBeamLimit, "Loot Beam Limit", BindingScope.Client, 0, 500);
		ShortcutChoice("SocketOverlayShortcut", ELConfig.SocketOverlayShortcut, "Socket Overlay Shortcut", BindingScope.Client, "E", "E + LeftControl", "E + LeftAlt", "E + LeftShift");
		FloatSlider("TraderPanelPositionX", ELConfig.TraderPanelPositionX, "Trader Panel X Position", BindingScope.Client, -4000f, 4000f, 1f);
		FloatSlider("TraderPanelPositionY", ELConfig.TraderPanelPositionY, "Trader Panel Y Position", BindingScope.Client, -4000f, 4000f, 1f);
		FloatSlider("TemperPanelPositionX", ELConfig.TemperPanelPositionX, "Temper Panel X Position", BindingScope.Client, -4000f, 4000f, 1f);
		FloatSlider("TemperPanelPositionY", ELConfig.TemperPanelPositionY, "Temper Panel Y Position", BindingScope.Client, -4000f, 4000f, 1f);
		KeyCodeChoice("TraderPanelDragKey", ELConfig.TraderPanelDragKey, "Trader Panel Drag Key", BindingScope.Client);
		ResetAction("action:reset:TraderPanelPosition", "Reset trader panel position", "TraderPanelPositionX", "TraderPanelPositionY", ELConfig.TraderPanelPositionX, ELConfig.TraderPanelPositionY, "Puts the adventure trader panel back where it was originally.");
		ResetAction("action:reset:TemperPanelPosition", "Reset temper panel position", "TemperPanelPositionX", "TemperPanelPositionY", ELConfig.TemperPanelPositionX, ELConfig.TemperPanelPositionY, "Puts the tempering panel back where it was originally.");
		Toggle("ShowQuickConfigButton", ELConfig.ShowQuickConfigButton, "Show in Mod Config launcher", BindingScope.Client);
		for (int num = 0; num < ELConfig.AbilityKeyCodes.Length; num++)
		{
			Hotkey(num);
		}
		EnumChoice("AbilityBarAnchor", ELConfig.AbilityBarAnchor, "Ability Bar Anchor", BindingScope.Client);
		EnumChoice("AbilityBarLayoutAlignment", ELConfig.AbilityBarLayoutAlignment, "Ability Bar Layout Alignment", BindingScope.Client);
		Vector2Part("AbilityBarPosition.x", ELConfig.AbilityBarPosition, "Ability Bar Position X", isX: true);
		Vector2Part("AbilityBarPosition.y", ELConfig.AbilityBarPosition, "Ability Bar Position Y", isX: false);
		FloatSlider("AbilityBarIconSpacing", ELConfig.AbilityBarIconSpacing, "Ability Bar Icon Spacing", BindingScope.Client, 0f, 40f, 1f);
		RarityColor("_magicRarityColor", ELConfig._magicRarityColor, "_magicMaterialIconColor", ELConfig._magicMaterialIconColor, "Magic");
		RarityColor("_rareRarityColor", ELConfig._rareRarityColor, "_rareMaterialIconColor", ELConfig._rareMaterialIconColor, "Rare");
		RarityColor("_epicRarityColor", ELConfig._epicRarityColor, "_epicMaterialIconColor", ELConfig._epicMaterialIconColor, "Epic");
		RarityColor("_legendaryRarityColor", ELConfig._legendaryRarityColor, "_legendaryMaterialIconColor", ELConfig._legendaryMaterialIconColor, "Legendary");
		RarityColor("_mythicRarityColor", ELConfig._mythicRarityColor, "_mythicMaterialIconColor", ELConfig._mythicMaterialIconColor, "Mythic");
		RarityColor("_ancientRarityColor", ELConfig._ancientRarityColor, "_ancientMaterialIconColor", ELConfig._ancientMaterialIconColor, "Ancient");
		HexColor("_setItemColor", ELConfig._setItemColor, "Set Item Color");
		HexColor("_uniqueItemColor", ELConfig._uniqueItemColor, "Unique Item Color");
		BiomeDrops();
		EnumChoice("GatedFreebuildMode", ELConfig.GatedFreebuildMode, "Gated Freebuild Mode", BindingScope.Server);
		EffectConfigs();
		Toggle("_loggingEnabled", ELConfig._loggingEnabled, "Logging Enabled", BindingScope.Client);
		EnumChoice("_logLevel", ELConfig._logLevel, "Log Level", BindingScope.Client);
		Toggle("EnableHotReloadPatches", ELConfig.EnableHotReloadPatches, "Enable Hot Reloading Patches", BindingScope.Server);
		Toggle("AlwaysRefreshCoreConfigs", ELConfig.AlwaysRefreshCoreConfigs, "Always Refresh Core Configs", BindingScope.Server);
		if (ModContext.EnableDebugMode != null)
		{
			Toggle("Common.EnableDebugMode", ModContext.EnableDebugMode, "Debug Mode", BindingScope.Client);
		}
		if (ModContext.ConfigApplyDelay != null)
		{
			FloatSlider("Common.ConfigApplyDelay", ModContext.ConfigApplyDelay, "Config Apply Delay", BindingScope.Server, 0f, 10f, 0.5f);
		}
		WelcomeWizardNextLaunch();
		ItemCategories();
	}

	private static void Add(Binding binding)
	{
		bindings[binding.Key] = binding;
	}

	private static CfgSlot CfgSlotFor<T>(string key, ConfigEntry<T> entry)
	{
		CfgSlot cfgSlot = new CfgSlot
		{
			Key = key,
			Entry = entry,
			Read = () => entry.Value,
			Write = (object value) =>
			{
				entry.Value = (T)value;
			}
		};
		slots.Add(cfgSlot);
		return cfgSlot;
	}

	private static void Toggle(string key, ConfigEntry<bool> entry, string name, BindingScope scope, Func<StagedConfig, bool> visible = null, Func<StagedConfig, bool> enabled = null)
	{
		CfgSlotFor(key, entry);
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Bool,
			Scope = scope,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			VisibleWhen = visible,
			EnabledWhen = enabled,
			Get = (StagedConfig staged) => staged.Get(key, entry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				string key2 = key;
				bool flag = default;
				int num;
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
				staged.Set(key2, (byte)((uint)num & (flag ? 1u : 0u)) != 0);
			}
		});
	}

	private static void FloatSlider(string key, ConfigEntry<float> entry, string name, BindingScope scope, float min, float max, float step, Func<StagedConfig, bool> visible = null, Func<StagedConfig, bool> enabled = null, Func<string> tooltip = null)
	{
		CfgSlotFor(key, entry);
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Float,
			Scope = scope,
			Min = min,
			Max = max,
			Step = step,
			Tooltip = (tooltip ?? ((Func<string>)(() => QuickConfigTooltip.Of(entry)))),
			VisibleWhen = visible,
			EnabledWhen = enabled,
			Get = (StagedConfig staged) => staged.Get(key, entry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(key, Snap(ToFloat(value, entry.Value), min, max, step));
			}
		});
	}

	private static void IntSlider(string key, ConfigEntry<int> entry, string name, BindingScope scope, int min, int max, Func<StagedConfig, bool> visible = null)
	{
		CfgSlotFor(key, entry);
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Int,
			Scope = scope,
			Min = min,
			Max = max,
			Step = 1f,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			VisibleWhen = visible,
			Get = (StagedConfig staged) => staged.Get(key, entry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(key, Mathf.Clamp(ToInt(value, entry.Value), min, max));
			}
		});
	}

	private static void EnumChoice<T>(string key, ConfigEntry<T> entry, string name, BindingScope scope, Func<StagedConfig, bool> enabled = null) where T : struct, Enum
	{
		CfgSlotFor(key, entry);
		string[] names = Enum.GetNames(typeof(T));
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Enum,
			Scope = scope,
			Options = () => names,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			EnabledWhen = enabled,
			Get = (StagedConfig staged) => staged.Get(key, entry.Value).ToString(),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text && Enum.TryParse<T>(text.Trim(), ignoreCase: true, out var result))
				{
					staged.Set(key, result);
				}
			}
		});
	}

	private static void Flags<T>(string key, ConfigEntry<T> entry, string name, BindingScope scope) where T : struct, Enum
	{
		CfgSlotFor(key, entry);
		List<string> members = new List<string>();
		T[] array = (T[])Enum.GetValues(typeof(T));
		for (int i = 0; i < array.Length; i++)
		{
			T val = array[i];
			if (Convert.ToUInt64(val) != 0L)
			{
				members.Add(val.ToString());
			}
		}
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Flags,
			Scope = scope,
			Options = () => members,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) =>
			{
				ulong num = Convert.ToUInt64(staged.Get(key, entry.Value));
				HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
				foreach (string item in members)
				{
					ulong num2 = Convert.ToUInt64(Enum.Parse(typeof(T), item));
					if ((num & num2) == num2)
					{
						hashSet.Add(item);
					}
				}
				return hashSet;
			},
			Set = (StagedConfig staged, object value) =>
			{
				if (value is HashSet<string> hashSet)
				{
					ulong num = 0uL;
					foreach (string item2 in hashSet)
					{
						if (members.Contains(item2))
						{
							num |= Convert.ToUInt64(Enum.Parse(typeof(T), item2));
						}
					}
					staged.Set(key, (T)Enum.ToObject(typeof(T), num));
				}
			}
		});
	}

	private static void KeyCodeChoice(string key, ConfigEntry<KeyCode> entry, string name, BindingScope scope)
	{
		CfgSlotFor(key, entry);
		List<string> names = Enum.GetNames(typeof(KeyCode)).Distinct().ToList();
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Key,
			Scope = scope,
			Options = () => names,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get(key, entry.Value).ToString(),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text && Enum.TryParse<KeyCode>(text.Trim(), ignoreCase: true, out var result))
				{
					staged.Set(key, result);
				}
			}
		});
	}

	private static void ShortcutChoice(string key, ConfigEntry<KeyboardShortcut> entry, string name, BindingScope scope, params string[] suggestions)
	{
		CfgSlot cfgSlot = CfgSlotFor(key, entry);
		cfgSlot.Read = () => entry.Value.Serialize();
		cfgSlot.ReadDefault = () => ((KeyboardShortcut)entry.DefaultValue).Serialize();
		cfgSlot.Write = (object value) =>
		{
			entry.Value = ParseShortcut(value as string) ?? entry.Value;
		};
		List<string> options = suggestions.Concat(from n in Enum.GetNames(typeof(KeyCode))
			where n != "None"
			select n).Append("None").Distinct()
			.ToList();
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Key,
			Scope = scope,
			Options = () => options,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get(key, entry.Value.Serialize()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text)
				{
					KeyboardShortcut? keyboardShortcut = ParseShortcut(text);
					staged.Set(key, keyboardShortcut?.Serialize() ?? text.Trim());
				}
			},
			Validate = (StagedConfig staged) =>
			{
				string text = staged.Get(key, entry.Value.Serialize());
				return ParseShortcut(text).HasValue ? null : (name + ": '" + text + "' is not a key, or keys joined with +, that the game recognises.");
			}
		});
	}

	private static KeyboardShortcut? ParseShortcut(string text)
	{
		if (string.IsNullOrWhiteSpace(text) || string.Equals(text.Trim(), "None", StringComparison.OrdinalIgnoreCase))
		{
			return KeyboardShortcut.Empty;
		}
		List<KeyCode> list = new List<KeyCode>();
		string[] array = text.Split(new char[1] { '+' }, StringSplitOptions.RemoveEmptyEntries);
		for (int i = 0; i < array.Length; i++)
		{
			if (!Enum.TryParse<KeyCode>(array[i].Trim(), ignoreCase: true, out var result) || result == KeyCode.None)
			{
				return null;
			}
			list.Add(result);
		}
		if (list.Count == 0)
		{
			return null;
		}
		return SocketOverlayInput.Normalize(new KeyboardShortcut(list[0], list.Skip(1).ToArray()));
	}

	private static void TextChoice(string key, ConfigEntry<string> entry, string name, BindingScope scope, Func<IList<string>> options, Func<string, string> normalize, Func<StagedConfig, bool> visible = null)
	{
		CfgSlot cfgSlot = CfgSlotFor(key, entry);
		cfgSlot.Read = () => normalize(entry.Value);
		cfgSlot.ReadDefault = () => normalize((string)entry.DefaultValue);
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.String,
			Scope = scope,
			Options = options,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			VisibleWhen = visible,
			Get = (StagedConfig staged) => staged.Get(key, normalize(entry.Value)),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string arg)
				{
					staged.Set(key, normalize(arg));
				}
			}
		});
	}

	private static void Hotkey(int index)
	{
		string key = $"AbilityKeyCodes.{index}";
		ConfigEntry<string> entry = ELConfig.AbilityKeyCodes[index];
		CfgSlotFor(key, entry);
		Add(new Binding
		{
			Key = key,
			DisplayName = $"Ability Hotkey {index + 1}",
			Kind = BindingKind.Key,
			Scope = BindingScope.Client,
			Options = HotkeyNames,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get(key, entry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text)
				{
					staged.Set(key, text.Trim().ToLowerInvariant());
				}
			},
			Validate = (StagedConfig staged) =>
			{
				string text = staged.Get(key, "");
				if (string.IsNullOrWhiteSpace(text))
				{
					return EpicText.Format("mod_epicloot_hotkey_empty", index + 1);
				}
				if (!IsValidHotkey(text))
				{
					return EpicText.Format("mod_epicloot_hotkey_unknown", index + 1, text);
				}
				for (int i = 0; i < ELConfig.AbilityKeyCodes.Length; i++)
				{
					if (i != index && string.Equals(staged.Get($"AbilityKeyCodes.{i}", ""), text, StringComparison.OrdinalIgnoreCase))
					{
						return "The three ability hotkeys must be different keys.";
					}
				}
				return (string)null;
			}
		});
	}

	private static void WelcomeWizardNextLaunch()
	{
		ConfigEntry<FirstRunMode> entry = ELConfig.WelcomeWizardMode;
		slots.Add(new CfgSlot
		{
			Key = "AlwaysShowWelcomeMessage",
			Entry = entry,
			Read = () => entry.Value == FirstRunMode.ShowNextLaunch,
			ReadDefault = () => (FirstRunMode)entry.DefaultValue == FirstRunMode.ShowNextLaunch,
			Write = (object value) =>
			{
				bool flag = default;
				int num;
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
				if (((uint)num & (flag ? 1u : 0u)) != 0)
				{
					entry.Value = FirstRunMode.ShowNextLaunch;
				}
				else if (entry.Value == FirstRunMode.ShowNextLaunch)
				{
					entry.Value = FirstRunMode.Auto;
				}
			}
		});
		Add(new Binding
		{
			Key = "AlwaysShowWelcomeMessage",
			DisplayName = "Show Welcome Wizard Next Launch",
			Kind = BindingKind.Bool,
			Scope = BindingScope.Client,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get("AlwaysShowWelcomeMessage", entry.Value == FirstRunMode.ShowNextLaunch),
			Set = (StagedConfig staged, object value) =>
			{
				bool flag = default;
				int num;
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
				staged.Set("AlwaysShowWelcomeMessage", (byte)((uint)num & (flag ? 1u : 0u)) != 0);
			}
		});
	}

	private static void Vector2Part(string key, ConfigEntry<Vector2> entry, string name, bool isX)
	{
		CfgSlot item = new CfgSlot
		{
			Key = key,
			Entry = entry,
			Read = () => isX ? entry.Value.x : entry.Value.y,
			ReadDefault = () => isX ? ((Vector2)entry.DefaultValue).x : ((Vector2)entry.DefaultValue).y,
			Write = (object value) =>
			{
				Vector2 value2 = entry.Value;
				entry.Value = (isX ? new Vector2((float)value, value2.y) : new Vector2(value2.x, (float)value));
			}
		};
		slots.Add(item);
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Float,
			Scope = BindingScope.Client,
			Min = -1000f,
			Max = 1000f,
			Step = 1f,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get(key, isX ? entry.Value.x : entry.Value.y),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(key, Snap(ToFloat(value, 0f), -1000f, 1000f, 1f));
			}
		});
	}

	private static void BossDrop(string modeKey, ConfigEntry<BossDropMode> modeEntry, string modeName, string rangeKey, ConfigEntry<float> rangeEntry, string rangeName)
	{
		EnumChoice(modeKey, modeEntry, modeName, BindingScope.Server);
		FloatSlider(rangeKey, rangeEntry, rangeName, BindingScope.Server, 10f, 500f, 5f, (StagedConfig staged) => staged.Get(modeKey, modeEntry.Value) == BossDropMode.OnePerPlayerNearBoss);
	}

	private static void BossExtraDrop(string modeKey, ConfigEntry<BossExtraDropMode> modeEntry, string rangeKey, ConfigEntry<float> rangeEntry, string boss)
	{
		EnumChoice(modeKey, modeEntry, boss + " Drop Mode", BindingScope.Server);
		FloatSlider(rangeKey, rangeEntry, boss + " Drop Player Range", BindingScope.Server, 10f, 500f, 5f, (StagedConfig staged) => staged.Get(modeKey, modeEntry.Value) != BossExtraDropMode.Default);
	}

	private static void ResetAction(string key, string name, string xKey, string yKey, ConfigEntry<float> xEntry, ConfigEntry<float> yEntry, string description)
	{
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Action,
			Scope = BindingScope.Action,
			Tooltip = () => QuickConfigTooltip.Text(name, description + " Takes effect on Save."),
			Act = (StagedConfig staged) =>
			{
				staged.Set(xKey, (float)xEntry.DefaultValue);
				staged.Set(yKey, (float)yEntry.DefaultValue);
				return name + ": staged. Save to apply.";
			}
		});
	}

	private static void AdvancedPagesAction(string key, string name, bool show, string description)
	{
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Action,
			Scope = BindingScope.Action,
			VisibleWhen = (StagedConfig _) => QuickConfigureTool.AdvancedPagesShown != show,
			Tooltip = () => QuickConfigTooltip.Text(QuickConfigureTool.L(name), description),
			Act = (StagedConfig _) =>
			{
				QuickConfigureTool.SetAdvancedPagesShown(show);
				return (string)null;
			}
		});
	}

	private static void UrlAction(string key, string name, string url, string description)
	{
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Action,
			Scope = BindingScope.Action,
			Tooltip = () => QuickConfigTooltip.Text(url, description),
			Act = (StagedConfig _) =>
			{
				Application.OpenURL(url);
				return (string)null;
			}
		});
	}

	private static void RarityColor(string colorKey, ConfigEntry<string> colorEntry, string iconKey, ConfigEntry<int> iconEntry, string rarity)
	{
		CfgSlotFor(colorKey, colorEntry);
		CfgSlotFor(iconKey, iconEntry);
		List<string> colorNames = EpicLoot.MagicItemColors.Keys.ToList();
		Add(new Binding
		{
			Key = iconKey,
			DisplayName = rarity + " Crafting Material Icon Index",
			Kind = BindingKind.Int,
			Scope = BindingScope.Client,
			Min = 0f,
			Max = 9f,
			Step = 1f,
			Options = () => colorNames,
			Tooltip = () => QuickConfigTooltip.Of(iconEntry),
			Get = (StagedConfig staged) => staged.Get(iconKey, iconEntry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(iconKey, Mathf.Clamp(ToInt(value, iconEntry.Value), 0, 9));
			},
			Validate = (StagedConfig staged) =>
			{
				int num = staged.Get(iconKey, iconEntry.Value);
				return (num >= 0 && num <= 9) ? null : (rarity + " crafting material icon index must be between 0 and 9.");
			}
		});
		Add(new Binding
		{
			Key = colorKey,
			DisplayName = rarity + " Rarity Color",
			Kind = BindingKind.Color,
			Scope = BindingScope.Client,
			IconKey = iconKey,
			Options = () => colorNames,
			Tooltip = () => QuickConfigTooltip.Of(colorEntry),
			Get = (StagedConfig staged) => staged.Get(colorKey, colorEntry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text)
				{
					staged.Set(colorKey, NormalizeColor(text));
				}
			},
			Validate = (StagedConfig staged) => ColorError(staged.Get(colorKey, ""), hexOnly: false, rarity + " Rarity Color")
		});
	}

	private static void HexColor(string key, ConfigEntry<string> entry, string name)
	{
		CfgSlotFor(key, entry);
		List<string> colorNames = EpicLoot.MagicItemColors.Keys.ToList();
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Color,
			Scope = BindingScope.Client,
			Options = () => colorNames,
			Tooltip = () => QuickConfigTooltip.Of(entry),
			Get = (StagedConfig staged) => staged.Get(key, entry.Value),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is string text)
				{
					staged.Set(key, NamedColorToHex(text.Trim()));
				}
			},
			Validate = (StagedConfig staged) => ColorError(staged.Get(key, ""), hexOnly: true, name)
		});
	}

	private static string NamedColorToHex(string text)
	{
		foreach (KeyValuePair<string, string> magicItemColor in EpicLoot.MagicItemColors)
		{
			if (string.Equals(magicItemColor.Key, text, StringComparison.OrdinalIgnoreCase))
			{
				return magicItemColor.Value;
			}
		}
		return text;
	}

	private static JsonSlot JsonSlotFor(string key, string file, Func<object> read, Action<JObject, object> write)
	{
		JsonSlot jsonSlot = new JsonSlot
		{
			Key = key,
			File = file,
			Read = read,
			Write = write
		};
		slots.Add(jsonSlot);
		return jsonSlot;
	}

	private static void JsonFloat(string key, string file, string name, float min, float max, float step, Func<float?> read, Action<JObject, float> write, string description, Func<StagedConfig, string> validate = null)
	{
		JsonSlotFor(key, file, () => read(), (JObject root, object value) =>
		{
			write(root, (float)value);
		}).Default = (object _, ShippedDefaults shipped) => (!(shipped.Token(file, JsonPath(key)) is JValue jValue)) ? null : ((object)jValue.ToObject<float>());
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Float,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Min = min,
			Max = max,
			Step = step,
			Tooltip = () => QuickConfigTooltip.Text(JsonTooltipKey(key), description),
			Get = (StagedConfig staged) => staged.Get(key, min),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(key, Snap(ToFloat(value, min), min, max, step));
			},
			Validate = validate
		});
	}

	private static void JsonInt(string key, string file, string name, int min, int max, Func<int?> read, Action<JObject, int> write, string description, Func<StagedConfig, string> validate = null)
	{
		JsonSlotFor(key, file, () => read(), (JObject root, object value) =>
		{
			write(root, (int)value);
		}).Default = (object _, ShippedDefaults shipped) => (!(shipped.Token(file, JsonPath(key)) is JValue jValue)) ? null : ((object)jValue.ToObject<int>());
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Int,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Min = min,
			Max = max,
			Step = 1f,
			Tooltip = () => QuickConfigTooltip.Text(JsonTooltipKey(key), description),
			Get = (StagedConfig staged) => staged.Get(key, min),
			Set = (StagedConfig staged, object value) =>
			{
				staged.Set(key, Mathf.Clamp(ToInt(value, min), min, max));
			},
			Validate = validate
		});
	}

	private static void JsonBool(string key, string file, string name, Func<bool?> read, Action<JObject, bool> write, string description, bool? shippedDefault = null)
	{
		JsonSlotFor(key, file, () => read(), (JObject root, object value) =>
		{
			write(root, (bool)value);
		}).Default = (object _, ShippedDefaults shipped) => (shipped.Token(file, JsonPath(key)) is JValue jValue) ? new bool?(jValue.ToObject<bool>()) : shippedDefault;
		Add(new Binding
		{
			Key = key,
			DisplayName = name,
			Kind = BindingKind.Bool,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Tooltip = () => QuickConfigTooltip.Text(JsonTooltipKey(key), description),
			Get = (StagedConfig staged) => staged.Get(key, fallback: false),
			Set = (StagedConfig staged, object value) =>
			{
				string key2 = key;
				bool flag = default;
				int num;
				if (value is bool)
				{
					flag = (bool)value;
					num = 1;
				}
				else
				{
					num = 0;
				}
				staged.Set(key2, (byte)((uint)num & (flag ? 1u : 0u)) != 0);
			}
		});
	}

	private static void RarityCounts()
	{
		JsonSlot jsonSlot = JsonSlotFor("json:loottables:RarityCounts", "loottables.json", () =>
		{
			MagicEffectsCountConfig magicEffectsCountConfig = LootRoller.Config?.MagicEffectsCount;
			SocketCountsConfig socketCountsConfig = LootRoller.Config?.SocketCounts;
			if (magicEffectsCountConfig == null || socketCountsConfig == null)
			{
				return (object)null;
			}
			RarityCountsValue rarityCountsValue = new RarityCountsValue();
			ItemRarity[] all = Rarities.All;
			for (int i = 0; i < all.Length; i++)
			{
				ItemRarity rarity = all[i];
				rarityCountsValue.Effects[rarity.ToString()] = WeightTable.FromRows(GetTable(magicEffectsCountConfig, rarity));
				rarityCountsValue.Sockets[rarity.ToString()] = WeightTable.FromRows(GetTable(socketCountsConfig, rarity));
			}
			return rarityCountsValue;
		}, null);
		jsonSlot.WriteWithBaseline = (JObject root, object stagedValue, object baselineValue) =>
		{
			RarityCountsValue rarityCountsValue = (RarityCountsValue)stagedValue;
			RarityCountsValue rarityCountsValue2 = baselineValue as RarityCountsValue;
			WriteRarityTables(root, "MagicEffectsCount", rarityCountsValue.Effects, rarityCountsValue2?.Effects);
			WriteRarityTables(root, "SocketCounts", rarityCountsValue.Sockets, rarityCountsValue2?.Sockets);
		};
		jsonSlot.Default = (object currentValue, ShippedDefaults shipped) =>
		{
			RarityCountsValue rarityCountsValue = (currentValue as RarityCountsValue)?.Clone() ?? new RarityCountsValue();
			ItemRarity[] all = Rarities.All;
			for (int i = 0; i < all.Length; i++)
			{
				ItemRarity itemRarity = all[i];
				string text = itemRarity.ToString();
				if (shipped.Token("loottables.json", "MagicEffectsCount." + text) is JArray jArray)
				{
					rarityCountsValue.Effects[text] = WeightTable.FromRows(jArray.ToObject<float[][]>());
				}
				if (shipped.Token("loottables.json", "SocketCounts." + text) is JArray jArray2)
				{
					rarityCountsValue.Sockets[text] = WeightTable.FromRows(jArray2.ToObject<float[][]>());
				}
			}
			return rarityCountsValue;
		};
		Add(new Binding
		{
			Key = "json:loottables:RarityCounts",
			DisplayName = "Rarity",
			Kind = BindingKind.RarityCounts,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Options = () => Rarities.All.Select((ItemRarity rarity) => rarity.ToString()).ToList(),
			Tooltip = () => QuickConfigTooltip.Text("loottables.json: MagicEffectsCount, SocketCounts", "How many enchantments and shard sockets an item of each rarity rolls. Each line is a possible count and its chance in percent; + adds a count. The chances of one table should add up to 100: on Save, the ones you did not change are raised or lowered to make up the rest. " + $"Sockets go from 0 to {6}, and Brokkr's Gift can raise an item up to the " + "highest socket count listed."),
			Get = (StagedConfig staged) => staged.Get("json:loottables:RarityCounts", new RarityCountsValue()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is RarityCountsValue value2)
				{
					staged.Set("json:loottables:RarityCounts", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				RarityCountsValue rarityCountsValue = staged.Get("json:loottables:RarityCounts", new RarityCountsValue());
				ItemRarity[] all = Rarities.All;
				for (int i = 0; i < all.Length; i++)
				{
					ItemRarity itemRarity = all[i];
					string text = itemRarity.ToString();
					string text2 = WeightTable.Validate(RarityCountsValue.Get(rarityCountsValue.Effects, text), 0, int.MaxValue, text + " enchantments") ?? WeightTable.Validate(RarityCountsValue.Get(rarityCountsValue.Sockets, text), 0, 6, text + " sockets");
					if (text2 != null)
					{
						return text2;
					}
				}
				return (string)null;
			}
		});
	}

	private static void WriteRarityTables(JObject root, string path, Dictionary<string, List<WeightEntry>> current, Dictionary<string, List<WeightEntry>> before)
	{
		foreach (KeyValuePair<string, List<WeightEntry>> item in current)
		{
			List<WeightEntry> value = null;
			before?.TryGetValue(item.Key, out value);
			if (!WeightTable.Same(item.Value, value))
			{
				List<WeightEntry> entries = WeightTable.Rebalance(item.Value, value);
				JsonConfigEdits.SetPath(root, path + "." + item.Key, JsonConfigEdits.TableToJArray(WeightTable.ToRows(entries)));
			}
		}
	}

	private static void UpgradeCosts()
	{
		JsonSlot jsonSlot = JsonSlotFor("json:enchantingupgrades:UpgradeCosts", "enchantingupgrades.json", () => ReadUpgradeCosts(EnchantingTableUpgrades.Config), null);
		jsonSlot.Default = (object currentValue, ShippedDefaults shipped) =>
		{
			UpgradeCostsValue upgradeCostsValue = ReadUpgradeCosts(shipped.Typed<EnchantingUpgradesConfig>("enchantingupgrades.json"));
			if (upgradeCostsValue == null || !(currentValue is UpgradeCostsValue upgradeCostsValue2))
			{
				return (object)null;
			}
			UpgradeCostsValue upgradeCostsValue3 = upgradeCostsValue2.Clone();
			foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level in upgradeCostsValue3.Levels)
			{
				List<List<CostEntry>> list = upgradeCostsValue.Get(level.Key);
				int num = 0;
				while (list != null && num < level.Value.Count && num < list.Count)
				{
					level.Value[num] = list[num];
					num++;
				}
			}
			return upgradeCostsValue3;
		};
		jsonSlot.WriteWithBaseline = (JObject root, object stagedValue, object baselineValue) =>
		{
			UpgradeCostsValue upgradeCostsValue = (UpgradeCostsValue)stagedValue;
			UpgradeCostsValue upgradeCostsValue2 = baselineValue as UpgradeCostsValue;
			foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level2 in upgradeCostsValue.Levels)
			{
				List<List<CostEntry>> list = upgradeCostsValue2?.Get(level2.Key);
				JsonConfigEdits.EnsureUpgradeLevels(root, level2.Key, level2.Value.Count);
				for (int i = 0; i < level2.Value.Count; i++)
				{
					List<CostEntry> list2 = level2.Value[i];
					bool flag = list == null || i >= list.Count;
					if (list2 != null && (flag || !UpgradeCostsValue.SameLevel(list2, list[i])))
					{
						JsonConfigEdits.SetUpgradeCost(root, level2.Key, i, list2);
					}
				}
			}
		};
		Add(new Binding
		{
			Key = "json:enchantingupgrades:UpgradeCosts",
			DisplayName = "Upgrade costs",
			Kind = BindingKind.UpgradeCosts,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Options = ItemPrefabNames,
			Tooltip = () => QuickConfigTooltip.Text("enchantingupgrades.json: UpgradeCosts", "What each enchanting table upgrade costs: pick a feature, then edit the items of each level. Unlock is the cost of opening a feature that starts locked (default level -1). The levels follow the feature's max level above; the item picker lists every item of a loaded world."),
			Get = (StagedConfig staged) => staged.Get("json:enchantingupgrades:UpgradeCosts", new UpgradeCostsValue()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is UpgradeCostsValue value2)
				{
					staged.Set("json:enchantingupgrades:UpgradeCosts", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level3 in staged.Get("json:enchantingupgrades:UpgradeCosts", new UpgradeCostsValue()).Levels)
				{
					for (int i = 0; i < level3.Value.Count; i++)
					{
						foreach (CostEntry item in level3.Value[i] ?? new List<CostEntry>())
						{
							string text = $"{level3.Key} {UpgradeLevelName(i)} cost";
							if (string.IsNullOrWhiteSpace(item.Item))
							{
								return text + ": every row needs an item name.";
							}
							if (item.Amount < 1)
							{
								return text + ": the amount of '" + item.Item + "' must be at least 1.";
							}
						}
					}
				}
				return (string)null;
			}
		});
	}

	internal static string UpgradeLevelName(int level)
	{
		if (level != 0)
		{
			return EpicText.Format("mod_epicloot_quick_level", level);
		}
		return "Unlock";
	}

	internal static string MaxFeatureLevelKey(EnchantingFeature feature)
	{
		return $"json:enchantingupgrades:MaximumFeatureLevels.{feature}";
	}

	internal static int UpgradeLevelsShown(StagedConfig staged, EnchantingFeature feature, int fallback)
	{
		string key = MaxFeatureLevelKey(feature);
		if (!staged.IsAvailable(key))
		{
			return fallback;
		}
		return Math.Max(0, staged.Get(key, 0) + 1);
	}

	internal static void FitUpgradeLevels(StagedConfig staged, UpgradeCostsValue value)
	{
		EnchantingUpgradeCosts enchantingUpgradeCosts = EnchantingTableUpgrades.Config?.UpgradeCosts;
		foreach (KeyValuePair<EnchantingFeature, List<List<CostEntry>>> level in value.Levels)
		{
			List<List<CostEntry>> value2 = level.Value;
			int num = UpgradeLevelsShown(staged, level.Key, value2.Count);
			int val = ((enchantingUpgradeCosts != null) ? (CostLevels(enchantingUpgradeCosts, level.Key)?.Count ?? 0) : 0);
			int num2 = Math.Max(num, val);
			if (value2.Count > num2)
			{
				value2.RemoveRange(num2, value2.Count - num2);
			}
			while (value2.Count < num)
			{
				List<CostEntry> list = ((value2.Count > 0) ? value2[value2.Count - 1] : null);
				value2.Add(((list != null) ? list.Select((CostEntry entry) => entry.Clone()).ToList() : null) ?? new List<CostEntry>());
			}
		}
	}

	private static UpgradeCostsValue ReadUpgradeCosts(EnchantingUpgradesConfig config)
	{
		EnchantingUpgradeCosts enchantingUpgradeCosts = config?.UpgradeCosts;
		if (enchantingUpgradeCosts == null)
		{
			return null;
		}
		UpgradeCostsValue upgradeCostsValue = new UpgradeCostsValue();
		EnchantingFeature[] array = (EnchantingFeature[])Enum.GetValues(typeof(EnchantingFeature));
		foreach (EnchantingFeature enchantingFeature in array)
		{
			List<List<ItemAmount>> list = CostLevels(enchantingUpgradeCosts, enchantingFeature);
			if (list == null)
			{
				continue;
			}
			upgradeCostsValue.Levels[enchantingFeature] = list.Select((List<ItemAmount> level) => level?.Select((ItemAmount item) => new CostEntry
			{
				Item = (item?.Item ?? ""),
				Amount = (item?.Amount ?? 1)
			}).ToList()).ToList();
		}
		return upgradeCostsValue;
	}

	private static List<List<ItemAmount>> CostLevels(EnchantingUpgradeCosts costs, EnchantingFeature feature)
	{
		return feature switch
		{
			EnchantingFeature.Sacrifice => costs.Sacrifice,
			EnchantingFeature.ConvertMaterials => costs.ConvertMaterials,
			EnchantingFeature.Enchant => costs.Enchant,
			EnchantingFeature.Augment => costs.Augment,
			EnchantingFeature.Disenchant => costs.Disenchant,
			EnchantingFeature.Rune => costs.Rune,
			EnchantingFeature.Storage => costs.Storage,
			_ => null,
		};
	}

	private static void BountyTier(string tier, Func<int?> readMin, Func<int?> readMax, Func<float?> readHealth)
	{
		string minKey = "json:adventuredata:Bounties." + tier + "MinLevel";
		string maxKey = "json:adventuredata:Bounties." + tier + "MaxLevel";
		Func<StagedConfig, string> validate = (StagedConfig staged) => (staged.Get(minKey, 1) <= staged.Get(maxKey, 1)) ? null : (tier + " bounty Min Level must not exceed Max Level.");
		JsonInt(minKey, "adventuredata.json", tier + " Min Level", 1, 10, readMin, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Bounties." + tier + "MinLevel", value);
		}, "Lowest star level a " + tier + " bounty target can spawn at.", validate);
		JsonInt(maxKey, "adventuredata.json", tier + " Max Level", 1, 10, readMax, (JObject root, int value) =>
		{
			JsonConfigEdits.SetPath(root, "Bounties." + tier + "MaxLevel", value);
		}, "Highest star level a " + tier + " bounty target can spawn at.", validate);
		JsonFloat("json:adventuredata:Bounties." + tier + "HealthMultiplier", "adventuredata.json", tier + " Health Multiplier", 0.1f, 10f, 0.1f, readHealth, (JObject root, float value) =>
		{
			JsonConfigEdits.SetPath(root, "Bounties." + tier + "HealthMultiplier", value);
		}, "Multiplies the health of a " + tier + " bounty target.");
	}

	private static void EffectConfigs()
	{
		JsonSlot jsonSlot = JsonSlotFor("json:magiceffects:EffectConfigs", "shardstones.json", () => EffectConfigTables.Read(), null);
		jsonSlot.Default = (object current, ShippedDefaults shipped) => (!(current is EffectConfigsValue current2)) ? null : EffectConfigTables.Shipped(current2, shipped);
		jsonSlot.Changed = (object current, object before) => ((EffectConfigsValue)current).PartChanged(before as EffectConfigsValue, EffectSource.Shard);
		jsonSlot.WriteWithBaseline = (JObject root, object current, object before) =>
		{
			WriteEffectConfigs(root, (EffectConfigsValue)current, before as EffectConfigsValue, EffectSource.Shard);
		};
		JsonSlot jsonSlot2 = JsonSlotFor("json:magiceffects:EffectConfigs", "magiceffects.json", () => EffectConfigTables.Read(), null);
		jsonSlot2.Changed = (object current, object before) => ((EffectConfigsValue)current).PartChanged(before as EffectConfigsValue, EffectSource.Overhaul);
		jsonSlot2.WriteWithBaseline = (JObject root, object current, object before) =>
		{
			WriteEffectConfigs(root, (EffectConfigsValue)current, before as EffectConfigsValue, EffectSource.Overhaul);
		};
		Add(new Binding
		{
			Key = "json:magiceffects:EffectConfigs",
			DisplayName = "Effect Configs",
			Kind = BindingKind.EffectConfigs,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Options = ItemPrefabNames,
			Tooltip = () => QuickConfigTooltip.Text("Effect configs", "The per-effect tunables (Config block) of every loaded magic effect. Overhaul effects are written to baseconfig/magiceffects.json. Shard effects are written to baseconfig/shardstones.json, into every shard slot that carries the effect, so all copies stay identical. A Balance preset rewrites both files from its template and resets them. Effects registered by other mods or synthesized in code are shown read-only. Riches' keys are item prefab names and its values the cost of each; every other effect has a fixed set of keys."),
			Get = (StagedConfig staged) => staged.Get("json:magiceffects:EffectConfigs", new EffectConfigsValue()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is EffectConfigsValue value2)
				{
					staged.Set("json:magiceffects:EffectConfigs", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				foreach (EffectConfigSet value3 in staged.Get("json:magiceffects:EffectConfigs", new EffectConfigsValue()).Effects.Values)
				{
					if (value3.Source != EffectSource.ReadOnly)
					{
						HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
						foreach (EffectConfigEntry entry in value3.Entries)
						{
							if (float.IsNaN(entry.Value) || float.IsInfinity(entry.Value))
							{
								return value3.DisplayName + ": '" + entry.Key + "' must be a number.";
							}
							if (value3.OpenKeys)
							{
								if (string.IsNullOrWhiteSpace(entry.Key))
								{
									return value3.DisplayName + ": every row needs an item name.";
								}
								if (!hashSet.Add(entry.Key.Trim()))
								{
									return value3.DisplayName + " lists '" + entry.Key + "' more than once.";
								}
								if (entry.Value < 1f)
								{
									return value3.DisplayName + ": the value of '" + entry.Key + "' must be at least 1.";
								}
							}
						}
					}
				}
				return (string)null;
			}
		});
	}

	private static void WriteEffectConfigs(JObject root, EffectConfigsValue current, EffectConfigsValue before, EffectSource source)
	{
		foreach (string item in current.Order)
		{
			EffectConfigSet effectConfigSet = current.Get(item);
			if (effectConfigSet != null && effectConfigSet.Source == source && !EffectConfigSet.SameEntries(effectConfigSet, before?.Get(item)))
			{
				if (source == EffectSource.Shard)
				{
					JsonConfigEdits.SetShardEffectConfigs(root, item, effectConfigSet.Entries);
				}
				else
				{
					JsonConfigEdits.ReplaceEffectConfig(root, item, effectConfigSet.Entries);
				}
			}
		}
	}

	private static void Bounties()
	{
		JsonSlotFor("json:adventuredata:Bounties.Targets", "adventuredata.json", () => BountyTables.Read(), (JObject root, object value) =>
		{
			JsonConfigEdits.SetBountyTargets(root, (BountiesValue)value);
		}).Default = (object currentValue, ShippedDefaults shipped) =>
		{
			BountiesValue bountiesValue = BountyTables.Read(shipped.Root("adventuredata.json"));
			if (bountiesValue == null || !(currentValue is BountiesValue bountiesValue2))
			{
				return (object)null;
			}
			BountiesValue bountiesValue3 = bountiesValue2.Clone();
			foreach (string fileBiome in bountiesValue.FileBiomes)
			{
				bountiesValue3.Entries[fileBiome] = (from entry in bountiesValue.Get(fileBiome)
					select entry.Clone()).ToList();
				if (!bountiesValue3.BiomeOrder.Contains(fileBiome))
				{
					bountiesValue3.BiomeOrder.Add(fileBiome);
				}
			}
			return bountiesValue3;
		};
		Add(new Binding
		{
			Key = "json:adventuredata:Bounties.Targets",
			DisplayName = "Bounty Targets",
			Kind = BindingKind.Bounties,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Options = BountyTables.MonsterNames,
			Tooltip = () => QuickConfigTooltip.Text("adventuredata.json: Bounties.Targets", "The creatures the bounty board can post per biome, with the rewards paid per kill: iron bounty tokens, gold bounty tokens and coins. A target's Adds (the minions that spawn with it) and any other property are file-only and are preserved when the row is edited. The monster picker lists every creature of a loaded world; on the main menu it only knows the creatures the config files already name."),
			Get = (StagedConfig staged) => staged.Get("json:adventuredata:Bounties.Targets", new BountiesValue()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is BountiesValue value2)
				{
					staged.Set("json:adventuredata:Bounties.Targets", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				BountiesValue bountiesValue = staged.Get("json:adventuredata:Bounties.Targets", new BountiesValue());
				foreach (string item in bountiesValue.BiomeOrder)
				{
					foreach (BountyEntry item2 in bountiesValue.Get(item) ?? new List<BountyEntry>())
					{
						string text = BiomeDisplayName(item);
						if (string.IsNullOrWhiteSpace(item2.TargetID))
						{
							return EpicText.Format("mod_epicloot_quick_target", text);
						}
						if (item2.RewardIron < 0 || item2.RewardGold < 0 || item2.RewardCoins < 0)
						{
							return EpicText.Format("mod_epicloot_quick_reward", text, item2.TargetID);
						}
					}
				}
				return (string)null;
			}
		});
	}

	private static void Readout(string key, Func<StagedConfig, string> text, string name, string description)
	{
		Add(new Binding
		{
			Key = key,
			DisplayName = "",
			Kind = BindingKind.Readout,
			Scope = BindingScope.Action,
			Readout = text,
			Tooltip = () => QuickConfigTooltip.Text(name, description)
		});
	}

	private static void BiomeCosts()
	{
		JsonSlotFor("json:adventuredata:TreasureMap.BiomeInfo", "adventuredata.json", () =>
		{
			List<TreasureMapBiomeInfoConfig> list = AdventureDataManager.Config?.TreasureMap?.BiomeInfo;
			return list?.Where((TreasureMapBiomeInfoConfig info) => info != null && !string.IsNullOrEmpty(info.Biome)).Select((TreasureMapBiomeInfoConfig info) => new BiomeCostEntry
			{
				Biome = info.Biome,
				Cost = info.Cost,
				ForestTokens = info.ForestTokens
			}).ToList();
		}, (JObject root, object value) =>
		{
			JsonConfigEdits.SetBiomeCosts(root, (List<BiomeCostEntry>)value);
		}).Default = (object currentValue, ShippedDefaults shipped) =>
		{
			if (!(currentValue is List<BiomeCostEntry> source) || !(shipped.Token("adventuredata.json", "TreasureMap.BiomeInfo") is JArray source2))
			{
				return (object)null;
			}
			List<BiomeCostEntry> list = source.Select((BiomeCostEntry biomeCostEntry) => biomeCostEntry.Clone()).ToList();
			foreach (BiomeCostEntry entry in list)
			{
				JObject jObject = source2.OfType<JObject>().FirstOrDefault((JObject token) => string.Equals((string?)token["Biome"], entry.Biome, StringComparison.OrdinalIgnoreCase));
				if (jObject != null)
				{
					entry.Cost = ((int?)jObject["Cost"]) ?? entry.Cost;
					entry.ForestTokens = ((int?)jObject["ForestTokens"]) ?? entry.ForestTokens;
				}
			}
			return list;
		};
		Add(new Binding
		{
			Key = "json:adventuredata:TreasureMap.BiomeInfo",
			DisplayName = "Treasure Map Costs",
			Kind = BindingKind.BiomeCosts,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Tooltip = () => QuickConfigTooltip.Text("adventuredata.json: TreasureMap.BiomeInfo", "What Haldor charges for a treasure map into each biome. Cost is in coins; -1 means no map is offered for that biome. Forest tokens is the token price paid alongside the coins. The biome list and each biome's radius band are file-only: edit adventuredata.json to change them."),
			Get = (StagedConfig staged) => staged.Get("json:adventuredata:TreasureMap.BiomeInfo", new List<BiomeCostEntry>()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is List<BiomeCostEntry> value2)
				{
					staged.Set("json:adventuredata:TreasureMap.BiomeInfo", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				foreach (BiomeCostEntry item in staged.Get("json:adventuredata:TreasureMap.BiomeInfo", new List<BiomeCostEntry>()))
				{
					if (item.Cost < -1)
					{
						return "Treasure map cost for " + BiomeDisplayName(item.Biome) + " must be -1 (not offered) or more.";
					}
					if (item.ForestTokens < 0)
					{
						return "Treasure map forest tokens for " + BiomeDisplayName(item.Biome) + " must be 0 or more.";
					}
				}
				return (string)null;
			}
		});
	}

	private static void BiomeDrops()
	{
		JsonSlot jsonSlot = JsonSlotFor("json:loottables:LootTables", "loottables.json", BiomeDropTables.Read, null);
		jsonSlot.Default = (object currentValue, ShippedDefaults shipped) =>
		{
			LootConfig lootConfig = shipped.Typed<LootConfig>("loottables.json");
			if (lootConfig?.LootTables == null || !(currentValue is List<BiomeDropRow> source))
			{
				return (object)null;
			}
			LootTable[] lootTables = lootConfig.LootTables;
			foreach (LootTable lootTable in lootTables)
			{
				if (lootTable != null)
				{
					LootTableMigration.Normalize(lootTable);
				}
			}
			Dictionary<string, BiomeDropRow> dictionary = new Dictionary<string, BiomeDropRow>(StringComparer.Ordinal);
			foreach (BiomeDropRow item in BiomeDropTables.Read(lootConfig) ?? new List<BiomeDropRow>())
			{
				dictionary[item.Id] = item;
			}
			List<BiomeDropRow> list = source.Select((BiomeDropRow row) => row.Clone()).ToList();
			foreach (BiomeDropRow item2 in list)
			{
				if (dictionary.TryGetValue(item2.Id, out var value))
				{
					item2.Amount = WeightTable.Clone(value.Amount) ?? item2.Amount;
					item2.Rarity = WeightTable.Clone(value.Rarity) ?? item2.Rarity;
				}
			}
			return list;
		};
		jsonSlot.WriteWithBaseline = (JObject root, object stagedValue, object baselineValue) =>
		{
			List<BiomeDropRow> list = (List<BiomeDropRow>)stagedValue;
			Dictionary<string, BiomeDropRow> dictionary = new Dictionary<string, BiomeDropRow>(StringComparer.Ordinal);
			foreach (BiomeDropRow item3 in (baselineValue as List<BiomeDropRow>) ?? new List<BiomeDropRow>())
			{
				dictionary[item3.Id] = item3;
			}
			foreach (BiomeDropRow item4 in list)
			{
				dictionary.TryGetValue(item4.Id, out var value);
				bool flag = item4.Amount != null && item4.Amount.Count > 0 && !WeightTable.Same(item4.Amount, value?.Amount);
				bool flag2 = item4.Rarity != null && !WeightTable.Same(item4.Rarity, value?.Rarity);
				if (flag | flag2)
				{
					JsonConfigEdits.SetBiomeDrops(root, item4, flag ? WeightTable.Rebalance(item4.Amount, value?.Amount) : null, flag2 ? WeightTable.Rebalance(item4.Rarity, value?.Rarity) : null);
				}
			}
		};
		Add(new Binding
		{
			Key = "json:loottables:LootTables",
			DisplayName = "Biome Drops",
			Kind = BindingKind.BiomeDrops,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Tooltip = () => QuickConfigTooltip.Text("loottables.json: LootTables", "Per biome and loot table, how many magic items a creature or chest drops and at which rarity. Drop amount lists each possible number of items with its chance in percent (0 items 95%, 1 item 5%); " + $"Rarity gives the chance of each rarity, Magic to {Rarities.Highest}. Each should add up to 100: on " + "Save, the chances you did not change are raised or lowered to make up the rest. Creatures inherit their tier template (Tier1Mob, Tier3EliteMob...), so editing the template changes every creature listed beside it. A table marked (mixed) has entries with different rarity weights: the first is shown, and saving applies it to all of that table's entries. Entries whose rarity picks the item, such as shardstones and enchanting materials, keep their own. Auto Add Equipment's loot-list validation rewrites loottables.json but keeps these values."),
			Get = (StagedConfig staged) => staged.Get("json:loottables:LootTables", new List<BiomeDropRow>()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is List<BiomeDropRow> value2)
				{
					staged.Set("json:loottables:LootTables", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				foreach (BiomeDropRow item5 in staged.Get("json:loottables:LootTables", new List<BiomeDropRow>()))
				{
					string text = ((item5.Amount != null && item5.Amount.Count > 0) ? WeightTable.Validate(item5.Amount, 0, int.MaxValue, item5.Label + ": drop amount") : null) ?? ((item5.Rarity != null) ? WeightTable.Validate(item5.Rarity, 0, Rarities.Count - 1, item5.Label + ": rarity") : null);
					if (text != null)
					{
						return text;
					}
				}
				return (string)null;
			}
		});
	}

	internal static string BiomeDisplayName(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		try
		{
			if (BiomeDataManager.TryResolve(raw, out var biome))
			{
				string text = QuickConfigureTool.L(BiomeDataManager.GetLocalizationToken(biome));
				if (!string.IsNullOrEmpty(text) && !text.StartsWith("["))
				{
					return text;
				}
			}
		}
		catch (Exception)
		{
		}
		return raw;
	}

	private static void ItemCategories()
	{
		JsonSlot jsonSlot = JsonSlotFor("json:iteminfo:ItemInfo", "iteminfo.json", () => ReadItemCategories(GatedItemTypeHelper.GatedConfig), null);
		jsonSlot.Default = (object currentValue, ShippedDefaults shipped) =>
		{
			ItemCategoriesValue itemCategoriesValue = ReadItemCategories(shipped.Typed<ItemInfoConfig>("iteminfo.json"));
			if (itemCategoriesValue == null || !(currentValue is ItemCategoriesValue itemCategoriesValue2))
			{
				return (object)null;
			}
			ItemCategoriesValue itemCategoriesValue3 = itemCategoriesValue2.Clone();
			foreach (string category in itemCategoriesValue3.Categories)
			{
				List<ItemByBossEntry> list = itemCategoriesValue.Get(category);
				if (list != null)
				{
					itemCategoriesValue3.Entries[category] = list;
				}
			}
			return itemCategoriesValue3;
		};
		jsonSlot.WriteWithBaseline = (JObject root, object stagedValue, object baselineValue) =>
		{
			ItemCategoriesValue itemCategoriesValue = (ItemCategoriesValue)stagedValue;
			ItemCategoriesValue itemCategoriesValue2 = baselineValue as ItemCategoriesValue;
			foreach (string category2 in itemCategoriesValue.Categories)
			{
				List<ItemByBossEntry> list = itemCategoriesValue.Get(category2);
				if (itemCategoriesValue2 == null || !ItemCategoriesValue.SameList(list, itemCategoriesValue2.Get(category2)))
				{
					JsonConfigEdits.SetItemsByBoss(root, category2, list);
				}
			}
		};
		Add(new Binding
		{
			Key = "json:iteminfo:ItemInfo",
			DisplayName = "Item Categories",
			Kind = BindingKind.ItemCategories,
			Scope = BindingScope.Json,
			EditsFiles = true,
			Options = ItemPrefabNames,
			KeyOptions = BossKeyOptions,
			Tooltip = () => QuickConfigTooltip.Text("iteminfo.json: ItemInfo", "Which items belong to each equipment category and which boss must be dead before they can drop (Item Drop Limits). 'none' means ungated. Note: with Auto Add Equipment on, every item the game still has is re-added to its category on the next world load, so removing one only sticks while Auto Add Equipment is off, or for items that no longer exist."),
			Get = (StagedConfig staged) => staged.Get("json:iteminfo:ItemInfo", new ItemCategoriesValue()),
			Set = (StagedConfig staged, object value) =>
			{
				if (value is ItemCategoriesValue value2)
				{
					staged.Set("json:iteminfo:ItemInfo", value2);
				}
			},
			Validate = (StagedConfig staged) =>
			{
				ItemCategoriesValue itemCategoriesValue = staged.Get("json:iteminfo:ItemInfo", new ItemCategoriesValue());
				foreach (string category3 in itemCategoriesValue.Categories)
				{
					HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
					foreach (ItemByBossEntry item in itemCategoriesValue.Get(category3) ?? new List<ItemByBossEntry>())
					{
						if (string.IsNullOrWhiteSpace(item.Boss))
						{
							return category3 + ": every item needs a boss key ('none' for ungated).";
						}
						if (string.IsNullOrWhiteSpace(item.Item))
						{
							return category3 + ": every row needs an item name.";
						}
						if (!hashSet.Add(item.Item.Trim()))
						{
							return category3 + " lists '" + item.Item + "' more than once.";
						}
					}
				}
				return (string)null;
			}
		});
	}

	private static ItemCategoriesValue ReadItemCategories(ItemInfoConfig config)
	{
		List<ItemTypeInfo> list = config?.ItemInfo;
		if (list == null)
		{
			return null;
		}
		ItemCategoriesValue itemCategoriesValue = new ItemCategoriesValue();
		foreach (ItemTypeInfo item in list)
		{
			if (item == null || string.IsNullOrEmpty(item.Type) || itemCategoriesValue.Entries.ContainsKey(item.Type))
			{
				continue;
			}
			List<ItemByBossEntry> list2 = new List<ItemByBossEntry>();
			if (item.ItemsByBoss != null)
			{
				foreach (KeyValuePair<string, List<string>> item2 in item.ItemsByBoss)
				{
					if (item2.Value == null)
					{
						continue;
					}
					foreach (string item3 in item2.Value)
					{
						list2.Add(new ItemByBossEntry
						{
							Boss = item2.Key,
							Item = (item3 ?? "")
						});
					}
				}
			}
			itemCategoriesValue.Categories.Add(item.Type);
			itemCategoriesValue.Entries[item.Type] = list2;
		}
		return itemCategoriesValue;
	}

	private static IList<string> BossKeyOptions(StagedConfig staged)
	{
		List<string> list = new List<string> { "none" };
		try
		{
			foreach (string item in BiomeDataManager.BossKeysInOrder)
			{
				if (!string.IsNullOrEmpty(item) && !list.Contains(item))
				{
					list.Add(item);
				}
			}
		}
		catch (Exception)
		{
		}
		ItemCategoriesValue itemCategoriesValue = staged?.Get<ItemCategoriesValue>("json:iteminfo:ItemInfo");
		if (itemCategoriesValue != null)
		{
			foreach (List<ItemByBossEntry> value in itemCategoriesValue.Entries.Values)
			{
				foreach (ItemByBossEntry item2 in value)
				{
					if (!string.IsNullOrEmpty(item2.Boss) && !list.Contains(item2.Boss))
					{
						list.Add(item2.Boss);
					}
				}
			}
		}
		return list;
	}

	private static float[][] GetTable(MagicEffectsCountConfig config, ItemRarity rarity)
	{
		if (config != null)
		{
			return TableFor(rarity, config.Magic, config.Rare, config.Epic, config.Legendary, config.Mythic, config.Ancient);
		}
		return null;
	}

	private static float[][] GetTable(SocketCountsConfig config, ItemRarity rarity)
	{
		if (config != null)
		{
			return TableFor(rarity, config.Magic, config.Rare, config.Epic, config.Legendary, config.Mythic, config.Ancient);
		}
		return null;
	}

	private static float[][] TableFor(ItemRarity rarity, float[][] magic, float[][] rare, float[][] epic, float[][] legendary, float[][] mythic, float[][] ancient)
	{
		return rarity switch
		{
			ItemRarity.Magic => magic,
			ItemRarity.Rare => rare,
			ItemRarity.Epic => epic,
			ItemRarity.Legendary => legendary,
			ItemRarity.Mythic => mythic,
			ItemRarity.Ancient => ancient,
			_ => null,
		};
	}

	private static int? FeatureLevel(Dictionary<EnchantingFeature, int> levels, EnchantingFeature feature)
	{
		if (levels == null)
		{
			return null;
		}
		if (!levels.TryGetValue(feature, out var value))
		{
			return null;
		}
		return value;
	}

	private static string FeatureLevelError(StagedConfig staged, EnchantingFeature feature, string defaultKey, string maxKey)
	{
		int num = staged.Get(defaultKey, 0);
		int num2 = staged.Get(maxKey, 0);
		if (num > num2)
		{
			return EpicText.Format("mod_epicloot_quick_invalid_level", QuickConfigureTool.L(EnchantingTableUpgrades.GetFeatureName(feature)));
		}
		return null;
	}

	private static float? ShardGlobal(string name)
	{
		Dictionary<string, float> dictionary = Shards.GetCFG()?.Global?.Values;
		if (dictionary == null || !dictionary.TryGetValue(name, out var value))
		{
			return null;
		}
		return value;
	}

	private static string DropMixReadout(StagedConfig staged)
	{
		float num = staged.Get("ItemDropRatio", 0f);
		float num2 = staged.Get("ShardStoneDropRatio", 0f);
		float num3 = staged.Get("ItemsUnidentifiedDropRatio", 0f);
		float num4 = staged.Get("MaterialsDropRatio", 0f);
		float num5 = num + num2 + num3 + num4;
		if (num5 <= 0f)
		{
			return "All four weights are 0: every drop falls back to a normal item.";
		}
		return "Of each drop: " + Percent(num / num5) + " items, " + Percent(num2 / num5) + " shard stones, " + Percent(num3 / num5) + " unidentified, " + Percent(num4 / num5) + " materials";
	}

	private static string SetUniqueMixReadout(StagedConfig staged)
	{
		float num = staged.Get("SetItemDropChance", 0f);
		float num2 = (1f - num) * staged.Get("UniqueItemDropChance", 0f);
		return "Of Legendary and higher items: " + PercentTenths(num) + " set, " + PercentTenths(num2) + " unique, " + PercentTenths(1f - num - num2) + " plain";
	}

	private static string DropWeightTooltip(ConfigEntry<float> entry, string name)
	{
		return QuickConfigTooltip.Text(name, entry.Description?.Description?.Replace(" Drop Ratio", " Drop Weight"));
	}

	private static string Percent(float share)
	{
		return Mathf.RoundToInt(share * 100f) + "%";
	}

	private static string PercentTenths(float share)
	{
		return (share * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%";
	}

	internal static IList<string> HotkeyNames()
	{
		if (hotkeyNames != null)
		{
			return hotkeyNames;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		string[] names = Enum.GetNames(typeof(KeyCode));
		foreach (string text in names)
		{
			hashSet.Add(text.ToLowerInvariant());
		}
		names = new string[71]
		{
			"left shift", "right shift", "left ctrl", "right ctrl", "left alt", "right alt", "left cmd", "right cmd", "page up", "page down",
			"caps lock", "num lock", "scroll lock", "enter", "return", "tab", "backspace", "delete", "insert", "home",
			"end", "up", "down", "left", "right", "space", "escape", "0", "1", "2",
			"3", "4", "5", "6", "7", "8", "9", "[0]", "[1]", "[2]",
			"[3]", "[4]", "[5]", "[6]", "[7]", "[8]", "[9]", "[+]", "[-]", "[*]",
			"[/]", "[.]", "[=]", "-", "=", "[", "]", ";", "'", ",",
			".", "/", "\\", "`", "mouse 0", "mouse 1", "mouse 2", "mouse 3", "mouse 4", "mouse 5",
			"mouse 6"
		};
		foreach (string item in names)
		{
			hashSet.Add(item);
		}
		for (int j = 0; j < 20; j++)
		{
			hashSet.Add($"joystick button {j}");
		}
		hotkeyNames = (from name in hashSet.Where(IsValidHotkey)
			orderby name.Length
			select name).ThenBy((string name) => name, StringComparer.Ordinal).ToList();
		return hotkeyNames;
	}

	internal static bool IsValidHotkey(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return false;
		}
		try
		{
			Input.GetKey(name);
			return true;
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static IList<string> ItemPrefabNames()
	{
		if (ObjectDB.instance == null || ObjectDB.instance.m_items == null)
		{
			return null;
		}
		return (from go in ObjectDB.instance.m_items
			where go != null
			select go.name).Distinct().OrderBy((string name) => name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private static string JsonPath(string key)
	{
		string[] array = key.Split(new char[1] { ':' }, 3);
		if (array.Length != 3)
		{
			return key;
		}
		return array[2];
	}

	private static string JsonTooltipKey(string key)
	{
		string[] array = key.Split(new char[1] { ':' }, 3);
		if (array.Length != 3)
		{
			return key;
		}
		return array[1] + ".json: " + array[2];
	}

	internal static float ToFloat(object value, float fallback)
	{
		try
		{
			float result;
			if (value is float num)
			{
				result = num;
			}
			else if (value is double num2)
			{
				result = (float)num2;
			}
			else if (value is int num3)
			{
				result = num3;
			}
			else if (value is string text)
			{
				result = (float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) ? result2 : fallback);
			}
			else
			{
				result = Convert.ToSingle(value, CultureInfo.InvariantCulture);
			}
			return result;
		}
		catch (Exception)
		{
			return fallback;
		}
	}

	internal static int ToInt(object value, int fallback)
	{
		try
		{
			int result;
			if (value is int num)
			{
				result = num;
			}
			else if (value is float f)
			{
				result = Mathf.RoundToInt(f);
			}
			else if (value is double a)
			{
				result = (int)Math.Round(a);
			}
			else if (value is string text)
			{
				if (int.TryParse(text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
				{
					result = result2;
				}
				else
				{
					result = (float.TryParse(text.Trim().Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var result3) ? Mathf.RoundToInt(result3) : fallback);
				}
			}
			else
			{
				result = Convert.ToInt32(value, CultureInfo.InvariantCulture);
			}
			return result;
		}
		catch (Exception)
		{
			return fallback;
		}
	}

	internal static float Snap(float value, float min, float max, float step)
	{
		if (float.IsNaN(value) || float.IsInfinity(value))
		{
			value = min;
		}
		if (step > 0f)
		{
			value = Mathf.Round(value / step) * step;
			value = (float)Math.Round(value, StepDecimals(step));
		}
		return Mathf.Clamp(value, min, max);
	}

	internal static int StepDecimals(float step)
	{
		if (step <= 0f)
		{
			return 3;
		}
		int i = 0;
		double num = step;
		for (; i < 6; i++)
		{
			if (!(Math.Abs(num - Math.Round(num)) > 1E-06))
			{
				break;
			}
			num *= 10.0;
		}
		return i;
	}

	internal static string FormatFloat(float value, float step)
	{
		return value.ToString("F" + StepDecimals(step), CultureInfo.InvariantCulture);
	}

	private static string NormalizeColor(string text)
	{
		string text2 = (text ?? "").Trim();
		if (text2.StartsWith("#"))
		{
			return text2;
		}
		foreach (string key in EpicLoot.MagicItemColors.Keys)
		{
			if (string.Equals(key, text2, StringComparison.OrdinalIgnoreCase))
			{
				return key;
			}
		}
		return text2;
	}

	private static string ColorError(string value, bool hexOnly, string label)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return label + " must not be empty.";
		}
		if (value.StartsWith("#"))
		{
			if (!ColorUtility.TryParseHtmlString(value, out var _))
			{
				return label + ": '" + value + "' is not a valid #hex colour.";
			}
			return null;
		}
		if (hexOnly)
		{
			return label + " must be a #hex colour, for example #26ffff.";
		}
		if (EpicLoot.MagicItemColors.ContainsKey(value))
		{
			return null;
		}
		return label + ": '" + value + "' is neither a colour name (" + string.Join(", ", EpicLoot.MagicItemColors.Keys) + ") nor a #hex colour.";
	}

	internal static Color? ParseColor(string value)
	{
		if (string.IsNullOrWhiteSpace(value))
		{
			return null;
		}
		string text;
		if (value.StartsWith("#"))
		{
			text = value;
		}
		else
		{
			text = (EpicLoot.MagicItemColors.TryGetValue(value, out var value2) ? value2 : null);
		}
		if (text != null && ColorUtility.TryParseHtmlString(text, out var color))
		{
			return color;
		}
		return null;
	}
}
