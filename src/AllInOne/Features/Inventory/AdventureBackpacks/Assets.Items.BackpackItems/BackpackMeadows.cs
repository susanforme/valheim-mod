using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Assets.Items.BackpackItems;

internal class BackpackMeadows : BackpackItem
{
	public BackpackMeadows(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.Workbench, 2);
			base.Item.MaximumRequiredStationLevel = 3;
			AddRecipeIngredient("CapeDeerHide", 1);
			AddRecipeIngredient("DeerHide", 8);
			AddRecipeIngredient("BoneFragments", 2);
			AddUpgradeIngredient("LeatherScraps", 5);
			AddUpgradeIngredient("DeerHide", 3);
			AddUpgraderIngredient("Upgrader0Armor");
			base.Item.DropsFrom.Add("Greyling", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Eikthyr", 0.04f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.Meadows);
		RegisterBackpackSize(1, 3, 1);
		RegisterBackpackSize(2, 4, 1);
		RegisterBackpackSize(3, 5, 1);
		RegisterBackpackSize(4, 6, 1);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(5);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.Meadows) != BackpackBiomes.None && EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
		{
			EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.Meadows, 3);
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
