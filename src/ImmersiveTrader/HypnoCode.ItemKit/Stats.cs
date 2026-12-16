using System;
using System.Collections.Generic;
using System.Reflection;

namespace HypnoCode.ItemKit;

internal static class Stats
{
	internal static List<HitData.DamageModPair> Mods(Dictionary<string, string> names)
	{
		List<HitData.DamageModPair> list = new List<HitData.DamageModPair>();
		foreach (KeyValuePair<string, string> name in names)
		{
			if (!Enum.TryParse<HitData.DamageType>(name.Key, ignoreCase: true, out var result) || !Enum.TryParse<HitData.DamageModifier>(name.Value, ignoreCase: true, out var result2))
			{
				Kit.Warn("unknown resistance " + name.Key + ": " + name.Value);
				continue;
			}
			list.Add(new HitData.DamageModPair
			{
				m_type = result,
				m_modifier = result2
			});
		}
		return list;
	}

	internal static ItemDrop.ItemData.SharedData Copy(ItemDrop.ItemData.SharedData source)
	{
		ItemDrop.ItemData.SharedData sharedData = (ItemDrop.ItemData.SharedData)typeof(object).GetMethod("MemberwiseClone", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(source, null);
		sharedData.m_damageModifiers = new List<HitData.DamageModPair>(source.m_damageModifiers ?? new List<HitData.DamageModPair>());
		return sharedData;
	}

	internal static void Apply(ItemDrop.ItemData.SharedData s, StatsDef d)
	{
		if (d != null)
		{
			if (d.Armor.HasValue)
			{
				s.m_armor = d.Armor.Value;
			}
			if (d.ArmorPerLevel.HasValue)
			{
				s.m_armorPerLevel = d.ArmorPerLevel.Value;
			}
			if (d.Weight.HasValue)
			{
				s.m_weight = d.Weight.Value;
			}
			if (d.Durability.HasValue)
			{
				s.m_maxDurability = d.Durability.Value;
			}
			if (d.DurabilityPerLevel.HasValue)
			{
				s.m_durabilityPerLevel = d.DurabilityPerLevel.Value;
			}
			if (d.Move.HasValue)
			{
				s.m_movementModifier = d.Move.Value;
			}
			if (d.EquipDuration.HasValue)
			{
				s.m_equipDuration = d.EquipDuration.Value;
			}
			if (d.EitrRegen.HasValue)
			{
				s.m_eitrRegenModifier = d.EitrRegen.Value;
			}
			if (d.MaxQuality.HasValue)
			{
				s.m_maxQuality = d.MaxQuality.Value;
			}
			if (d.Value.HasValue)
			{
				s.m_value = d.Value.Value;
			}
			if (d.CanRepair.HasValue)
			{
				s.m_canBeReparied = d.CanRepair.Value;
			}
			if (d.DestroyBroken.HasValue)
			{
				s.m_destroyBroken = d.DestroyBroken.Value;
			}
			if (d.UseDurability.HasValue)
			{
				s.m_useDurability = d.UseDurability.Value;
			}
			if (d.Teleportable.HasValue)
			{
				s.m_teleportable = d.Teleportable.Value;
			}
			if (d.Resist != null)
			{
				s.m_damageModifiers = Mods(d.Resist);
			}
			if (d.HideBeard.HasValue)
			{
				s.m_helmetHideBeard = (d.HideBeard.Value ? ItemDrop.ItemData.HelmetHairType.Hidden : ItemDrop.ItemData.HelmetHairType.Default);
			}
			if (d.NoSet == true)
			{
				s.m_setName = "";
				s.m_setSize = 0;
				s.m_setStatusEffect = null;
			}
		}
	}
}
