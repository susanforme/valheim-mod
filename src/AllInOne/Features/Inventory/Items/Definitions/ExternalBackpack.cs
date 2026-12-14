using Bags = global::AdventureBackpacks.AdventureBackpacks;
using System.Collections.Generic;
using AdventureBackpacks.API;
using AdventureBackpacks.Assets.Effects;
using AdventureBackpacks.Assets.Factories;
using Vapok.ItemManager;
using UnityEngine;
using Vapok.Common.Managers.StatusEffects;

namespace AllInOne.InventoryFeatures.Items;

internal class ExternalBackpack : BackpackItem
{
	private readonly ABAPI.BackpackDefinition _backpackDefinition;

	private static EffectsBase _setEffectsBase;

	public ExternalBackpack(ABAPI.BackpackDefinition backpackDefinition, GameObject goItem)
		: base(backpackDefinition, goItem)
	{
		_backpackDefinition = backpackDefinition;
		SetupBackpack();
	}

	public ExternalBackpack(ABAPI.BackpackDefinition backpackDefinition)
		: base(backpackDefinition)
	{
		_backpackDefinition = backpackDefinition;
		SetupBackpack();
	}

	public void SetupBackpack()
	{
		RegisterConfigSettings();
		base.Item.Configurable = Configurability.Recipe | Configurability.Drop;
		AssignCraftingTable(_backpackDefinition.CraftingTable, _backpackDefinition.StationLevel);
		base.Item.MaximumRequiredStationLevel = _backpackDefinition.MaxRequiredStationLevel;
		foreach (ABAPI.RecipeIngredient recipeIngredient in _backpackDefinition.RecipeIngredients)
		{
			AddRecipeIngredient(recipeIngredient.ItemPrefabName, recipeIngredient.Quantity);
		}
		foreach (ABAPI.RecipeIngredient upgradeIngredient in _backpackDefinition.UpgradeIngredients)
		{
			AddUpgradeIngredient(upgradeIngredient.ItemPrefabName, upgradeIngredient.Quantity);
		}
		foreach (ABAPI.RecipeIngredient upgraderIngredient in _backpackDefinition.UpgraderIngredients)
		{
			AddUpgraderIngredient(upgraderIngredient.ItemPrefabName, upgraderIngredient.Quantity);
		}
		foreach (ABAPI.DropTarget item in _backpackDefinition.DropsFrom)
		{
			base.Item.DropsFrom.Add(item.Creature, item.Chance, item.Min, item.Max);
		}
		Bags.Waiter.StatusChanged += delegate
		{
			RegisterEffects();
		};
	}

	private void RegisterEffects()
	{
		foreach (KeyValuePair<BackpackBiomes, KeyValuePair<StatusEffect, int>> item in _backpackDefinition.EffectsToApply)
		{
			if (BackpackBiome == null || (BackpackBiome.Value & item.Key) == 0)
			{
				continue;
			}
			foreach (EffectsBase allEffect in EffectsFactory.AllEffects)
			{
				if (allEffect.GetStatusEffect() == null)
				{
					allEffect.LoadStatusEffect();
				}
				if (allEffect.GetStatusEffect().m_name.Equals(item.Value.Key.m_name))
				{
					if (_backpackDefinition.ItemSetStatusEffect != null && _backpackDefinition.ItemSetStatusEffect.m_name.Equals(allEffect.GetStatusEffect().m_name))
					{
						_setEffectsBase = allEffect;
					}
					allEffect.RegisterEffectBiomeQuality(item.Key, item.Value.Value);
				}
			}
		}
	}

	internal sealed override void RegisterConfigSettings()
	{
		RegisterBackpackBiome(_backpackDefinition.BackpackBiome);
		foreach (KeyValuePair<int, Vector2> item in _backpackDefinition.BackpackSizeByQuality)
		{
			RegisterBackpackSize(item.Key, (int)item.Value.x, (int)item.Value.y);
		}
		RegisterStatusEffectInfo();
		RegisterWeightMultiplier(_backpackDefinition.WeightMultiplier);
		RegisterCarryBonus(_backpackDefinition.CarryBonus);
		RegisterArmorPerLevel((_backpackDefinition.ArmorPerLevel <= 0) ? 1 : _backpackDefinition.ArmorPerLevel);
		RegisterSpeedMod(_backpackDefinition.SpeedMod, _backpackDefinition.ScaleSpeedModByQuality);
		RegisterShaderSwap();
	}

	internal override void UpdateStatusEffects(int quality, CustomSE statusEffects, List<HitData.DamageModPair> modifierList, ItemDrop.ItemData itemData)
	{
		itemData.m_shared.m_movementModifier = GetSpeedModifier(quality);
		if (_setEffectsBase != null)
		{
			if (_setEffectsBase.HasActiveStatusEffect(itemData, out var statusEffect))
			{
				itemData.m_shared.m_setStatusEffect = statusEffect;
			}
			else
			{
				itemData.m_shared.m_setStatusEffect = null;
			}
		}
		((SE_Stats)statusEffects.Effect).m_addMaxCarryWeight = CarryBonus.Value * quality;
	}
}
