using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.GatedItemType;
using EpicLoot.General;
using JetBrains.Annotations;
using Newtonsoft.Json;

namespace EpicLoot;

[Serializable]
public class MagicItemEffectRequirements
{
	public bool NoRoll;

	public bool ExclusiveSelf = true;

	public List<string> ExclusiveEffectTypes = new List<string>();

	public List<string> MustHaveEffectTypes = new List<string>();

	public List<string> AllowedItemTypes = new List<string>();

	public List<string> ExcludedItemTypes = new List<string>();

	public List<ItemRarity> AllowedRarities = new List<ItemRarity>();

	public List<ItemRarity> ExcludedRarities = new List<ItemRarity>();

	public List<Skills.SkillType> AllowedSkillTypes = new List<Skills.SkillType>();

	public List<Skills.SkillType> ExcludedSkillTypes = new List<Skills.SkillType>();

	public List<string> AllowedItemNames = new List<string>();

	public List<string> ExcludedItemNames = new List<string>();

	[JsonConverter(typeof(StaffRoleListConverter))]
	public List<StaffRole> AllowedStaffRoles = new List<StaffRole>();

	public bool? ItemHasPhysicalDamage;

	public bool? ItemHasElementalDamage;

	public bool? ItemHasNonSpiritElementalDamage;

	public bool? ItemHasChopDamage;

	public bool? ItemHasBluntDamage;

	public bool? ItemHasSlashDamage;

	public bool? ItemHasPierceDamage;

	public bool? ItemUsesDurability;

	public bool? ItemHasNegativeMovementSpeedModifier;

	public bool? ItemHasBlockPower;

	public bool? ItemHasParryPower;

	public bool? ItemHasNoParryPower;

	public bool? ItemHasArmor;

	public bool? ItemHasBackstabBonus;

	public bool? ItemUsesStaminaOnAttack;

	public bool? ItemUsesEitrOnAttack;

	public bool? ItemUsesHealthOnAttack;

	public bool? ItemUsesDrawStaminaOnAttack;

	public bool? ItemGivesAdrenaline;

	public bool? ItemHasAdrenaline;

	public List<string> CustomFlags;

	public List<string> ExternalRequirements;

	public bool AllowByItemType([NotNull] ItemDrop.ItemData itemData)
	{
		if (AllowedItemTypes == null)
		{
			return true;
		}
		if (AllowedItemTypes.Count == 0)
		{
			return true;
		}
		if (AllowedByItemInfoType(itemData))
		{
			return true;
		}
		if ((itemData.m_shared.m_skillType == Skills.SkillType.BloodMagic || itemData.m_shared.m_skillType == Skills.SkillType.ElementalMagic) && AllowedItemTypes.Contains("Staff"))
		{
			return true;
		}
		return AllowedItemTypes.Contains(itemData.m_shared.m_itemType.ToString());
	}

	public bool AllowedByItemInfoType(ItemDrop.ItemData itemData)
	{
		if (ItemTypeClassifier.TryGetConfiguredType(itemData, out var type))
		{
			return AllowedItemTypes.Contains(type);
		}
		return false;
	}

	public bool ExcludeByItemType([NotNull] ItemDrop.ItemData itemData)
	{
		if (ExcludedItemTypes == null)
		{
			return false;
		}
		if (ExcludedItemTypes.Count == 0)
		{
			return false;
		}
		if (ExcludedByItemInfoType(itemData))
		{
			return true;
		}
		if ((itemData.m_shared.m_skillType == Skills.SkillType.BloodMagic || itemData.m_shared.m_skillType == Skills.SkillType.ElementalMagic) && ExcludedItemTypes.Contains("Staff"))
		{
			return true;
		}
		return ExcludedItemTypes.Contains(itemData.m_shared.m_itemType.ToString());
	}

	public bool ExcludedByItemInfoType(ItemDrop.ItemData itemData)
	{
		if (ItemTypeClassifier.TryGetConfiguredType(itemData, out var type))
		{
			return ExcludedItemTypes.Contains(type);
		}
		return false;
	}

	public static bool EffectsExclude(string effectType, string otherType)
	{
		if (effectType == null || otherType == null || effectType == otherType)
		{
			return false;
		}
		if (!ListsAsExclusive(effectType, otherType))
		{
			return ListsAsExclusive(otherType, effectType);
		}
		return true;
	}

	public static string FindEffectExcluding(IEnumerable<MagicItemEffect> effects, string effectType)
	{
		if (effectType == null || effects == null)
		{
			return null;
		}
		foreach (MagicItemEffect effect in effects)
		{
			if (effect != null && effect.EffectType != effectType && ListsAsExclusive(effect.EffectType, effectType))
			{
				return effect.EffectType;
			}
		}
		return null;
	}

	private static bool ListsAsExclusive(string effectType, string listedType)
	{
		if (MagicItemEffectDefinitions.TryGet(effectType, out var effectDef))
		{
			MagicItemEffectRequirements requirements = effectDef.Requirements;
			if (requirements == null)
			{
				return false;
			}
			return requirements.ExclusiveEffectTypes?.Contains(listedType) == true;
		}
		return false;
	}

	public bool CheckRequirements([NotNull] ItemDrop.ItemData itemData, [NotNull] MagicItem magicItem, string magicEffectType = null, bool checklootroll = true, bool checkaugmentroll = false, bool checkruneroll = false, bool checkItemTypeGating = true)
	{
		RequirementFailure failure;
		string conflictEffectType;
		return CheckRequirements(itemData, magicItem, out failure, out conflictEffectType, magicEffectType, checklootroll, checkaugmentroll, checkruneroll, checkItemTypeGating);
	}

	public bool CheckRequirements([NotNull] ItemDrop.ItemData itemData, [NotNull] MagicItem magicItem, out RequirementFailure failure, out string conflictEffectType, string magicEffectType = null, bool checklootroll = true, bool checkaugmentroll = false, bool checkruneroll = false, bool checkItemTypeGating = true, ICollection<string> socketedEffectTypes = null)
	{
		failure = RequirementFailure.Other;
		conflictEffectType = null;
		if (checklootroll && NoRoll)
		{
			failure = RequirementFailure.NoRoll;
			return false;
		}
		string text = ExclusiveEffectTypes?.FirstOrDefault((string t) => t != magicEffectType && magicItem.HasEffect(t)) ?? FindEffectExcluding(magicItem.Effects, magicEffectType);
		if (text != null)
		{
			failure = RequirementFailure.ConflictingEffect;
			conflictEffectType = text;
			return false;
		}
		if (!ExclusiveSelf)
		{
			List<string> exclusiveEffectTypes = ExclusiveEffectTypes;
			if (exclusiveEffectTypes == null || !exclusiveEffectTypes.Contains(magicEffectType))
			{
				goto IL_00b7;
			}
		}
		if (magicItem.HasEffect(magicEffectType))
		{
			failure = RequirementFailure.ConflictingEffect;
			conflictEffectType = magicEffectType;
			return false;
		}
		goto IL_00b7;
		IL_00b7:
		List<string> mustHaveEffectTypes = MustHaveEffectTypes;
		if (mustHaveEffectTypes != null && mustHaveEffectTypes.Count > 0)
		{
			foreach (string mustHaveEffectType in MustHaveEffectTypes)
			{
				if ((!mustHaveEffectType.Equals("Throwable", StringComparison.InvariantCultureIgnoreCase) || itemData.m_shared.m_skillType != Skills.SkillType.Spears) && !magicItem.HasEffect(mustHaveEffectType) && (socketedEffectTypes == null || !socketedEffectTypes.Contains(mustHaveEffectType)))
				{
					failure = RequirementFailure.MissingRequiredEffect;
					return false;
				}
			}
		}
		if (checkItemTypeGating && !CheckItemTypeRequirements(itemData, magicItem, out failure))
		{
			return false;
		}
		if (!API.CheckMagicEffectExternalRequirements(ExternalRequirements, itemData, magicItem, magicEffectType, checklootroll, checkaugmentroll, checkruneroll))
		{
			failure = RequirementFailure.Other;
			return false;
		}
		failure = RequirementFailure.None;
		return true;
	}

	private bool CheckItemTypeRequirements([NotNull] ItemDrop.ItemData itemData, [NotNull] MagicItem magicItem, out RequirementFailure failure)
	{
		failure = RequirementFailure.Other;
		if (!AllowByItemType(itemData))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		if (ExcludeByItemType(itemData))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		List<ItemRarity> allowedRarities = AllowedRarities;
		if (allowedRarities != null && allowedRarities.Count > 0 && !AllowedRarities.Contains(magicItem.Rarity))
		{
			failure = RequirementFailure.RarityNotAllowed;
			return false;
		}
		List<ItemRarity> excludedRarities = ExcludedRarities;
		if (excludedRarities != null && excludedRarities.Count > 0 && ExcludedRarities.Contains(magicItem.Rarity))
		{
			failure = RequirementFailure.RarityNotAllowed;
			return false;
		}
		List<Skills.SkillType> allowedSkillTypes = AllowedSkillTypes;
		if (allowedSkillTypes != null && allowedSkillTypes.Count > 0 && !AllowedSkillTypes.Contains(itemData.m_shared.m_skillType))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		List<Skills.SkillType> excludedSkillTypes = ExcludedSkillTypes;
		if (excludedSkillTypes != null && excludedSkillTypes.Count > 0 && ExcludedSkillTypes.Contains(itemData.m_shared.m_skillType))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		List<string> allowedItemNames = AllowedItemNames;
		if (allowedItemNames != null && allowedItemNames.Count > 0 && !AllowedItemNames.Contains(itemData.m_shared.m_name) && !AllowedItemNames.Contains(itemData.m_dropPrefab?.name))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		List<string> excludedItemNames = ExcludedItemNames;
		if (excludedItemNames != null && excludedItemNames.Count > 0 && (ExcludedItemNames.Contains(itemData.m_shared.m_name) || ExcludedItemNames.Contains(itemData.m_dropPrefab?.name)))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		List<StaffRole> allowedStaffRoles = AllowedStaffRoles;
		if (allowedStaffRoles != null && allowedStaffRoles.Count > 0 && StaffRoles.IsStaff(itemData) && !StaffRoles.HasAnyRole(itemData, AllowedStaffRoles))
		{
			failure = RequirementFailure.ItemTypeNotAllowed;
			return false;
		}
		if (ItemHasPhysicalDamage.HasValue && ItemHasPhysicalDamage == itemData.m_shared.m_damages.GetTotalPhysicalDamage() <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasElementalDamage.HasValue && ItemHasElementalDamage == !itemData.EpicLootHasElementalDamage())
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasNonSpiritElementalDamage.HasValue && ItemHasNonSpiritElementalDamage == !HasNonSpiritElementalDamage(itemData))
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasChopDamage.HasValue && ItemHasChopDamage == itemData.m_shared.m_damages.m_chop <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasBluntDamage.HasValue && ItemHasBluntDamage == itemData.m_shared.m_damages.m_blunt <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasSlashDamage.HasValue && ItemHasSlashDamage == itemData.m_shared.m_damages.m_slash <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasPierceDamage.HasValue && ItemHasPierceDamage == itemData.m_shared.m_damages.m_pierce <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemUsesDurability.HasValue && ItemUsesDurability == !itemData.m_shared.m_useDurability)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasNegativeMovementSpeedModifier.HasValue && ItemHasNegativeMovementSpeedModifier == itemData.m_shared.m_movementModifier >= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasBlockPower.HasValue && ItemHasBlockPower == itemData.m_shared.m_blockPower <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasParryPower.HasValue && ItemHasParryPower == itemData.m_shared.m_timedBlockBonus <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasNoParryPower.HasValue && ItemHasNoParryPower == itemData.m_shared.m_timedBlockBonus > 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasArmor.HasValue && ItemHasArmor == (itemData.m_shared.m_armor <= 0f || !IsArmorType(itemData.m_shared.m_itemType)))
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemHasBackstabBonus.HasValue && ItemHasBackstabBonus == itemData.m_shared.m_backstabBonus <= 0f)
		{
			failure = RequirementFailure.ItemPropertyMismatch;
			return false;
		}
		if (ItemUsesStaminaOnAttack.HasValue)
		{
			bool flag = itemData.m_shared.m_attack.m_attackStamina > 0f || itemData.m_shared.m_secondaryAttack.m_attackStamina > 0f;
			if (ItemUsesStaminaOnAttack.Value != flag)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		if (ItemUsesEitrOnAttack.HasValue)
		{
			bool flag2 = itemData.m_shared.m_attack.m_attackEitr > 0f || itemData.m_shared.m_attack.m_drawEitrDrain > 0f || itemData.m_shared.m_attack.m_reloadEitrDrain > 0f || itemData.m_shared.m_secondaryAttack.m_attackEitr > 0f || itemData.m_shared.m_secondaryAttack.m_drawEitrDrain > 0f || itemData.m_shared.m_secondaryAttack.m_reloadEitrDrain > 0f;
			if (ItemUsesEitrOnAttack.Value != flag2)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		if (ItemUsesHealthOnAttack.HasValue)
		{
			bool flag3 = itemData.m_shared.m_attack.m_attackHealth > 0f || itemData.m_shared.m_secondaryAttack.m_attackHealth > 0f || itemData.m_shared.m_attack.m_attackHealthPercentage > 0f || itemData.m_shared.m_secondaryAttack.m_attackHealthPercentage > 0f || itemData.HasMagicEffect(MagicEffectType.Bloodlust, includeSocketed: false);
			if (ItemUsesHealthOnAttack.Value != flag3)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		if (ItemUsesDrawStaminaOnAttack.HasValue)
		{
			bool flag4 = itemData.m_shared.m_attack.m_drawStaminaDrain > 0f || itemData.m_shared.m_secondaryAttack.m_drawStaminaDrain > 0f;
			if (ItemUsesDrawStaminaOnAttack.Value != flag4)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		if (ItemGivesAdrenaline.HasValue)
		{
			bool flag5 = itemData.m_shared.m_attack.m_attackAdrenaline > 1f || itemData.m_shared.m_attack.m_attackUseAdrenaline > 1f || itemData.m_shared.m_secondaryAttack.m_attackAdrenaline > 1f || itemData.m_shared.m_secondaryAttack.m_attackUseAdrenaline > 1f;
			if (ItemGivesAdrenaline.Value != flag5)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		if (ItemHasAdrenaline.HasValue)
		{
			bool flag6 = itemData.m_shared.m_maxAdrenaline > 0f;
			if (ItemHasAdrenaline.Value != flag6)
			{
				failure = RequirementFailure.ItemPropertyMismatch;
				return false;
			}
		}
		failure = RequirementFailure.None;
		return true;
	}

	private static bool HasNonSpiritElementalDamage(ItemDrop.ItemData itemData)
	{
		HitData.DamageTypes damageTypes = (StaffRoles.IsStaff(itemData) ? StaffRoles.GetDealtDamage(itemData) : itemData.m_shared.m_damages);
		return damageTypes.m_fire + damageTypes.m_frost + damageTypes.m_lightning + damageTypes.m_poison > 0f;
	}

	private bool IsArmorType(ItemDrop.ItemData.ItemType type)
	{
		if (type != ItemDrop.ItemData.ItemType.Helmet && type != ItemDrop.ItemData.ItemType.Chest && type != ItemDrop.ItemData.ItemType.Legs)
		{
			return type == ItemDrop.ItemData.ItemType.Shoulder;
		}
		return true;
	}
}
