using System.Collections.Generic;

namespace HypnoCode.ItemKit;

internal sealed class StatsDef
{
	public float? Armor;

	public float? ArmorPerLevel;

	public float? Weight;

	public float? Durability;

	public float? DurabilityPerLevel;

	public float? Move;

	public float? EquipDuration;

	public float? EitrRegen;

	public int? MaxQuality;

	public int? Value;

	public bool? CanRepair;

	public bool? DestroyBroken;

	public bool? UseDurability;

	public bool? Teleportable;

	public bool? NoSet;

	public bool? HideBeard;

	public Dictionary<string, string> Resist;
}
