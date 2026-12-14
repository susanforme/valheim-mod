using AdventureBackpacks.Assets;
using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using BepInEx.Configuration;
using Vapok.ItemManager;
using Vapok.Common.Managers.Configuration;
using Vapok.Common.Managers.StatusEffects;

namespace AllInOne.InventoryFeatures.Items;

internal class BackpackDeepNorth : BackpackItem
{
	internal ConfigEntry<string> SecondWindEffect;

	public BackpackDeepNorth(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.BlackForge, 4);
			base.Item.MaximumRequiredStationLevel = 4;
			AddRecipeIngredient("CapeDeepNorth", 1);
			AddRecipeIngredient("MooseHide", 6);
			AddRecipeIngredient("MooseSinew", 2);
			AddRecipeIngredient("FrostCore", 3);
			AddUpgradeIngredient("MooseHide", 3);
			AddUpgradeIngredient("MooseSinew", 1);
			AddUpgradeIngredient("Ice", 10);
			AddUpgraderIngredient("Upgrader7Armor");
			base.Item.DropsFrom.Add("Moose", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("JotunWarrior", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("JotunWitch", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("TrollFrost", 0.01f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("FrozenKing", 0.08f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.DeepNorth);
		RegisterBackpackSize(1, 6, 4);
		RegisterBackpackSize(2, 7, 4);
		RegisterBackpackSize(3, 8, 4);
		RegisterBackpackSize(4, 9, 4);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(40);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		RegisterSecondWind();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.DeepNorth) != BackpackBiomes.None)
		{
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FrostResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.FrostResistance].RegisterEffectBiomeQuality(BackpackBiomes.DeepNorth, 1);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.DeepNorth, 1);
			}
		}
	}

	private void RegisterSecondWind()
	{
		ConfigSyncBase.SyncedConfig(base.EnglishSection, "Second Wind Effect", "Potion_stamina_medium", new ConfigDescription(string.Empty, null, new ConfigurationManagerAttributes
		{
			Category = base.LocalizedCategory,
			Order = 12
		}), ref SecondWindEffect);
		if (SecondWindEffect != null)
		{
			SecondWindEffect.SettingChanged += Backpacks.UpdateItemDataConfigValues;
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		ItemDrop.ItemData.SharedData shared = itemData.m_shared;
		shared.m_movementModifier = GetSpeedModifier(quality);
		shared.m_runStaminaModifier = -0.2f;
		shared.m_attackStaminaModifier = ((quality >= 2) ? (-0.2f) : 0f);
		shared.m_homeItemsStaminaModifier = ((quality >= 3) ? (-0.2f) : 0f);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
		shared.m_maxAdrenaline = ((quality >= 4) ? 50f : 0f);
		shared.m_fullAdrenalineSE = null;
		if (quality >= 4 && SecondWindEffect != null && !string.IsNullOrEmpty(SecondWindEffect.Value) && ObjectDB.instance != null)
		{
			StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect(SecondWindEffect.Value.GetStableHashCode());
			if (statusEffect != null)
			{
				shared.m_fullAdrenalineSE = statusEffect;
			}
			else
			{
				base.Log?.Warning("Second Wind: status effect '" + SecondWindEffect.Value + "' not found in ObjectDB.");
			}
		}
	}
}
