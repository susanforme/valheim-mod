using System;
using System.Collections.Generic;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class OffenseTextSection
{
	private class DamageRow
	{
		public string Key;

		public Func<HitData.DamageTypes, float> Get;

		public string AddEffect;

		public bool Physical;

		public bool Combat;
	}

	private class EffectSource
	{
		public float Value;

		public readonly List<string> Names = new List<string>();
	}

	private static readonly DamageRow[] DamageRows = new DamageRow[11]
	{
		new DamageRow
		{
			Key = "$inventory_damage",
			Get = (HitData.DamageTypes x) => x.m_damage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_blunt",
			Get = (HitData.DamageTypes x) => x.m_blunt,
			AddEffect = MagicEffectType.AddBluntDamage,
			Physical = true,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_slash",
			Get = (HitData.DamageTypes x) => x.m_slash,
			AddEffect = MagicEffectType.AddSlashingDamage,
			Physical = true,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_pierce",
			Get = (HitData.DamageTypes x) => x.m_pierce,
			AddEffect = MagicEffectType.AddPiercingDamage,
			Physical = true,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_fire",
			Get = (HitData.DamageTypes x) => x.m_fire,
			AddEffect = MagicEffectType.AddFireDamage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_frost",
			Get = (HitData.DamageTypes x) => x.m_frost,
			AddEffect = MagicEffectType.AddFrostDamage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_lightning",
			Get = (HitData.DamageTypes x) => x.m_lightning,
			AddEffect = MagicEffectType.AddLightningDamage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_poison",
			Get = (HitData.DamageTypes x) => x.m_poison,
			AddEffect = MagicEffectType.AddPoisonDamage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_spirit",
			Get = (HitData.DamageTypes x) => x.m_spirit,
			AddEffect = MagicEffectType.AddSpiritDamage,
			Combat = true
		},
		new DamageRow
		{
			Key = "$inventory_chop",
			Get = (HitData.DamageTypes x) => x.m_chop,
			AddEffect = MagicEffectType.AddSlashingDamage,
			Physical = true
		},
		new DamageRow
		{
			Key = "$inventory_pickaxe",
			Get = (HitData.DamageTypes x) => x.m_pickaxe,
			AddEffect = MagicEffectType.AddPiercingDamage,
			Physical = true
		}
	};

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		List<ItemDrop.ItemData> list = new List<ItemDrop.ItemData>();
		if (IsWeapon(((Humanoid)localPlayer).m_rightItem))
		{
			list.Add(((Humanoid)localPlayer).m_rightItem);
		}
		if (IsWeapon(((Humanoid)localPlayer).m_leftItem))
		{
			list.Add(((Humanoid)localPlayer).m_leftItem);
		}
		if (list.Count == 0)
		{
			return;
		}
		instance.MagicPagesTextArea.Add("");
		instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_offense</size>");
		foreach (ItemDrop.ItemData item in list)
		{
			BuildWeapon(instance, localPlayer, item);
		}
	}

	public static bool IsWeapon(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return false;
		}
		ItemDrop.ItemData.ItemType itemType = item.m_shared.m_itemType;
		if ((uint)(itemType - 3) <= 1u || (uint)(itemType - 14) <= 1u || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return true;
		}
		return false;
	}

	private static void BuildWeapon(MagicPages instance, Player player, ItemDrop.ItemData weapon)
	{
		MagicItem magicItem = weapon.GetMagicItem();
		ItemDrop.ItemData otherWeapon = ((weapon == ((Humanoid)player).m_rightItem) ? ((Humanoid)player).m_leftItem : ((Humanoid)player).m_rightItem);
		Func<ItemDrop.ItemData, bool> include = (ItemDrop.ItemData x) => x != otherWeapon || !IsWeapon(otherWeapon);
		instance.MagicPagesTextArea.Add($"<size={20}>{weapon.GetDecoratedName()}</size>");
		MagicTextTable magicTextTable = CompendiumFormat.AddStatTable(instance);
		AddDamageRows(player, magicTextTable, weapon, magicItem, include);
		AddAttackSpeed(player, magicTextTable);
		AddStagger(player, magicTextTable, weapon, otherWeapon);
		AddLifeSteal(player, magicTextTable, otherWeapon);
		AddLifeAfterKill(player, magicTextTable, otherWeapon);
		AddBackstab(player, magicTextTable, weapon, include);
		AddStamina(player, magicTextTable, weapon, include);
		AddEitr(player, magicTextTable, weapon, include);
		AddHealth(player, magicTextTable, weapon, include);
		AddDrawStamina(player, magicTextTable, weapon, magicItem);
		AddKnockback(player, magicTextTable, weapon, include);
		magicTextTable.Finish();
	}

	private static void AddDamageRows(Player player, MagicTextTable table, ItemDrop.ItemData weapon, MagicItem magicItem, Func<ItemDrop.ItemData, bool> include)
	{
		HitData.DamageTypes damage = weapon.Clone().GetDamage();
		HitData.DamageTypes damageTypes = Measure(weapon, magicItem, null);
		Dictionary<string, EffectSource> dictionary = CollectSources(player, include);
		Dictionary<string, HitData.DamageTypes> dictionary2 = new Dictionary<string, HitData.DamageTypes>();
		foreach (string key in dictionary.Keys)
		{
			HitData.DamageTypes b = Measure(weapon, magicItem, key);
			dictionary2[key] = Diff(damageTypes, b);
		}
		List<DamageRow> shown = new List<DamageRow>();
		DamageRow[] damageRows = DamageRows;
		foreach (DamageRow damageRow in damageRows)
		{
			if (damageRow.Get(damage) > 0.05f || damageRow.Get(damageTypes) > 0.05f)
			{
				shown.Add(damageRow);
			}
		}
		int num = 0;
		float num2 = 0f;
		float num3 = 0f;
		foreach (DamageRow item in shown)
		{
			if (item.Combat)
			{
				num++;
				num2 += item.Get(damage);
				num3 += item.Get(damageTypes);
			}
		}
		foreach (DamageRow item2 in shown)
		{
			float num4 = item2.Get(damage);
			float num5 = item2.Get(damageTypes);
			List<string> detail = ContributionLines(dictionary, dictionary2, item2.Get);
			CompendiumFormat.AddRow(table, item2.Key, CompendiumFormat.Whole(num4), num5 - num4, CompendiumFormat.Whole(num5), detail, (float x) => CompendiumFormat.Signed(x));
		}
		if (num > 1)
		{
			List<string> detail2 = ContributionLines(dictionary, dictionary2, (HitData.DamageTypes x) => CombatSum(x, shown));
			CompendiumFormat.AddRow(table, "$mod_epicloot_offense_totaldamage", CompendiumFormat.Whole(num2), num3 - num2, CompendiumFormat.Whole(num3), detail2, (float x) => CompendiumFormat.Signed(x));
		}
	}

	private static HitData.DamageTypes Measure(ItemDrop.ItemData weapon, MagicItem magicItem, string suppressed)
	{
		PlayerExtensions.SuppressedEffectType = suppressed;
		try
		{
			HitData.DamageTypes damage = weapon.GetDamage();
			if (magicItem != null && suppressed != MagicEffectType.EitrImbueAttack)
			{
				damage.m_spirit += EitrImbueAttack.GetSpiritBonus(magicItem, damage);
			}
			return damage;
		}
		finally
		{
			PlayerExtensions.SuppressedEffectType = null;
		}
	}

	private static Dictionary<string, EffectSource> CollectSources(Player player, Func<ItemDrop.ItemData, bool> include)
	{
		Dictionary<string, EffectSource> sources = new Dictionary<string, EffectSource>();
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			if (!include(item))
			{
				continue;
			}
			foreach (MagicItemEffect effect in item.GetMagicItem().GetEffects(null, includeSocketed: true))
			{
				Add(effect.EffectType, effect.EffectValue, item.GetDecoratedName());
			}
		}
		foreach (LegendarySetProgress item2 in SetBonusEvaluator.GetEquippedSetProgress(player))
		{
			foreach (SetBonusInfo setBonuse in item2.Set.SetBonuses)
			{
				ItemRarity? itemRarity = ((setBonuse.Effect == null) ? ((ItemRarity?)null) : item2.GetTier(setBonuse));
				if (itemRarity.HasValue)
				{
					Add(setBonuse.Effect.Type, SetBonusEvaluator.GetBonusValue(setBonuse, itemRarity.Value), item2.Set.Name);
				}
			}
		}
		return sources;
		void Add(string effectType, float value, string name)
		{
			if (!sources.TryGetValue(effectType, out var value2))
			{
				value2 = new EffectSource();
				sources.Add(effectType, value2);
			}
			value2.Value += value;
			if (!value2.Names.Contains(name))
			{
				value2.Names.Add(name);
			}
		}
	}

	private static List<string> ContributionLines(Dictionary<string, EffectSource> sources, Dictionary<string, HitData.DamageTypes> contributions, Func<HitData.DamageTypes, float> get)
	{
		List<(float, string)> list = new List<(float, string)>();
		foreach (KeyValuePair<string, HitData.DamageTypes> contribution in contributions)
		{
			float num = get(contribution.Value);
			if (!(Mathf.Abs(num) < 0.05f))
			{
				StatSourceLines.MarkShown(contribution.Key);
				EffectSource effectSource = sources[contribution.Key];
				MagicItemEffectDefinition magicItemEffectDefinition = MagicItemEffectDefinitions.Get(contribution.Key);
				string text = ((magicItemEffectDefinition != null) ? MagicItem.GetEffectText(magicItemEffectDefinition, effectSource.Value) : contribution.Key);
				list.Add((num, StatSourceLines.Grey(CompendiumFormat.Signed(num, "0.#") + "  " + text + " (" + string.Join(", ", effectSource.Names) + ")")));
			}
		}
		list.Sort(((float delta, string line) a, (float delta, string line) b) => Mathf.Abs(b.delta).CompareTo(Mathf.Abs(a.delta)));
		return list.ConvertAll(((float delta, string line) x) => x.line);
	}

	private static float CombatSum(HitData.DamageTypes damage, List<DamageRow> rows)
	{
		float num = 0f;
		foreach (DamageRow row in rows)
		{
			if (row.Combat)
			{
				num += row.Get(damage);
			}
		}
		return num;
	}

	private static HitData.DamageTypes Diff(HitData.DamageTypes a, HitData.DamageTypes b)
	{
		return new HitData.DamageTypes
		{
			m_damage = a.m_damage - b.m_damage,
			m_blunt = a.m_blunt - b.m_blunt,
			m_slash = a.m_slash - b.m_slash,
			m_pierce = a.m_pierce - b.m_pierce,
			m_chop = a.m_chop - b.m_chop,
			m_pickaxe = a.m_pickaxe - b.m_pickaxe,
			m_fire = a.m_fire - b.m_fire,
			m_frost = a.m_frost - b.m_frost,
			m_lightning = a.m_lightning - b.m_lightning,
			m_poison = a.m_poison - b.m_poison,
			m_spirit = a.m_spirit - b.m_spirit
		};
	}

	private static void AddAttackSpeed(Player player, MagicTextTable table)
	{
		double speed = 1.0;
		ModifyWithLowHealth.Apply(player, MagicEffectType.ModifyAttackSpeed, (string effect) =>
		{
			speed *= 1.0 + (double)player.GetTotalActiveMagicEffectValue(effect, 0.01f);
		});
		List<string> list = new List<string>();
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyAttackSpeed));
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyAttackSpeedLowHealth));
		float num = (float)speed;
		CompendiumFormat.AddRow(table, "$mod_epicloot_offense_attackspeed", CompendiumFormat.Percent(1f), num - 1f, CompendiumFormat.Percent(num), list, CompendiumFormat.SignedPercent);
	}

	private static void AddStagger(Player player, MagicTextTable table, ItemDrop.ItemData weapon, ItemDrop.ItemData otherWeapon)
	{
		ItemDrop.ItemData ignore = (IsWeapon(otherWeapon) ? otherWeapon : null);
		Func<ItemDrop.ItemData, bool> include = (ItemDrop.ItemData x) => x != ignore;
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDamage, 0.01f, ignore);
		List<string> detail = new List<string>(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyStaggerDamage, include));
		CompendiumFormat.AddRow(table, "$mod_epicloot_offense_staggerdamage", CompendiumFormat.Percent(1f), totalActiveMagicEffectValue, CompendiumFormat.Percent(1f + totalActiveMagicEffectValue), detail, CompendiumFormat.SignedPercent);
		float totalActiveMagicEffectValue2 = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyStaggerDuration, 0.01f);
		List<string> detail2 = new List<string>(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyStaggerDuration));
		CompendiumFormat.AddRow(table, "$mod_epicloot_offense_staggerduration", CompendiumFormat.Percent(1f), totalActiveMagicEffectValue2, CompendiumFormat.Percent(1f + totalActiveMagicEffectValue2), detail2, CompendiumFormat.SignedPercent);
	}

	private static void AddLifeSteal(Player player, MagicTextTable table, ItemDrop.ItemData otherWeapon)
	{
		ItemDrop.ItemData ignore = (IsWeapon(otherWeapon) ? otherWeapon : null);
		Func<ItemDrop.ItemData, bool> include = (ItemDrop.ItemData x) => x != ignore;
		List<string> list = new List<string>();
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.LifeSteal, include));
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.LifeStealLowHealth, include));
		if (list.Count != 0)
		{
			float total = 0f;
			ModifyWithLowHealth.Apply(player, MagicEffectType.LifeSteal, (string effect) =>
			{
				total += player.GetTotalActiveMagicEffectValue(effect, 0.01f, ignore);
			});
			CompendiumFormat.AddRow(table, "$mod_epicloot_offense_lifesteal", CompendiumFormat.Percent(0f), total, CompendiumFormat.Percent(total), list, CompendiumFormat.SignedPercent);
		}
	}

	private static void AddLifeAfterKill(Player player, MagicTextTable table, ItemDrop.ItemData otherWeapon)
	{
		ItemDrop.ItemData ignore = (IsWeapon(otherWeapon) ? otherWeapon : null);
		List<string> list = new List<string>(StatSourceLines.GetMagicSources(player, MagicEffectType.LifeAfterKill, (ItemDrop.ItemData x) => x != ignore));
		if (list.Count != 0)
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.LifeAfterKill, 1f, ignore);
			CompendiumFormat.AddRow(table, "$mod_epicloot_offense_lifeafterkill", CompendiumFormat.OneDecimal(0f), totalActiveMagicEffectValue, CompendiumFormat.OneDecimal(totalActiveMagicEffectValue), list, (float x) => CompendiumFormat.Signed(x, "0.#"));
		}
	}

	private static void AddBackstab(Player player, MagicTextTable table, ItemDrop.ItemData weapon, Func<ItemDrop.ItemData, bool> include)
	{
		float backstabBonus = weapon.m_shared.m_backstabBonus;
		float num = backstabBonus * (1f + WeaponEffect(player, weapon, MagicEffectType.ModifyBackstab));
		List<string> list = new List<string>();
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyBackstab, include));
		CompendiumFormat.AddRow(table, "$item_backstab", CompendiumFormat.Times(backstabBonus), num - backstabBonus, CompendiumFormat.Times(num), list, (float x) => CompendiumFormat.Signed(x, "0.#") + "x");
	}

	private static void AddStamina(Player player, MagicTextTable table, ItemDrop.ItemData weapon, Func<ItemDrop.ItemData, bool> include)
	{
		float attackStamina = weapon.m_shared.m_attack.m_attackStamina;
		bool flag = Bloodlust.HasBloodlust(player, weapon, weapon.m_shared.m_attack);
		if (attackStamina <= 0f && !flag)
		{
			return;
		}
		float num;
		if (flag)
		{
			num = Bloodlust.GetBloodlustStamina();
		}
		else
		{
			num = ModifyAttackCosts.GetEffectPercentage(WeaponEffect(player, weapon, MagicEffectType.ModifyAttackStaminaUse)) * attackStamina;
			if (HasSpellsword(player, weapon))
			{
				num = Spellsword.GetSpellswordAttackStamina(num);
			}
		}
		List<string> list = new List<string>();
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyAttackStaminaUse, include));
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.Bloodlust, include));
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.SpellSword, include));
		CompendiumFormat.AddRow(table, "$item_staminause", CompendiumFormat.OneDecimal(attackStamina), num - attackStamina, CompendiumFormat.OneDecimal(num), list, (float x) => CompendiumFormat.Signed(x, "0.#"), higherIsBetter: false);
	}

	private static void AddEitr(Player player, MagicTextTable table, ItemDrop.ItemData weapon, Func<ItemDrop.ItemData, bool> include)
	{
		float attackEitr = weapon.m_shared.m_attack.m_attackEitr;
		bool flag = HasSpellsword(player, weapon) && !EitrInfusion.IsInfused;
		List<string> list = new List<string>();
		float num;
		if (ConjuredArrows.TryGetShotCost(weapon, out var cost))
		{
			num = cost;
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ConjuredArrows));
		}
		else
		{
			if (attackEitr <= 0f && !flag)
			{
				return;
			}
			float num2 = attackEitr;
			if (flag)
			{
				num2 += Spellsword.GetAdditionalSpellswordAttackEitr(weapon.m_shared.m_attack.m_attackStamina);
			}
			num = ModifyAttackCosts.GetEffectPercentage(WeaponEffect(player, weapon, MagicEffectType.ModifyAttackEitrUse)) * num2;
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyAttackEitrUse, include));
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.SpellSword, include));
		}
		CompendiumFormat.AddRow(table, "$item_eitruse", CompendiumFormat.OneDecimal(attackEitr), num - attackEitr, CompendiumFormat.OneDecimal(num), list, (float x) => CompendiumFormat.Signed(x, "0.#"), higherIsBetter: false);
	}

	private static void AddHealth(Player player, MagicTextTable table, ItemDrop.ItemData weapon, Func<ItemDrop.ItemData, bool> include)
	{
		float attackHealth = weapon.m_shared.m_attack.m_attackHealth;
		bool flag = Bloodlust.HasBloodlust(player, weapon, weapon.m_shared.m_attack);
		if (!(attackHealth <= 0f) || flag)
		{
			float num = (flag ? Bloodlust.GetBloodlustHealth(attackHealth, weapon.m_shared.m_attack.m_attackStamina) : attackHealth);
			float num2 = ModifyAttackCosts.GetEffectPercentage(WeaponEffect(player, weapon, MagicEffectType.ModifyAttackHealthUse)) * num;
			List<string> list = new List<string>();
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyAttackHealthUse, include));
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.Bloodlust, include));
			CompendiumFormat.AddRow(table, "$item_healthuse", CompendiumFormat.OneDecimal(attackHealth), num2 - attackHealth, CompendiumFormat.OneDecimal(num2), list, (float x) => CompendiumFormat.Signed(x, "0.#"), higherIsBetter: false);
		}
	}

	private static void AddDrawStamina(Player player, MagicTextTable table, ItemDrop.ItemData weapon, MagicItem magicItem)
	{
		float drawStaminaDrain = weapon.m_shared.m_attack.m_drawStaminaDrain;
		if (!(drawStaminaDrain <= 0f))
		{
			float num = ModifyAttackCosts.GetEffectPercentage((magicItem?.GetTotalEffectValue(MagicEffectType.ModifyDrawStaminaUse, 0.01f) ?? 0f) + MagicEffectsHelper.GetTotalActiveSetEffectValue(player, MagicEffectType.ModifyDrawStaminaUse, 0.01f)) * drawStaminaDrain;
			List<string> list = new List<string>();
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyDrawStaminaUse, (ItemDrop.ItemData x) => x == weapon));
			CompendiumFormat.AddRow(table, "$item_staminahold", PerSecond(drawStaminaDrain), num - drawStaminaDrain, PerSecond(num), list, (float x) => CompendiumFormat.Signed(x, "0.#"), higherIsBetter: false);
		}
	}

	private static void AddKnockback(Player player, MagicTextTable table, ItemDrop.ItemData weapon, Func<ItemDrop.ItemData, bool> include)
	{
		float attackForce = weapon.m_shared.m_attackForce;
		if (!(attackForce <= 0f))
		{
			float num = attackForce * (1f - Mathf.Clamp01(WeaponEffect(player, weapon, MagicEffectType.CloseQuarter)));
			List<string> list = new List<string>();
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.CloseQuarter, include));
			CompendiumFormat.AddRow(table, "$item_knockback", CompendiumFormat.OneDecimal(attackForce), num - attackForce, CompendiumFormat.OneDecimal(num), list, (float x) => CompendiumFormat.Signed(x, "0.#"));
		}
	}

	private static float WeaponEffect(Player player, ItemDrop.ItemData weapon, string effectType)
	{
		return MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, weapon, effectType, 0.01f);
	}

	private static bool HasSpellsword(Player player, ItemDrop.ItemData weapon)
	{
		float effectValue;
		if (Spellsword.IsSpellswordWeapon(weapon))
		{
			return MagicEffectsHelper.HasActiveMagicEffectOnWeapon(player, weapon, MagicEffectType.SpellSword, out effectValue);
		}
		return false;
	}

	private static string PerSecond(float value)
	{
		return string.Format(Localization.instance.Localize("$mod_epicloot_vitals_persecond"), value.ToString("0.#"));
	}
}
