using System;
using System.Collections.Generic;
using Common;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class LegendaryInfo
{
	public string ID;

	public string Name;

	public string Description;

	public List<ItemRarity> Rarities = new List<ItemRarity>();

	public MagicItemEffectRequirements Requirements = new MagicItemEffectRequirements();

	public List<GuaranteedMagicEffect> GuaranteedMagicEffects = new List<GuaranteedMagicEffect>();

	public int GuaranteedEffectCount = -1;

	public Dictionary<ItemRarity, int> GuaranteedEffectCountPerRarity;

	public float SelectionWeight = 1f;

	public string EquipFx;

	public FxAttachMode EquipFxMode = FxAttachMode.Player;

	public List<TextureReplacement> TextureReplacements = new List<TextureReplacement>();

	public bool IsSetItem;

	public bool Enchantable;

	public List<RecipeRequirementConfig> EnchantCost = new List<RecipeRequirementConfig>();
}
