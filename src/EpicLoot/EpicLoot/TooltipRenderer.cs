using System;
using System.Text;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot;

internal class TooltipRenderer
{
	private const string InactiveColor = "#808080ff";

	private const string DetailColor = "#c0c0c0ff";

	private readonly ItemDrop.ItemData item;

	private readonly ItemTooltipData data;

	private readonly int qualityLevel;

	private readonly string magicColor;

	private readonly Player localPlayer;

	private readonly StringBuilder text = new StringBuilder(1024);

	private static readonly string[] DamageIds = new string[9] { "$inventory_damage", "$inventory_blunt", "$inventory_slash", "$inventory_pierce", "$inventory_fire", "$inventory_frost", "$inventory_lightning", "$inventory_poison", "$inventory_spirit" };

	private float SkillLevel => localPlayer.GetSkillLevel(item.m_shared.m_skillType);

	private TooltipRenderer(ItemDrop.ItemData item, ItemTooltipData data)
	{
		this.item = item;
		this.data = data;
		qualityLevel = data.Quality;
		magicColor = data.RarityColor;
		localPlayer = Player.m_localPlayer;
	}

	public static string RenderMagicItem(ItemDrop.ItemData item, ItemTooltipData data)
	{
		return new TooltipRenderer(item, data).RenderMagicItem();
	}

	private string RenderMagicItem()
	{
		if (data.Kind == "SetRune")
		{
			AddSetRuneTooltip();
			return text.ToString();
		}
		AddSetLabel();
		AddDescription();
		AddExtra("AfterHeader");
		text.Append("\n");
		AddDLC();
		AddNewGamePlus();
		AddSubtitle();
		ItemDrop.ItemData.AddHandedTip(item, text);
		AddCrafterName();
		AddTeleportable();
		AddValuable();
		AddWeight();
		AddQuality();
		AddDurability();
		switch (item.m_shared.m_itemType)
		{
		case ItemDrop.ItemData.ItemType.Consumable:
			if (item.m_shared.m_food > 0f || item.m_shared.m_foodStamina > 0f || item.m_shared.m_foodEitr > 0f)
			{
				AddFoodHealth();
				AddFoodStamina();
				AddFoodEitr();
				AddFoodBurn();
				AddFoodRegen();
			}
			break;
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
		case ItemDrop.ItemData.ItemType.Bow:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.Torch:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			AddDamages();
			AddDamageMultiplierByTotalHealthMissing();
			AddDamageMultiplierPerMissingHP();
			AddAttackStaminaUse();
			AddEitrUse();
			AddHealthUse();
			AddHealthHitReturn();
			AddHealthUsePercentage();
			AddDrawStaminaUse();
			AddBlockArmor();
			AddBlockForceAndParry();
			AddParryAdrenaline();
			AddDamageModifiers();
			AddKnockback();
			AddBackstab();
			AddTameOnly();
			AddProjectileTooltip();
			break;
		case ItemDrop.ItemData.ItemType.Shield:
			AddBlockArmor();
			AddBlockForceAndParry();
			AddParryAdrenaline();
			AddDamageModifiers();
			break;
		case ItemDrop.ItemData.ItemType.Helmet:
		case ItemDrop.ItemData.ItemType.Chest:
		case ItemDrop.ItemData.ItemType.Legs:
		case ItemDrop.ItemData.ItemType.Shoulder:
			AddArmor();
			AddDamageModifiers();
			break;
		case ItemDrop.ItemData.ItemType.Ammo:
		case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
			AddDamages();
			AddKnockback();
			break;
		}
		AddStatusEffectTooltip();
		AddChainTooltip();
		AddEquipmentModifiers();
		AddExtra("AfterStats");
		if (data.Kind == "Shard")
		{
			AddShardPreview();
		}
		else
		{
			text.AppendLine(RenderEffects(data));
		}
		AddExtra("AfterEffects");
		text.Append(RenderSets(data));
		AddExtra("AfterSet");
		AddAdrenalineStatusEffectTooltip();
		AddExtra("End");
		return text.ToString();
	}

	public static string Finish(ItemDrop.ItemData item, string tooltip, ItemTooltipData data)
	{
		if (data != null)
		{
			if (data.MaterialRarity >= 0)
			{
				ItemRarity materialRarity = (ItemRarity)data.MaterialRarity;
				tooltip = "<color=" + EpicLoot.GetRarityColor(materialRarity) + ">" + EpicLoot.GetRarityDisplayName(materialRarity) + " $mod_epicloot_craftingmaterial\n</color>" + tooltip;
			}
			if (!data.IsMagic)
			{
				if (item.IsSetItem())
				{
					int num = tooltip.IndexOf("\n\n$item_seteffect", StringComparison.InvariantCulture);
					if (num >= 0)
					{
						tooltip = tooltip.Remove(num);
					}
					tooltip += RenderSets(data);
				}
				tooltip += RenderExtra(data, "AfterHeader", "AfterStats", "AfterEffects", "AfterSet", "End");
			}
		}
		tooltip = tooltip.Replace("<color=orange>", "<color=#add8e6ff>");
		tooltip = tooltip.Replace("<color=yellow>", "<color=#add8e6ff>");
		return tooltip.Replace("\n\n\n", "\n\n");
	}

	public static string RenderHints(ItemTooltipData data)
	{
		if (data == null || data.Hints.Count == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (TooltipHint hint in data.Hints)
		{
			stringBuilder.Append("\n").Append(hint.Text);
		}
		return stringBuilder.ToString();
	}

	private void AddExtra(params string[] anchors)
	{
		text.Append(RenderExtra(data, anchors));
	}

	private static string RenderExtra(ItemTooltipData data, params string[] anchors)
	{
		if (data.Extra.Count == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (string text in anchors)
		{
			foreach (TooltipLine item in data.Extra)
			{
				if (item.Anchor == text || (text == "End" && !TooltipAnchor.IsKnown(item.Anchor)))
				{
					stringBuilder.Append("\n").Append(item.Text);
				}
			}
		}
		return stringBuilder.ToString();
	}

	private string StatColor(TooltipStat stat, string plainColor = "orange")
	{
		if (!stat.Modified)
		{
			return plainColor;
		}
		return magicColor;
	}

	private void AddSetLabel()
	{
		if (data.SetLabel != null)
		{
			text.Append("<color=" + data.SetColor + ">" + data.SetLabel + "</color>\n");
		}
		else if (data.UniqueLabel != null)
		{
			text.Append("<color=" + data.UniqueColor + ">" + data.UniqueLabel + "</color>\n");
		}
	}

	private void AddDescription()
	{
		text.Append(data.Description);
	}

	private void AddDLC()
	{
		if (item.m_shared.m_dlc.Length > 0)
		{
			text.Append("\n<color=#00ffffff>$item_dlc</color>");
		}
	}

	private void AddNewGamePlus()
	{
		if (item.m_worldLevel > 0)
		{
			string text = ((item.m_worldLevel != 1) ? item.m_worldLevel.ToString() : "");
			this.text.Append("\n<color=orange>$item_newgameplusitem " + text + "</color>");
		}
	}

	private void AddSubtitle()
	{
		if (item.m_shared.m_subtitle.Length > 0)
		{
			text.Append("\n<color=orange>" + item.m_shared.m_subtitle + "</color>");
		}
	}

	private void AddCrafterName()
	{
		if (item.m_crafterID != 0L)
		{
			text.AppendFormat("\n$item_crafter: <color=orange>{0}</color>", item.m_crafterName);
		}
	}

	private void AddTeleportable()
	{
		if (!item.m_shared.m_teleportable && !ZoneSystem.instance.GetGlobalKey(GlobalKeys.TeleportAll))
		{
			text.Append("\n<color=orange>$item_noteleport</color>");
		}
	}

	private void AddValuable()
	{
		if (item.m_shared.m_value > 0)
		{
			text.AppendFormat("\n$item_value: <color=orange>{0} ({1} $item_total)</color>", item.m_shared.m_value, item.GetValue());
		}
	}

	private void AddWeight()
	{
		TooltipStat stat = data.GetStat("$item_weight");
		if (stat != null)
		{
			string arg = StatColor(stat);
			if (stat.Secondary.HasValue)
			{
				text.Append($"\n$item_weight: <color={arg}>{stat.Value:0.0} ({stat.Secondary.Value:0.0} $item_total)</color>");
			}
			else
			{
				text.Append($"\n$item_weight: <color={arg}>{stat.Value:0.0}</color>");
			}
		}
	}

	private void AddQuality()
	{
		if (item.m_shared.m_maxQuality > 1)
		{
			text.AppendFormat("\n$item_quality: <color=orange>{0}</color>", qualityLevel);
		}
	}

	private void AddDurability()
	{
		if (data.GetStat("$item_durability", "Indestructible") != null)
		{
			text.Append("\n$item_durability: <color=" + magicColor + ">$mod_epicloot_me_indestructible_display</color>");
			return;
		}
		TooltipStat stat = data.GetStat("$item_durability");
		if (stat == null)
		{
			return;
		}
		text.Append($"\n$item_durability: <color={StatColor(stat)}>{stat.Value:0}%</color> " + string.Format("<color={0}>({1:0}/{2:0})</color>", StatColor(stat, "yellow"), stat.Min.GetValueOrDefault(), stat.Max.GetValueOrDefault()));
		if (item.m_shared.m_canBeReparied)
		{
			Recipe recipe = ObjectDB.instance.GetRecipe(item);
			if (recipe != null)
			{
				int minStationLevel = recipe.m_minStationLevel;
				text.AppendFormat("\n$item_repairlevel: <color=orange>{0}</color>", minStationLevel.ToString());
			}
		}
	}

	private void AddFoodHealth()
	{
		if (item.m_shared.m_food > 0f)
		{
			text.AppendFormat("\n$item_food_health: <color=#ff8080ff>{0}</color>  ($item_current:<color=yellow>{1}</color>)", item.m_shared.m_food, localPlayer.GetMaxHealth());
		}
	}

	private void AddFoodStamina()
	{
		if (item.m_shared.m_foodStamina > 0f)
		{
			text.AppendFormat("\n$item_food_stamina: <color=#ffff80ff>{0}</color>  ($item_current:<color=yellow>{1}</color>)", item.m_shared.m_foodStamina, localPlayer.GetMaxStamina());
		}
	}

	private void AddFoodEitr()
	{
		if (item.m_shared.m_foodEitr > 0f)
		{
			text.AppendFormat("\n$item_food_eitr: <color=#9090ffff>{0}</color>  ($item_current:<color=yellow>{1}</color>)", item.m_shared.m_foodEitr, localPlayer.GetMaxEitr());
		}
	}

	private void AddFoodBurn()
	{
		text.AppendFormat("\n$item_food_duration: <color=orange>{0}s</color>", item.m_shared.m_foodBurnTime);
	}

	private void AddFoodRegen()
	{
		if (item.m_shared.m_foodRegen > 0f)
		{
			text.AppendFormat("\n$item_food_regen: <color=orange>{0} hp/tick</color>", item.m_shared.m_foodRegen);
		}
	}

	private void AddDamages()
	{
		string[] damageIds = DamageIds;
		foreach (string text in damageIds)
		{
			TooltipStat stat = data.GetStat(text);
			if (stat != null)
			{
				this.text.AppendFormat("\n{0}: {1}", text, DamageRange(stat));
			}
		}
	}

	private string DamageRange(TooltipStat stat)
	{
		int num = Mathf.RoundToInt(stat.Min.GetValueOrDefault());
		int num2 = Mathf.RoundToInt(stat.Max.GetValueOrDefault());
		return $"<color={StatColor(stat)}>{Mathf.RoundToInt(stat.Value)}</color> " + string.Format("<color={0}>({1}-{2}) </color>", StatColor(stat, "yellow"), num, num2);
	}

	private void AddDamageMultiplierByTotalHealthMissing()
	{
		if (item.m_shared.m_attack.m_damageMultiplierByTotalHealthMissing > 0f)
		{
			text.Append("\n$item_damagemultipliertotal: <color=orange>" + $"{item.m_shared.m_attack.m_damageMultiplierByTotalHealthMissing * 100f}%</color>");
		}
	}

	private void AddDamageMultiplierPerMissingHP()
	{
		if (item.m_shared.m_attack.m_damageMultiplierPerMissingHP > 0f)
		{
			text.Append("\n$item_damagemultiplierhp: <color=orange>" + $"{item.m_shared.m_attack.m_damageMultiplierPerMissingHP * 100f}%</color>");
		}
	}

	private void AddAttackStaminaUse()
	{
		TooltipStat stat = data.GetStat("$item_staminause", "Bloodlust");
		if (stat != null)
		{
			text.Append($"\n$item_staminause: <color=red>{stat.Value:0.#}</color>");
			return;
		}
		TooltipStat stat2 = data.GetStat("$item_staminause");
		if (stat2 != null)
		{
			text.Append($"\n$item_staminause: <color={StatColor(stat2)}>{stat2.Value:0.#}</color>");
		}
	}

	private void AddEitrUse()
	{
		TooltipStat stat = data.GetStat("$item_eitruse");
		if (stat != null)
		{
			text.Append($"\n$item_eitruse: <color={StatColor(stat)}>{stat.Value:0.#}</color>");
		}
	}

	private void AddHealthUse()
	{
		TooltipStat stat = data.GetStat("$item_healthuse");
		if (stat != null)
		{
			text.Append($"\n$item_healthuse: <color={StatColor(stat)}>{stat.Value}</color>");
		}
	}

	private void AddHealthHitReturn()
	{
		if (item.m_shared.m_attack.m_attackHealthReturnHit > 0f)
		{
			text.Append($"\n$item_healthhitreturn: <color=orange>{item.m_shared.m_attack.m_attackHealthReturnHit}</color>");
		}
	}

	private void AddHealthUsePercentage()
	{
		TooltipStat stat = data.GetStat("$item_healthuse", "Percent");
		if (stat != null)
		{
			text.Append($"\n$item_healthuse: <color={StatColor(stat)}>{stat.Value:0.#}%</color>");
		}
	}

	private void AddDrawStaminaUse()
	{
		TooltipStat stat = data.GetStat("$item_staminahold");
		if (stat != null)
		{
			text.Append($"\n$item_staminahold: <color={StatColor(stat)}>{stat.Value:0.#}/s</color>");
		}
	}

	private void AddBlockArmor()
	{
		TooltipStat stat = data.GetStat("$item_blockarmor");
		if (stat != null)
		{
			text.Append($"\n$item_blockarmor: <color={StatColor(stat)}>{stat.Value:0.#}</color> " + string.Format("<color={0}>({1:0})</color>", StatColor(stat, "yellow"), stat.Secondary.GetValueOrDefault()));
		}
	}

	private void AddBlockForceAndParry()
	{
		TooltipStat stat = data.GetStat("$item_blockforce");
		if (stat != null)
		{
			text.Append($"\n$item_blockforce: <color={StatColor(stat)}>{stat.Value:0.#}</color>");
		}
		TooltipStat stat2 = data.GetStat("$item_parrybonus");
		if (stat2 != null)
		{
			text.Append($"\n$item_parrybonus: <color={StatColor(stat2)}>{stat2.Value:0.#}x</color>");
		}
	}

	private void AddParryAdrenaline()
	{
		if ((double)item.m_shared.m_perfectBlockAdrenaline > 0.0)
		{
			text.Append($"\n$item_parryadrenaline: <color=orange>{item.m_shared.m_perfectBlockAdrenaline}</color>");
		}
	}

	private void AddDamageModifiers()
	{
		string damageModifiersTooltipString = SE_Stats.GetDamageModifiersTooltipString(item.m_shared.m_damageModifiers);
		if (damageModifiersTooltipString.Length > 0)
		{
			text.Append(damageModifiersTooltipString);
		}
	}

	private void AddKnockback()
	{
		TooltipStat stat = data.GetStat("$item_knockback");
		if (stat != null)
		{
			text.AppendFormat("\n$item_knockback: <color={0}>{1:0.#}</color>", StatColor(stat), stat.Value);
		}
	}

	private void AddBackstab()
	{
		TooltipStat stat = data.GetStat("$item_backstab");
		if (stat != null)
		{
			text.Append($"\n$item_backstab: <color={StatColor(stat)}>{stat.Value:0.#}x</color>");
		}
	}

	private void AddTameOnly()
	{
		if (item.m_shared.m_tamedOnly)
		{
			text.Append("\n<color=orange>$item_tamedonly</color>");
		}
	}

	private void AddProjectileTooltip()
	{
		string projectileTooltip = item.GetProjectileTooltip(qualityLevel);
		if (projectileTooltip.Length > 0 && item.m_shared.m_projectileToolTip)
		{
			text.Append("\n\n");
			text.Append(projectileTooltip);
		}
	}

	private void AddArmor()
	{
		TooltipStat stat = data.GetStat("$item_armor");
		if (stat != null)
		{
			text.Append($"\n$item_armor: <color={StatColor(stat)}>{stat.Value:0.#}</color>");
		}
	}

	private void AddStatusEffectTooltip()
	{
		string statusEffectTooltip = item.GetStatusEffectTooltip(qualityLevel, SkillLevel);
		if (statusEffectTooltip.Length > 0)
		{
			text.Append("\n\n");
			text.Append(statusEffectTooltip);
		}
	}

	private void AddChainTooltip()
	{
		string chainTooltip = item.GetChainTooltip(qualityLevel, SkillLevel);
		if (chainTooltip.Length > 0)
		{
			text.Append("\n\n");
			text.Append(chainTooltip);
		}
	}

	private void AddEquipmentModifiers()
	{
		AddModifier("$item_eitrregen_modifier");
		AddModifier("$item_movement_modifier");
		AddVanillaModifier("$base_item_modifier", item.m_shared.m_homeItemsStaminaModifier, () => localPlayer.GetEquipmentHomeItemModifier());
		AddModifier("$item_heat_modifier");
		AddModifier("$se_jumpstamina");
		AddModifier("$se_attackstamina");
		AddModifier("$se_blockstamina");
		AddModifier("$se_dodgestamina");
		AddVanillaModifier("$se_swimstamina", item.m_shared.m_swimStaminaModifier, () =>
		{
			float staminaUse = localPlayer.GetEquipmentSwimStaminaModifier();
			((Character)localPlayer).m_seman.ModifySwimStaminaUsage(1f, ref staminaUse, minZero: false);
			return staminaUse;
		});
		AddVanillaModifier("$se_sneakstamina", item.m_shared.m_sneakStaminaModifier, () =>
		{
			float staminaUse = localPlayer.GetEquipmentSneakStaminaModifier();
			((Character)localPlayer).m_seman.ModifySneakStaminaUsage(1f, ref staminaUse, minZero: false);
			return staminaUse;
		});
		AddModifier("$se_runstamina");
		AddMaxAdrenaline();
	}

	private void AddModifier(string id)
	{
		TooltipStat stat = data.GetStat(id);
		if (stat != null)
		{
			ModifierFormat(id, stat.Modified, stat.Value, stat.Secondary.GetValueOrDefault());
		}
	}

	private void AddVanillaModifier(string id, float value, Func<float> getPlayerTotal)
	{
		if (value != 0f)
		{
			ModifierFormat(id, hasModifier: false, value, getPlayerTotal());
		}
	}

	private void ModifierFormat(string name, bool hasModifier, float value, float totalValue)
	{
		string arg = (hasModifier ? magicColor : "orange");
		text.Append($"\n{name}: <color={arg}>{value * 100f:+0;-0}%</color> " + $"($item_total:<color=yellow>{totalValue * 100f:+0;-0}%</color>)");
	}

	private void AddMaxAdrenaline()
	{
		if (item.m_shared.m_maxAdrenaline > 0f)
		{
			text.AppendFormat("\n$item_maxadrenaline: <color=orange>{0}</color>", item.m_shared.m_maxAdrenaline);
		}
	}

	private void AddAdrenalineStatusEffectTooltip()
	{
		if (item.m_shared.m_fullAdrenalineSE != null)
		{
			text.Append("\n$item_fulladrenaline: <color=orange>" + item.m_shared.m_fullAdrenalineSE.GetTooltipString() + "</color>");
		}
	}

	public static string RenderEffects(ItemTooltipData data)
	{
		string rarityColor = data.RarityColor;
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("\n<color=" + rarityColor + ">");
		foreach (TooltipEffect effect in data.Effects)
		{
			string magicEffectPip = MagicItem.GetMagicEffectPip(effect.Marker);
			stringBuilder.AppendLine(magicEffectPip + " " + MagicEffectRarity.Decorate(effect.EffectType, effect.Text, allowAnimation: true));
			if (data.IncludeDetails)
			{
				stringBuilder.Append("</color><color=#c0c0c0ff>");
				stringBuilder.Append(effect.Detail);
				stringBuilder.Append("</color><color=" + rarityColor + ">");
			}
		}
		stringBuilder.Append("</color>");
		TooltipSockets sockets = data.Sockets;
		if (sockets != null && sockets.Count > 0)
		{
			stringBuilder.AppendLine($"$mod_epicloot_sockets ({sockets.Used}/{sockets.Count}):");
			foreach (TooltipSocket entry in sockets.Entries)
			{
				string rarityColor2 = EpicLoot.GetRarityColor((ItemRarity)entry.Rarity);
				string spriteTag = ShardTooltipSprites.GetSpriteTag(entry.SourcePrefab);
				string removalTag = GetRemovalTag(entry.Removal);
				string state = entry.State;
				if (!(state == "InactiveRune"))
				{
					if (state == "InertShard")
					{
						stringBuilder.AppendLine("  <color=" + rarityColor2 + ">" + spriteTag + " $mod_epicloot_shard_noeffect</color>" + removalTag);
						continue;
					}
					stringBuilder.AppendLine("  <color=" + rarityColor2 + ">" + spriteTag + " " + entry.Text + "</color>" + GetSocketStackTag(entry.StackMultiplier) + removalTag);
					if (data.IncludeDetails)
					{
						stringBuilder.Append("<color=#c0c0c0ff>");
						stringBuilder.Append(entry.Detail);
						stringBuilder.Append("</color>");
					}
				}
				else
				{
					stringBuilder.AppendLine("  <color=#808080>" + spriteTag + " " + entry.Text + " $mod_epicloot_socket_tip_runeinactive</color>");
				}
			}
			for (int i = 0; i < sockets.Open; i++)
			{
				stringBuilder.AppendLine("  ◊<color=#808080> $mod_epicloot_empty_socket</color>");
			}
		}
		stringBuilder.AppendLine("$mod_epicloot_itemtooltip_rarity: <color=" + rarityColor + ">" + data.RarityName + "</color><pos=75%>" + $"$mod_epicloot_itemtooltip_effects: <color={rarityColor}>{data.Effects.Count}</color>");
		return stringBuilder.ToString();
	}

	public static string RenderCompactEffects(MagicItem magicItem)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("<color=" + magicItem.GetColorString() + ">");
		foreach (TooltipEffect item in TooltipGatherer.GatherEffects(magicItem, includeDetails: false))
		{
			string text = ((item.RollMin.HasValue && item.RollMax.HasValue && !Mathf.Approximately(item.RollMin.Value, item.RollMax.Value)) ? $" [{item.RollMin.Value}-{item.RollMax.Value}]" : "");
			stringBuilder.AppendLine(MagicEffectRarity.Decorate(item.EffectType, item.Text + text, allowAnimation: true) ?? "");
		}
		stringBuilder.Append("</color>");
		return stringBuilder.ToString();
	}

	private static string GetRemovalTag(string removal)
	{
		if (!(removal == "BreakOnly"))
		{
			if (removal == "Locked")
			{
				return " <color=#808080>$mod_epicloot_socket_tip_permanent</color>";
			}
			return "";
		}
		return " <color=#808080>$mod_epicloot_socket_tip_breakonly</color>";
	}

	private static string GetSocketStackTag(float stackMultiplier)
	{
		if (stackMultiplier >= 1f)
		{
			return "";
		}
		int num = Mathf.RoundToInt(stackMultiplier * 100f);
		string text = string.Format(Localization.instance.Localize("$mod_epicloot_socket_tip_stacked"), num);
		return " <color=#808080>" + text + "</color>";
	}

	public static string RenderSets(ItemTooltipData data)
	{
		if (data.Sets.Count == 0)
		{
			return "";
		}
		string setColor = data.SetColor;
		StringBuilder stringBuilder = new StringBuilder();
		foreach (TooltipSet set in data.Sets)
		{
			stringBuilder.Append($"\n\n<color={setColor}> $mod_epicloot_set: {set.Name} ({set.Equipped}/{set.Full}):</color>");
			foreach (TooltipSetPiece piece in set.Pieces)
			{
				string text;
				if (piece.Equipped)
				{
					text = ((piece.Rarity >= 0) ? EpicLoot.GetRarityColor((ItemRarity)piece.Rarity) : "white");
				}
				else
				{
					text = "#808080ff";
				}
				stringBuilder.Append("\n  <color=" + text + ">" + piece.Name + "</color>");
			}
			foreach (TooltipSetBonus bonuse in set.Bonuses)
			{
				string arg = ((bonuse.Active && bonuse.TierVaries && bonuse.Tier >= 0) ? (" <color=" + EpicLoot.GetRarityColor((ItemRarity)bonuse.Tier) + ">(" + EpicLoot.GetRarityDisplayName((ItemRarity)bonuse.Tier) + ")</color>") : "");
				stringBuilder.Append("\n<color=" + (bonuse.Active ? setColor : "#808080ff") + ">" + $"({bonuse.Count}) ‣ {bonuse.Text}</color>{arg}");
				AppendBonusDetails(stringBuilder, bonuse, bonuse.Active ? "#c0c0c0ff" : "#808080ff");
			}
		}
		return stringBuilder.ToString();
	}

	private static void AppendBonusDetails(StringBuilder text, TooltipSetBonus bonus, string color)
	{
		if (!string.IsNullOrEmpty(bonus.Detail))
		{
			text.Append("\n<color=" + color + ">    " + bonus.Detail + "</color>");
		}
		if (!string.IsNullOrEmpty(bonus.ActivationKey))
		{
			text.Append("\n<color=" + color + ">    " + bonus.ActivationKey + "</color>");
		}
	}

	private void AddShardPreview()
	{
		TooltipShardPreview shardPreview = data.ShardPreview;
		if (shardPreview == null)
		{
			return;
		}
		this.text.Append("\n");
		if (shardPreview.NoEffect)
		{
			this.text.AppendLine("<color=" + magicColor + ">$mod_epicloot_shard_noeffect</color>");
			return;
		}
		this.text.AppendLine("$mod_epicloot_shard_ifsocketed:");
		if (!shardPreview.Uniform)
		{
			this.text.AppendLine("<color=#c0c0c0ff>$mod_epicloot_shard_supportedtypes</color>");
		}
		foreach (TooltipShardSlot slot in shardPreview.Slots)
		{
			string text = ((shardPreview.BlanketRemoval == "Free") ? GetRemovalTag(slot.Removal) : "");
			this.text.AppendLine("  <color=" + magicColor + ">" + slot.Name + ": " + slot.Text + "</color>" + text);
			if (!string.IsNullOrEmpty(slot.Detail))
			{
				this.text.Append("<color=#c0c0c0ff>" + slot.Detail + "</color>");
			}
		}
		if (shardPreview.Exclusive != null)
		{
			this.text.AppendLine("<color=" + magicColor + ">" + shardPreview.Exclusive + "</color>");
		}
		string blanketRemoval = shardPreview.BlanketRemoval;
		if (!(blanketRemoval == "BreakOnly"))
		{
			if (blanketRemoval == "Locked")
			{
				this.text.AppendLine("<color=#808080>$mod_epicloot_shard_warn_permanent</color>");
			}
		}
		else
		{
			this.text.AppendLine("<color=#808080>$mod_epicloot_shard_warn_breakonly</color>");
		}
	}

	private void AddSetRuneTooltip()
	{
		string setColor = data.SetColor;
		AddSetLabel();
		AddDescription();
		AddExtra("AfterHeader");
		text.Append("\n");
		AddTeleportable();
		AddValuable();
		AddWeight();
		TooltipSetRune setRune = data.SetRune;
		if (setRune != null && !setRune.Known)
		{
			text.Append("\n\n<color=" + setColor + ">$mod_epicloot_set: " + setRune.SetId + "</color>");
			text.Append("\n<color=#ff5555ff>$mod_epicloot_setrune_unknownset</color>");
		}
		else if (setRune != null)
		{
			text.Append("\n\n<color=" + setColor + ">$mod_epicloot_set: " + setRune.Name + "</color>");
			text.Append("\n$mod_epicloot_setrune_rarities: " + setRune.Rarities);
			text.Append("\n$mod_epicloot_setrune_etchonto:");
			bool flag = false;
			foreach (TooltipSetRunePiece piece in setRune.Pieces)
			{
				flag |= piece.FurtherRestricted;
				text.Append("\n  " + piece.Name + " <color=#c0c0c0ff>(" + piece.Requirements + (piece.FurtherRestricted ? "*" : "") + ")</color>");
			}
			text.Append("\n$mod_epicloot_set_bonuses:");
			foreach (TooltipSetBonus bonuse in setRune.Bonuses)
			{
				text.Append($"\n<color={setColor}>({bonuse.Count}) ‣ {bonuse.Text}</color>");
				AppendBonusDetails(text, bonuse, "#c0c0c0ff");
			}
			if (flag)
			{
				text.Append("\n<color=#c0c0c0ff>* $mod_epicloot_set_restricted</color>");
			}
		}
		AddExtra("AfterStats", "AfterEffects", "AfterSet", "End");
	}
}
