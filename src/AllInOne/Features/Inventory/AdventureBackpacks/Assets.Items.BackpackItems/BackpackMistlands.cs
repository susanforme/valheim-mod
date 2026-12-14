using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Assets.Items.BackpackItems;

internal class BackpackMistlands : BackpackItem
{
	public BackpackMistlands(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.BlackForge, 1);
			base.Item.MaximumRequiredStationLevel = 2;
			AddRecipeIngredient("CapeFeather", 1);
			AddRecipeIngredient("ScaleHide", 5);
			AddRecipeIngredient("Eitr", 10);
			AddUpgradeIngredient("ScaleHide", 4);
			AddUpgradeIngredient("Eitr", 2);
			AddUpgradeIngredient("Softtissue", 5);
			AddUpgraderIngredient("Upgrader5Armor");
			base.Item.DropsFrom.Add("Dverger", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("DvergerMage", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("DvergerMageFire", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("DvergerMageIce", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("DvergerMageSupport", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("SeekerQueen", 0.08f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.Mistlands);
		RegisterBackpackSize(1, 8, 2);
		RegisterBackpackSize(2, 5, 4);
		RegisterBackpackSize(3, 6, 4);
		RegisterBackpackSize(4, 7, 4);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(30);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.Mistlands) != BackpackBiomes.None)
		{
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FeatherFall))
			{
				EffectsFactory.EffectList[BackpackEffect.FeatherFall].RegisterEffectBiomeQuality(BackpackBiomes.Mistlands, 3);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.Demister))
			{
				EffectsFactory.EffectList[BackpackEffect.Demister].RegisterEffectBiomeQuality(BackpackBiomes.Mistlands, 2);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FrostResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.FrostResistance].RegisterEffectBiomeQuality(BackpackBiomes.Mistlands, 2);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.Mistlands, 1);
			}
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
