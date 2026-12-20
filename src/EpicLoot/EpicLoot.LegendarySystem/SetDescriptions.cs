using System.Collections.Generic;
using System.Linq;
using EpicLoot.General;

namespace EpicLoot.LegendarySystem;

public static class SetDescriptions
{
	public static string DescribePieceRequirements(LegendaryInfo piece, out bool furtherRestricted)
	{
		MagicItemEffectRequirements magicItemEffectRequirements = piece?.Requirements;
		furtherRestricted = magicItemEffectRequirements != null && HasFurtherRestrictions(magicItemEffectRequirements);
		if (magicItemEffectRequirements == null)
		{
			return "$mod_epicloot_setrune_anyitem";
		}
		List<string> list = new List<string>();
		List<string> allowedItemTypes = magicItemEffectRequirements.AllowedItemTypes;
		if (allowedItemTypes != null && allowedItemTypes.Count > 0)
		{
			list.Add(string.Join(", ", magicItemEffectRequirements.AllowedItemTypes.Distinct().Select(DescribeItemType)));
		}
		List<string> allowedItemNames = magicItemEffectRequirements.AllowedItemNames;
		if (allowedItemNames != null && allowedItemNames.Count > 0)
		{
			list.Add(string.Join(", ", magicItemEffectRequirements.AllowedItemNames.Distinct().Select(DescribeItemName)));
		}
		List<Skills.SkillType> allowedSkillTypes = magicItemEffectRequirements.AllowedSkillTypes;
		string text = ((allowedSkillTypes != null && allowedSkillTypes.Count > 0) ? string.Join(", ", magicItemEffectRequirements.AllowedSkillTypes.Distinct().Select(DescribeSkill)) : "");
		if (list.Count == 0)
		{
			if (text.Length <= 0)
			{
				return "$mod_epicloot_setrune_anyitem";
			}
			return text;
		}
		string text2 = string.Join(", ", list);
		if (text.Length <= 0)
		{
			return text2;
		}
		return text2 + " (" + text + ")";
	}

	public static string DescribeSetBonus(MagicItemEffectDefinition definition, SetBonusInfo bonus, List<ItemRarity> rarities)
	{
		List<float> values = rarities.Select((ItemRarity r) => SetBonusEvaluator.GetBonusValue(bonus, r)).ToList();
		if (values.Distinct().Count() <= 1)
		{
			return MagicItem.GetEffectText(definition, values.FirstOrDefault());
		}
		string text = string.Join(" / ", rarities.Select((ItemRarity r, int i) => $"<color={EpicLoot.GetRarityColor(r)}>{values[i]:0.#}</color>"));
		return MagicItem.GetEffectTextGeneric(definition, "<b><color=yellow>X</color></b>") + " (X = " + text + ")";
	}

	public static string DescribeSetBonusDetail(MagicItemEffectDefinition definition, float value)
	{
		if (!string.IsNullOrEmpty(definition.Description))
		{
			return MagicItem.GetEffectDescription(definition, value);
		}
		return "";
	}

	public static string DescribeSetBonusDetail(MagicItemEffectDefinition definition, SetBonusInfo bonus, List<ItemRarity> rarities)
	{
		if (string.IsNullOrEmpty(definition.Description))
		{
			return "";
		}
		List<float> list = rarities.Select((ItemRarity r) => SetBonusEvaluator.GetBonusValue(bonus, r)).Distinct().ToList();
		if (list.Count > 1)
		{
			return MagicItem.GetEffectDescriptionGeneric(definition, "<b><color=yellow>X</color></b>");
		}
		return MagicItem.GetEffectDescription(definition, list.FirstOrDefault());
	}

	public static string FormatRarities(IEnumerable<ItemRarity> rarities)
	{
		return string.Join(", ", rarities.Select((ItemRarity r) => "<color=" + EpicLoot.GetRarityColor(r) + ">" + EpicLoot.GetRarityDisplayName(r) + "</color>"));
	}

	private static bool HasFurtherRestrictions(MagicItemEffectRequirements r)
	{
		List<string> excludedItemTypes = r.ExcludedItemTypes;
		if (excludedItemTypes == null || excludedItemTypes.Count <= 0)
		{
			List<Skills.SkillType> excludedSkillTypes = r.ExcludedSkillTypes;
			if (excludedSkillTypes == null || excludedSkillTypes.Count <= 0)
			{
				List<string> excludedItemNames = r.ExcludedItemNames;
				if (excludedItemNames == null || excludedItemNames.Count <= 0)
				{
					List<ItemRarity> allowedRarities = r.AllowedRarities;
					if (allowedRarities == null || allowedRarities.Count <= 0)
					{
						List<ItemRarity> excludedRarities = r.ExcludedRarities;
						if (excludedRarities == null || excludedRarities.Count <= 0)
						{
							List<string> externalRequirements = r.ExternalRequirements;
							if (externalRequirements == null || externalRequirements.Count <= 0)
							{
								List<string> customFlags = r.CustomFlags;
								if (customFlags == null || customFlags.Count <= 0)
								{
									List<StaffRole> allowedStaffRoles = r.AllowedStaffRoles;
									if ((allowedStaffRoles == null || allowedStaffRoles.Count <= 0) && !r.ItemHasPhysicalDamage.HasValue && !r.ItemHasElementalDamage.HasValue && !r.ItemHasNonSpiritElementalDamage.HasValue && !r.ItemHasChopDamage.HasValue && !r.ItemHasBluntDamage.HasValue && !r.ItemHasSlashDamage.HasValue && !r.ItemHasPierceDamage.HasValue && !r.ItemUsesDurability.HasValue && !r.ItemHasNegativeMovementSpeedModifier.HasValue && !r.ItemHasBlockPower.HasValue && !r.ItemHasParryPower.HasValue && !r.ItemHasNoParryPower.HasValue && !r.ItemHasArmor.HasValue && !r.ItemHasBackstabBonus.HasValue && !r.ItemUsesStaminaOnAttack.HasValue && !r.ItemUsesEitrOnAttack.HasValue && !r.ItemUsesHealthOnAttack.HasValue && !r.ItemUsesDrawStaminaOnAttack.HasValue && !r.ItemGivesAdrenaline.HasValue)
									{
										return r.ItemHasAdrenaline.HasValue;
									}
								}
							}
						}
					}
				}
			}
		}
		return true;
	}

	private static string DescribeItemType(string itemType)
	{
		if (!Extensions.TryLocalize("mod_epicloot_itemtype_" + itemType.ToLowerInvariant(), out var localized))
		{
			return itemType;
		}
		return localized;
	}

	private static string DescribeSkill(Skills.SkillType skill)
	{
		if (!Extensions.TryLocalize("skill_" + skill.ToString().ToLowerInvariant(), out var localized))
		{
			return skill.ToString();
		}
		return localized;
	}

	private static string DescribeItemName(string itemName)
	{
		if (string.IsNullOrEmpty(itemName) || itemName.StartsWith("$"))
		{
			return itemName;
		}
		ItemDrop itemDrop = ObjectDB.instance?.GetItemPrefab(itemName)?.GetComponent<ItemDrop>();
		if (!(itemDrop != null))
		{
			return itemName;
		}
		return itemDrop.m_itemData.m_shared.m_name;
	}
}
