using System;
using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using UnityEngine;

namespace EpicLoot.Compendium;

public static class ArmorTextSection
{
	private const float ParryWindowSeconds = 0.25f;

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if ((bool)localPlayer)
		{
			instance.MagicPagesTextArea.Add("");
			instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_armor</size>");
			MagicTextTable magicTextTable = CompendiumFormat.AddStatTable(instance);
			AddArmor(localPlayer, magicTextTable);
			AddBlock(localPlayer, magicTextTable);
			AddParryWindow(localPlayer, magicTextTable);
			AddBlockStamina(localPlayer, magicTextTable);
			AddChance(localPlayer, magicTextTable, "$mod_epicloot_armor_avoid", MagicEffectType.AvoidDamageTaken, lowHealthVariant: true);
			AddChance(localPlayer, magicTextTable, "$mod_epicloot_armor_reflect", MagicEffectType.ReflectDamage, lowHealthVariant: false);
			AddChance(localPlayer, magicTextTable, "$mod_epicloot_armor_staggerattacker", MagicEffectType.StaggerOnDamageTaken, lowHealthVariant: false);
			magicTextTable.Finish();
		}
	}

	private static void AddArmor(Player player, MagicTextTable table)
	{
		float num = 0f;
		List<string> list = new List<string>();
		float num2 = ((Game.instance != null) ? ((float)Game.instance.m_worldLevelGearBaseAC) : 0f);
		ItemDrop.ItemData[] array = new ItemDrop.ItemData[4]
		{
			((Humanoid)player).m_chestItem,
			((Humanoid)player).m_legItem,
			((Humanoid)player).m_helmetItem,
			((Humanoid)player).m_shoulderItem
		};
		foreach (ItemDrop.ItemData itemData in array)
		{
			if (itemData != null)
			{
				float num3 = itemData.m_shared.m_armor + (float)Mathf.Max(0, itemData.m_quality - 1) * itemData.m_shared.m_armorPerLevel + (float)itemData.m_worldLevel * num2;
				if (!(num3 <= 0f))
				{
					num += num3;
					list.Add(StatSourceLines.Grey(itemData.m_shared.m_name + " " + CompendiumFormat.Signed(num3, "0.#")));
				}
			}
		}
		float bodyArmor = player.GetBodyArmor();
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyArmor));
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyArmorLowHealth));
		CompendiumFormat.AddRow(table, "$item_armor", CompendiumFormat.OneDecimal(num), bodyArmor - num, CompendiumFormat.OneDecimal(bodyArmor), list, (float x) => CompendiumFormat.Signed(x, "0.#"));
	}

	private static void AddBlock(Player player, MagicTextTable table)
	{
		ItemDrop.ItemData currentBlocker = ((Humanoid)player).GetCurrentBlocker();
		if (currentBlocker == null)
		{
			return;
		}
		ItemDrop.ItemData otherWeapon = ((currentBlocker == ((Humanoid)player).m_rightItem) ? ((Humanoid)player).m_leftItem : ((Humanoid)player).m_rightItem);
		Func<ItemDrop.ItemData, bool> include = (ItemDrop.ItemData x) => x != otherWeapon || !OffenseTextSection.IsWeapon(otherWeapon);
		int quality = currentBlocker.m_quality;
		float num = currentBlocker.m_shared.m_blockPower + (float)Mathf.Max(0, quality - 1) * currentBlocker.m_shared.m_blockPowerPerLevel;
		if (num > 0f)
		{
			float baseBlockPower = currentBlocker.GetBaseBlockPower(quality);
			List<string> list = new List<string>();
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyBlockPower, include));
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyBlockPowerLowHealth, include));
			list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.Duelist, include));
			CompendiumFormat.AddRow(table, "$item_blockarmor", CompendiumFormat.OneDecimal(num), baseBlockPower - num, CompendiumFormat.OneDecimal(baseBlockPower), list, (float x) => CompendiumFormat.Signed(x, "0.#"));
			float timedBlockBonus = currentBlocker.m_shared.m_timedBlockBonus;
			if (timedBlockBonus > 1f)
			{
				float blockPowerValue = ModifyBlock.GetBlockPowerValue(player, currentBlocker, num, didParry: false);
				float blockPowerValue2 = ModifyBlock.GetBlockPowerValue(player, currentBlocker, num, didParry: true);
				float num2 = ((blockPowerValue > 0f) ? (timedBlockBonus * blockPowerValue2 / blockPowerValue) : timedBlockBonus);
				List<string> list2 = new List<string>();
				list2.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyParry, include));
				list2.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyParryLowHealth, include));
				CompendiumFormat.AddRow(table, "$item_parrybonus", CompendiumFormat.Times(timedBlockBonus), num2 - timedBlockBonus, CompendiumFormat.Times(num2), list2, (float x) => CompendiumFormat.Signed(x, "0.#") + "x");
			}
		}
		float num3 = currentBlocker.m_shared.m_deflectionForce + (float)Mathf.Max(0, quality - 1) * currentBlocker.m_shared.m_deflectionForcePerLevel;
		if (num3 > 0f)
		{
			float deflectionForce = currentBlocker.GetDeflectionForce(quality);
			List<string> list3 = new List<string>();
			list3.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyBlockForce, include));
			list3.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.Duelist, include));
			CompendiumFormat.AddRow(table, "$item_blockforce", CompendiumFormat.OneDecimal(num3), deflectionForce - num3, CompendiumFormat.OneDecimal(deflectionForce), list3, (float x) => CompendiumFormat.Signed(x, "0.#"));
		}
	}

	private static void AddParryWindow(Player player, MagicTextTable table)
	{
		List<string> list = new List<string>(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyParryWindow));
		if (list.Count != 0)
		{
			float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyParryWindow);
			float num = 250f;
			CompendiumFormat.AddRow(table, "$mod_epicloot_armor_parrywindow", Millis(num), totalActiveMagicEffectValue, Millis(num + totalActiveMagicEffectValue), list, (float x) => string.Format(Localization.instance.Localize("$mod_epicloot_armor_ms"), CompendiumFormat.Signed(x)));
		}
	}

	private static void AddBlockStamina(Player player, MagicTextTable table)
	{
		float equipmentBlockStaminaModifier = player.GetEquipmentBlockStaminaModifier();
		float totalActiveMagicEffectValue = player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyBlockStaminaUse, 0.01f);
		float fraction = equipmentBlockStaminaModifier + totalActiveMagicEffectValue;
		List<string> list = new List<string>();
		foreach (ItemDrop.ItemData equippedItem in player.GetInventory().GetEquippedItems())
		{
			if (!Mathf.Approximately(equippedItem.m_shared.m_blockStaminaModifier, 0f))
			{
				list.Add(StatSourceLines.Grey(equippedItem.m_shared.m_name + " " + CompendiumFormat.SignedPercent(equippedItem.m_shared.m_blockStaminaModifier)));
			}
		}
		list.AddRange(StatSourceLines.GetMagicSources(player, MagicEffectType.ModifyBlockStaminaUse));
		if (list.Count != 0 || !Mathf.Approximately(equipmentBlockStaminaModifier, 0f))
		{
			CompendiumFormat.AddRow(table, "$mod_epicloot_armor_blockstamina", CompendiumFormat.SignedPercent(fraction), 0f - totalActiveMagicEffectValue, CompendiumFormat.SignedPercent(equipmentBlockStaminaModifier), list, CompendiumFormat.SignedPercent, higherIsBetter: false);
		}
	}

	private static void AddChance(Player player, MagicTextTable table, string name, string effectType, bool lowHealthVariant)
	{
		List<string> list = new List<string>(StatSourceLines.GetMagicSources(player, effectType));
		float chance = player.GetTotalActiveMagicEffectValue(effectType, 0.01f);
		if (lowHealthVariant)
		{
			string effectType2 = ModifyWithLowHealth.EffectNameWithLowHealth(effectType);
			list.AddRange(StatSourceLines.GetMagicSources(player, effectType2));
			ModifyWithLowHealth.ApplyOnlyForLowHealth(player, effectType, (string effect) =>
			{
				chance += player.GetTotalActiveMagicEffectValue(effect, 0.01f);
			});
		}
		if (list.Count != 0)
		{
			CompendiumFormat.AddRow(table, name, CompendiumFormat.Percent(0f), chance, CompendiumFormat.Percent(chance), list, CompendiumFormat.SignedPercent);
		}
	}

	private static string Millis(float value)
	{
		return string.Format(Localization.instance.Localize("$mod_epicloot_armor_ms"), Mathf.RoundToInt(value));
	}
}
