using System;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class GuaranteedMagicEffect
{
	public string Type;

	public MagicItemEffectDefinition.ValueDef Values;

	public MagicItemEffectDefinition.ValuesPerRarityDef ValuesPerRarity;
}
