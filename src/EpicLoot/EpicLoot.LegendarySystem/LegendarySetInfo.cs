using System;
using System.Collections.Generic;

namespace EpicLoot.LegendarySystem;

[Serializable]
public class LegendarySetInfo
{
	public string ID;

	public string Name;

	public List<ItemRarity> Rarities = new List<ItemRarity>();

	public List<string> LegendaryIDs = new List<string>();

	public List<SetBonusInfo> SetBonuses = new List<SetBonusInfo>();

	public List<string> FullSetFx = new List<string>();

	public ArmorTintInfo ArmorTint;

	public WeaponGlowInfo WeaponGlow;

	public WeaponGlowInfo HandGlow;

	public DrawArrowInfo DrawArrow;

	public BodyAuraInfo BodyAura;
}
