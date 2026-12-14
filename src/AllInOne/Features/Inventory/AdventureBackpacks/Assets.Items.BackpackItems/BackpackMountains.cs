using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using Vapok.Common.Managers.StatusEffects;

namespace AdventureBackpacks.Assets.Items.BackpackItems;

internal class BackpackMountains : BackpackItem
{
	public BackpackMountains(string assetName, string prefabName, string itemName)
		: base(assetName, prefabName, itemName)
	{
		RegisterConfigSettings();
		if (base.Item != null)
		{
			base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
			AssignCraftingTable(CraftingTable.Forge, 3);
			base.Item.MaximumRequiredStationLevel = 7;
			AddRecipeIngredient("CapeWolf", 1);
			AddRecipeIngredient("WolfHairBundle", 10);
			AddUpgradeIngredient("WolfPelt", 5);
			AddUpgradeIngredient("Silver", 5);
			AddUpgraderIngredient("Upgrader3Armor");
			base.Item.DropsFrom.Add("Fenring_Cultist", 0.002f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Ulv", 0.001f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Fenring", 0.008f, 1, null, levelMultiplier: true, dontScale: true);
			base.Item.DropsFrom.Add("Dragon", 0.04f, 1, null, levelMultiplier: true, dontScale: true);
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(BackpackBiomes.Mountains);
		RegisterBackpackSize(1, 3);
		RegisterBackpackSize(2, 4);
		RegisterBackpackSize(3, 5);
		RegisterBackpackSize(4);
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier();
		RegisterCarryBonus(20);
		RegisterArmorPerLevel();
		RegisterSpeedMod();
		if (BackpackBiome != null && (BackpackBiome.Value & BackpackBiomes.Mountains) != BackpackBiomes.None)
		{
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FeatherFall))
			{
				EffectsFactory.EffectList[BackpackEffect.FeatherFall].RegisterEffectBiomeQuality(BackpackBiomes.Mountains, 4);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.FrostResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.FrostResistance].RegisterEffectBiomeQuality(BackpackBiomes.Mountains, 1);
			}
			if (EffectsFactory.EffectList.ContainsKey(BackpackEffect.ColdResistance))
			{
				EffectsFactory.EffectList[BackpackEffect.ColdResistance].RegisterEffectBiomeQuality(BackpackBiomes.Mountains, 1);
			}
		}
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
