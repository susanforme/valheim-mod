using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyDurability
{
	public static float? GetDurabilityFraction(ItemDrop.ItemData item)
	{
		if (!Indestructible.OriginallyUsesDurability(item))
		{
			return null;
		}
		float maxDurability = item.GetMaxDurability();
		return (maxDurability > 0f) ? Mathf.Clamp01(item.m_durability / maxDurability) : 1f;
	}

	public static void SetDurabilityFraction(ItemDrop.ItemData item, float? fraction)
	{
		if (fraction.HasValue && Indestructible.OriginallyUsesDurability(item))
		{
			item.m_durability = fraction.Value * item.GetMaxDurability();
		}
	}
}
