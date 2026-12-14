using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Assets.Items.BackpackItems;

internal class BackpackBlackForest : BackpackItem
{
	public BackpackBlackForest(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.Forge, 1);
			base.Item.MaximumRequiredStationLevel = 3;
			AddRecipeIngredient("CapeTrollHide", 1);
			AddRecipeIngredient("Copper", 5);
			AddUpgradeIngredient("TrollHide", 3);
			AddUpgradeIngredient("Bronze", 3);
			AddUpgraderIngredient("Upgrader1Armor");
			base.Item.DropsFrom.Add("Greydwarf", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Greydwarf_Elite", 0.004f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Greydwarf_Shaman", 0.004f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Troll", 0.01f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Bjorn", 0.04f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("gd_king", 0.08f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.BlackForest);
		RegisterBackpackSize(1, 3, 2);
		RegisterBackpackSize(2, 4, 2);
		RegisterBackpackSize(3, 5, 2);
		RegisterBackpackSize(4, 6, 2);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(10);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.BlackForest) != BackpackBiomes.None)
		{
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.BlackForest, 1);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.TrollArmor))
			{
				EffectsFactory.EffectList[BackpackEffect.TrollArmor].RegisterEffectBiomeQuality(BackpackBiomes.BlackForest, 2);
			}
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
