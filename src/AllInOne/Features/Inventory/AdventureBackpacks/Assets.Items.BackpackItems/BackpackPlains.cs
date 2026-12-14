using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Assets.Items.BackpackItems;

internal class BackpackPlains : BackpackItem
{
	public BackpackPlains(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.Forge, 3);
			base.Item.MaximumRequiredStationLevel = 7;
			AddRecipeIngredient("CapeLox", 1);
			AddRecipeIngredient("Tar", 5);
			AddRecipeIngredient("BlackMetal", 5);
			AddUpgradeIngredient("LoxPelt", 2);
			AddUpgradeIngredient("BlackMetal", 5);
			AddUpgraderIngredient("Upgrader4Armor");
			base.Item.DropsFrom.Add("Goblin", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("GoblinArcher", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("GoblinBrute", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("GoblinShaman", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Unbjorn", 0.02f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("GoblinKing", 0.04f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.Plains);
		RegisterBackpackSize(1, 3, 4);
		RegisterBackpackSize(2, 4, 4);
		RegisterBackpackSize(3, 5, 4);
		RegisterBackpackSize(4, 6, 4);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(25);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.Plains) != BackpackBiomes.None)
		{
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FrostResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.FrostResistance].RegisterEffectBiomeQuality(BackpackBiomes.Plains, 1);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.Plains, 1);
			}
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
