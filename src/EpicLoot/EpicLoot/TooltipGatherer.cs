using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using EpicLoot.Compatibility;
using EpicLoot.Crafting;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot;

internal class TooltipGatherer
{
	private readonly ItemDrop.ItemData item;

	private readonly MagicItem magicItem;

	private readonly int qualityLevel;

	private readonly bool includeDetails;

	private readonly Player player;

	private readonly ItemTooltipData data;

	private static readonly HashSet<string> LoggedSetFailures = new HashSet<string>();

	private static readonly Dictionary<string, List<string>> MundaneSetPieces = new Dictionary<string, List<string>>();

	private static ObjectDB _mundaneSetPiecesDb;

	private static int _mundaneSetPiecesCount;

	private TooltipGatherer(ItemDrop.ItemData item, int qualityLevel, bool includeDetails, Player player)
	{
		this.item = item;
		magicItem = item.GetMagicItem();
		this.qualityLevel = qualityLevel;
		this.includeDetails = includeDetails;
		this.player = player;
		data = new ItemTooltipData
		{
			Quality = qualityLevel,
			IncludeDetails = includeDetails
		};
	}

	public static ItemTooltipData Gather(ItemDrop.ItemData item, int qualityLevel, bool includeDetails)
	{
		if (item == null || Player.m_localPlayer == null)
		{
			return null;
		}
		TooltipGatherer tooltipGatherer = new TooltipGatherer(item, qualityLevel, includeDetails, Player.m_localPlayer);
		tooltipGatherer.GatherAll();
		return tooltipGatherer.data;
	}

	private void GatherAll()
	{
		GatherHeader();
		if (magicItem == null)
		{
			GatherSets();
		}
		else if (item.IsSetRune())
		{
			GatherWeight();
			GatherSetRune();
		}
		else
		{
			GatherStats();
			if (Shards.IsShard(item))
			{
				GatherShardPreview();
			}
			else
			{
				data.Effects = GatherEffects(magicItem, includeDetails);
				data.Sockets = GatherSockets(magicItem, includeDetails);
			}
			GatherSets();
		}
		GatherHints();
	}

	private void GatherHeader()
	{
		data.Kind = GetKind();
		data.IsMagic = magicItem != null;
		data.Title = item.GetDecoratedName();
		data.DisplayName = item.GetDisplayName();
		data.SetColor = EpicLoot.GetSetItemColor();
		data.UniqueColor = EpicLoot.GetUniqueItemColor();
		data.Description = item.GetDescription();
		if (item.IsMagicCraftingMaterial() || item.IsRunestone())
		{
			data.MaterialRarity = (int)item.GetCraftingMaterialRarity();
		}
		if (magicItem != null)
		{
			data.Rarity = (int)magicItem.Rarity;
			data.RarityName = EpicLoot.GetRarityDisplayName(magicItem.Rarity);
			data.RarityColor = magicItem.GetColorString();
			data.ItemTypeName = magicItem.GetItemTypeName(item);
			if (item.IsSetRune())
			{
				data.SetLabel = "$mod_epicloot_setrune_label";
			}
			else if (item.IsMagicSetItem())
			{
				data.SetLabel = UniqueLegendaryHelper.GetSetLabelToken(item.GetRarity());
			}
			else if (magicItem.IsUniqueLegendary())
			{
				data.UniqueLabel = UniqueLegendaryHelper.GetUniqueLabelToken(item.GetRarity());
			}
		}
	}

	private string GetKind()
	{
		if (item.IsSetRune())
		{
			return "SetRune";
		}
		if (Shards.IsShard(item))
		{
			return "Shard";
		}
		if (item.IsShardSlotChisel())
		{
			return "Chisel";
		}
		if (item.IsRunestone())
		{
			return "Runestone";
		}
		if (item.IsMagicCraftingMaterial())
		{
			return "MagicMaterial";
		}
		if (magicItem == null)
		{
			return "Mundane";
		}
		return "Magic";
	}

	private void GatherHints()
	{
		string openPrompt = BowsBeforeHoesCompat.GetOpenPrompt(item);
		if (!string.IsNullOrEmpty(openPrompt))
		{
			data.Hints.Add(new TooltipHint
			{
				Id = "container_open",
				Text = openPrompt
			});
		}
		string socketOpenHint = GetSocketOpenHint();
		if (socketOpenHint != null)
		{
			data.Hints.Add(new TooltipHint
			{
				Id = (item.IsShardSlotChisel() ? "chisel" : "socket_open"),
				Text = socketOpenHint
			});
		}
		if (HasEffectDetailsHint())
		{
			data.Hints.Add(new TooltipHint
			{
				Id = "effect_details",
				Text = "[<color=yellow><b>$KEY_LTrigger</b></color>] $mod_epicloot_hold_details"
			});
		}
	}

	private string GetSocketOpenHint()
	{
		if (item.IsShardSlotChisel())
		{
			return "<color=yellow><b>$mod_epicloot_slotchisel_hint</b></color>";
		}
		if (magicItem == null || !magicItem.HasSockets())
		{
			return null;
		}
		string text;
		if (ZInput.IsGamepadActive())
		{
			text = SocketOverlayInput.DescribeGamepad();
		}
		else
		{
			text = (SocketOverlayInput.IsBlockedFor(item, gamepad: false) ? null : SocketOverlayInput.DescribeShortcut());
		}
		if (text == null)
		{
			return null;
		}
		return "[<color=yellow><b>" + text + "</b></color>] $mod_epicloot_press_socket";
	}

	private bool HasEffectDetailsHint()
	{
		if (!ZInput.IsGamepadActive())
		{
			return false;
		}
		if (!Shards.IsShard(item) && !item.IsSetRune())
		{
			if (magicItem != null)
			{
				return magicItem.Effects.Count > 0;
			}
			return false;
		}
		return true;
	}

	private static string ToRemoval(SocketRemoval removal)
	{
		return removal switch
		{
			SocketRemoval.BreakOnly => "BreakOnly",
			SocketRemoval.Locked => "Locked",
			_ => "Free",
		};
	}

	internal static List<TooltipEffect> GatherEffects(MagicItem magicItem, bool includeDetails)
	{
		List<TooltipEffect> list = new List<TooltipEffect>(magicItem.Effects.Count);
		for (int i = 0; i < magicItem.Effects.Count; i++)
		{
			MagicItemEffect magicItemEffect = magicItem.Effects[i];
			MagicItemEffectDefinition.ValueDef rollRange = MagicItemEffectDefinitions.GetRollRange(MagicItemEffectDefinitions.Get(magicItemEffect.EffectType), magicItem.Rarity, magicItem.LegendaryID);
			list.Add(new TooltipEffect
			{
				EffectType = magicItemEffect.EffectType,
				Value = magicItemEffect.EffectValue,
				Text = MagicItem.GetEffectText(magicItemEffect, magicItem.Rarity, showRange: false, magicItem.LegendaryID),
				Marker = magicItem.GetEffectMarker(i),
				RollMin = rollRange?.MinValue,
				RollMax = rollRange?.MaxValue,
				Detail = (includeDetails ? MagicItem.GetEffectDetailBlock(magicItemEffect, magicItem.Rarity, magicItem.LegendaryID, null, "   ") : null)
			});
		}
		return list;
	}

	internal static TooltipSockets GatherSockets(MagicItem magicItem, bool includeDetails)
	{
		if (magicItem.SocketCount <= 0)
		{
			return null;
		}
		TooltipSockets tooltipSockets = new TooltipSockets
		{
			Count = magicItem.SocketCount,
			Used = magicItem.GetUsedSocketCount(),
			Open = magicItem.GetOpenSocketCount()
		};
		for (int i = 0; i < magicItem.Sockets.Count; i++)
		{
			SocketedEffect socketedEffect = magicItem.Sockets[i];
			if (socketedEffect == null)
			{
				continue;
			}
			TooltipSocket tooltipSocket = new TooltipSocket
			{
				SourcePrefab = socketedEffect.SourcePrefab,
				Rarity = (int)socketedEffect.SourceRarity,
				Removal = ToRemoval(ShardSocketManager.GetRemovalPolicy(socketedEffect))
			};
			MagicItemEffect socketEffect = magicItem.GetSocketEffect(i);
			if (socketEffect != null)
			{
				tooltipSocket.EffectType = socketEffect.EffectType;
				tooltipSocket.Value = socketEffect.EffectValue;
				tooltipSocket.Text = MagicItem.GetEffectText(socketEffect, socketedEffect.SourceRarity, showRange: false);
				if (!socketedEffect.IsActive())
				{
					tooltipSocket.State = "InactiveRune";
				}
				else
				{
					tooltipSocket.StackMultiplier = magicItem.GetSocketStackMultiplier(i);
					if (includeDetails)
					{
						MagicItemEffectDefinition.ValueDef valuesOverride = ((socketedEffect.ShardType != ShardType.None) ? new MagicItemEffectDefinition.ValueDef
						{
							MinValue = socketEffect.EffectValue,
							MaxValue = socketEffect.EffectValue
						} : null);
						tooltipSocket.Detail = MagicItem.GetEffectDetailBlock(socketEffect, socketedEffect.SourceRarity, null, valuesOverride, "     ");
					}
				}
			}
			else
			{
				if (socketedEffect.ShardType == ShardType.None)
				{
					continue;
				}
				tooltipSocket.State = "InertShard";
			}
			tooltipSockets.Entries.Add(tooltipSocket);
		}
		return tooltipSockets;
	}

	private void GatherSets()
	{
		try
		{
			GatherMundaneSet();
			GatherMagicSet();
		}
		catch (Exception ex)
		{
			if (LoggedSetFailures.Add(item.m_shared?.m_name + "|" + ex.Message))
			{
				EpicLoot.LogWarning($"[TooltipGatherer] Set section failed for {item.m_shared?.m_name} (logged once): {ex}");
			}
		}
	}

	private void GatherMundaneSet()
	{
		if (!string.IsNullOrEmpty(item.m_shared.m_setName))
		{
			GatherListedSet(item.m_shared.m_setName, item.m_shared.m_setSize, isMundane: true);
		}
	}

	private void GatherMagicSet()
	{
		string setID = item.GetSetID(out var isMundane);
		if (!isMundane)
		{
			LegendarySetInfo legendarySetInfo = item.GetLegendarySetInfo();
			if (legendarySetInfo != null)
			{
				GatherLegendarySet(legendarySetInfo);
			}
			else
			{
				GatherListedSet(setID, item.GetSetSize(setID), isMundane: false);
			}
		}
	}

	private void GatherListedSet(string setID, int setSize, bool isMundane)
	{
		List<ItemDrop.ItemData> equippedSetPieces = player.GetEquippedSetPieces(setID);
		TooltipSet tooltipSet = new TooltipSet
		{
			SetId = setID,
			Name = GetSetDisplayName(isMundane),
			IsMundane = isMundane,
			Known = isMundane,
			Equipped = equippedSetPieces.Count,
			Full = setSize
		};
		foreach (string setPiece in GetSetPieces(setID, isMundane))
		{
			tooltipSet.Pieces.Add(new TooltipSetPiece
			{
				Id = setPiece,
				Name = GetSetItemDisplayName(setPiece, isMundane),
				Equipped = IsSetItemEquipped(equippedSetPieces, setPiece, isMundane)
			});
		}
		if (isMundane)
		{
			float skillLevel = player.GetSkillLevel(item.m_shared.m_skillType);
			tooltipSet.Bonuses.Add(new TooltipSetBonus
			{
				Count = setSize,
				EffectType = ((item.m_shared.m_setStatusEffect != null) ? item.m_shared.m_setStatusEffect.name : ""),
				Text = item.GetSetStatusEffectTooltip(item.m_quality, skillLevel).Replace("\n", " "),
				Active = (equippedSetPieces.Count == setSize)
			});
		}
		data.Sets.Add(tooltipSet);
	}

	private void GatherLegendarySet(LegendarySetInfo setInfo)
	{
		LegendarySetProgress setProgress = SetBonusEvaluator.GetSetProgress(player, setInfo);
		TooltipSet tooltipSet = new TooltipSet
		{
			SetId = setInfo.ID,
			Name = setInfo.Name,
			Equipped = setProgress.Count,
			Full = setProgress.FullCount
		};
		foreach (string item in setInfo.LegendaryIDs.Distinct())
		{
			bool flag = setProgress.EquippedPieces.TryGetValue(item, out var value);
			tooltipSet.Pieces.Add(new TooltipSetPiece
			{
				Id = item,
				Name = GetSetItemDisplayName(item, isMundane: false),
				Equipped = flag,
				Rarity = (int)(flag ? value : ((ItemRarity)(-1)))
			});
		}
		ItemRarity rarity = this.item.GetRarity();
		foreach (SetBonusInfo item2 in setInfo.SetBonuses.OrderBy((SetBonusInfo x) => x.Count))
		{
			if (item2.Effect != null)
			{
				if (!MagicItemEffectDefinitions.TryGet(item2.Effect.Type, out var effectDef))
				{
					EpicLoot.LogError("Set Tooltip: Could not find effect (" + item2.Effect.Type + ") " + $"for set ({setInfo.ID}) bonus ({item2.Count})!");
					continue;
				}
				ItemRarity? tier = setProgress.GetTier(item2);
				float bonusValue = SetBonusEvaluator.GetBonusValue(item2, tier ?? rarity);
				tooltipSet.Bonuses.Add(new TooltipSetBonus
				{
					Count = item2.Count,
					EffectType = item2.Effect.Type,
					Value = bonusValue,
					Text = MagicItem.GetEffectText(effectDef, bonusValue),
					Active = tier.HasValue,
					Tier = (int)(tier.HasValue ? tier.Value : ((ItemRarity)(-1))),
					TierVaries = (item2.Effect.ValuesPerRarity != null),
					Detail = (includeDetails ? SetDescriptions.DescribeSetBonusDetail(effectDef, bonusValue) : null),
					ActivationKey = (includeDetails ? SetAbilityKeys.DescribeActivationKey(effectDef) : null)
				});
			}
		}
		data.Sets.Add(tooltipSet);
	}

	private void GatherSetRune()
	{
		TooltipSetRune tooltipSetRune = new TooltipSetRune
		{
			SetId = magicItem.SetID
		};
		data.SetRune = tooltipSetRune;
		if (!UniqueLegendaryHelper.TryGetLegendarySetInfo(magicItem.SetID, out var legendarySetInfo))
		{
			return;
		}
		List<ItemRarity> rarities = UniqueLegendaryHelper.GetRarities(legendarySetInfo);
		tooltipSetRune.Known = true;
		tooltipSetRune.Name = legendarySetInfo.Name;
		tooltipSetRune.Rarities = SetDescriptions.FormatRarities(rarities);
		foreach (LegendaryInfo definedSetPiece in UniqueLegendaryHelper.GetDefinedSetPieces(legendarySetInfo))
		{
			string requirements = SetDescriptions.DescribePieceRequirements(definedSetPiece, out var furtherRestricted);
			tooltipSetRune.Pieces.Add(new TooltipSetRunePiece
			{
				Name = definedSetPiece.Name,
				Requirements = requirements,
				FurtherRestricted = furtherRestricted
			});
		}
		foreach (SetBonusInfo item in from x in legendarySetInfo.SetBonuses
			where x?.Effect != null
			orderby x.Count
			select x)
		{
			if (MagicItemEffectDefinitions.TryGet(item.Effect.Type, out var effectDef))
			{
				tooltipSetRune.Bonuses.Add(new TooltipSetBonus
				{
					Count = item.Count,
					EffectType = item.Effect.Type,
					Text = SetDescriptions.DescribeSetBonus(effectDef, item, rarities),
					Active = true,
					Detail = (includeDetails ? SetDescriptions.DescribeSetBonusDetail(effectDef, item, rarities) : null),
					ActivationKey = (includeDetails ? SetAbilityKeys.DescribeActivationKey(effectDef) : null)
				});
			}
		}
	}

	private string GetSetDisplayName(bool isMundane)
	{
		if (!isMundane)
		{
			LegendarySetInfo legendarySetInfo = item.GetLegendarySetInfo();
			string text;
			if (legendarySetInfo == null)
			{
				text = item.GetSetID();
				if (text == null)
				{
					return "";
				}
			}
			else
			{
				text = legendarySetInfo.Name;
			}
			return text;
		}
		if (item.m_shared.m_setStatusEffect != null && !item.m_shared.m_setStatusEffect.m_name.IsNullOrWhiteSpace())
		{
			return item.m_shared.m_setStatusEffect.m_name;
		}
		if (!item.m_shared.m_setName.IsNullOrWhiteSpace())
		{
			return item.m_shared.m_setName;
		}
		return "<unknown set>";
	}

	private static List<string> GetSetPieces(string setName, bool isMundane)
	{
		if (!isMundane && UniqueLegendaryHelper.TryGetLegendarySetInfo(setName, out var legendarySetInfo))
		{
			return legendarySetInfo.LegendaryIDs;
		}
		return GetMundaneSetPieces(setName);
	}

	private static List<string> GetMundaneSetPieces(string setName)
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null)
		{
			return new List<string>();
		}
		if (instance != _mundaneSetPiecesDb || instance.m_items.Count != _mundaneSetPiecesCount)
		{
			MundaneSetPieces.Clear();
			_mundaneSetPiecesDb = instance;
			_mundaneSetPiecesCount = instance.m_items.Count;
		}
		if (MundaneSetPieces.TryGetValue(setName, out var value))
		{
			return value;
		}
		List<string> list = new List<string>();
		HashSet<string> hashSet = new HashSet<string>();
		foreach (GameObject item in instance.m_items)
		{
			ItemDrop component;
			if (item == null)
			{
				EpicLoot.LogError("Null Item left in ObjectDB! (This means that a prefab was deleted and not an instance)");
			}
			else if (item.TryGetComponent<ItemDrop>(out component) && component.m_itemData.m_shared.m_setName == setName && hashSet.Add(component.m_itemData.m_shared.m_name))
			{
				list.Add(component.m_itemData.m_shared.m_name);
			}
		}
		MundaneSetPieces[setName] = list;
		return list;
	}

	private static string GetSetItemDisplayName(string setItemName, bool isMundane)
	{
		if (!isMundane && UniqueLegendaryHelper.TryGetLegendaryInfo(setItemName, out var legendaryInfo))
		{
			return legendaryInfo.Name;
		}
		return setItemName;
	}

	private static bool IsSetItemEquipped(List<ItemDrop.ItemData> currentSetEquipped, string setItemName, bool isMundane)
	{
		if (isMundane)
		{
			return currentSetEquipped.Find((ItemDrop.ItemData x) => x.m_shared.m_name == setItemName) != null;
		}
		return currentSetEquipped.Find((ItemDrop.ItemData x) => x.IsMagic(out var magicItem) && magicItem.LegendaryID == setItemName) != null;
	}

	private void GatherShardPreview()
	{
		ShardType shardColor = Shards.GetShardColor(item);
		ShardDefinition shardDefinition = Shards.ShardDefinitions.Get(shardColor);
		ItemRarity shardRarity = Shards.GetShardRarity(item);
		TooltipShardPreview tooltipShardPreview = new TooltipShardPreview();
		data.ShardPreview = tooltipShardPreview;
		if (shardDefinition == null || (shardDefinition.UniformEffect == null && shardDefinition.TypeEffects.Count == 0))
		{
			tooltipShardPreview.NoEffect = true;
			return;
		}
		SocketRemoval removalPolicy = ShardSocketManager.GetRemovalPolicy(shardColor, null);
		tooltipShardPreview.BlanketRemoval = ToRemoval(removalPolicy);
		if (Shards.IsExclusive(shardDefinition.Category))
		{
			tooltipShardPreview.Exclusive = "$mod_epicloot_shard_" + Shards.ExclusiveCategorySlug(shardDefinition.Category) + "exclusive";
		}
		if (shardDefinition.UniformEffect != null)
		{
			tooltipShardPreview.Uniform = true;
			if (shardDefinition.UniformEffect.ValuesPerRarity.TryGetValue(shardRarity, out var value) && MagicItemEffectDefinitions.TryGet(shardDefinition.UniformEffect.EffectType, out var effectDef))
			{
				tooltipShardPreview.Slots.Add(GetShardSlot(Localization.instance.Localize("$mod_epicloot_shard_allslots"), effectDef, value, removalPolicy, shardColor));
			}
			return;
		}
		foreach (KeyValuePair<ShardSlotCategory, ShardEffectDefinition> typeEffect in shardDefinition.TypeEffects)
		{
			ShardEffectDefinition value2 = typeEffect.Value;
			if (value2 != null && value2.ValuesPerRarity.TryGetValue(shardRarity, out var value3) && MagicItemEffectDefinitions.TryGet(value2.EffectType, out var effectDef2))
			{
				tooltipShardPreview.Slots.Add(GetShardSlot(Shards.GetCategoryDisplayName(typeEffect.Key), effectDef2, value3, removalPolicy, shardColor));
			}
		}
	}

	private TooltipShardSlot GetShardSlot(string name, MagicItemEffectDefinition effectDef, float value, SocketRemoval blanket, ShardType color)
	{
		TooltipShardSlot tooltipShardSlot = new TooltipShardSlot
		{
			Name = name,
			EffectType = effectDef.Type,
			Value = value,
			Text = MagicItem.GetEffectText(effectDef, value),
			Removal = ((blanket != SocketRemoval.Free) ? ToRemoval(blanket) : ToRemoval(ShardSocketManager.GetRemovalPolicy(color, new MagicItemEffect(effectDef.Type, value))))
		};
		if (includeDetails)
		{
			MagicItemEffectDefinition.ValueDef valuesOverride = new MagicItemEffectDefinition.ValueDef
			{
				MinValue = value,
				MaxValue = value,
				Increment = 0f
			};
			tooltipShardSlot.Detail = MagicItem.GetEffectDetailBlock(new MagicItemEffect(effectDef.Type, value), Shards.GetShardRarity(item), null, valuesOverride, "     ");
		}
		return tooltipShardSlot;
	}

	private void GatherStats()
	{
		GatherWeight();
		GatherDurability();
		switch (item.m_shared.m_itemType)
		{
		case ItemDrop.ItemData.ItemType.OneHandedWeapon:
		case ItemDrop.ItemData.ItemType.Bow:
		case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
		case ItemDrop.ItemData.ItemType.Torch:
		case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
			GatherDamages();
			GatherAttackStaminaUse();
			GatherEitrUse();
			GatherHealthUse();
			GatherHealthUsePercentage();
			GatherDrawStaminaUse();
			GatherBlockArmor();
			GatherBlockForceAndParry();
			GatherKnockback();
			GatherBackstab();
			break;
		case ItemDrop.ItemData.ItemType.Shield:
			GatherBlockArmor();
			GatherBlockForceAndParry();
			break;
		case ItemDrop.ItemData.ItemType.Helmet:
		case ItemDrop.ItemData.ItemType.Chest:
		case ItemDrop.ItemData.ItemType.Legs:
		case ItemDrop.ItemData.ItemType.Shoulder:
			GatherArmor();
			break;
		case ItemDrop.ItemData.ItemType.Ammo:
		case ItemDrop.ItemData.ItemType.AmmoNonEquipable:
			GatherDamages();
			GatherKnockback();
			break;
		}
		GatherEquipmentModifiers();
	}

	private TooltipStat AddStat(string id, float value, bool modified, string variant = null)
	{
		TooltipStat result = new TooltipStat
		{
			Id = id,
			Variant = variant,
			Value = value,
			Modified = modified
		};
		data.Stats.Add(result);
		return result;
	}

	private void GatherWeight()
	{
		bool modified = magicItem.HasEffect(MagicEffectType.ReduceWeight) || magicItem.HasEffect(MagicEffectType.Weightless);
		if (item.m_shared.m_maxStackSize > 1)
		{
			AddStat("$item_weight", item.GetNonStackedWeight(), modified).Secondary = item.GetWeight();
		}
		else
		{
			AddStat("$item_weight", item.GetWeight(), modified);
		}
	}

	private void GatherDurability()
	{
		bool flag = magicItem.HasEffect(MagicEffectType.Indestructible, checkHealthCritical: false, includeSocketed: true);
		if (flag ? Indestructible.OriginallyUsesDurability(item) : item.m_shared.m_useDurability)
		{
			if (flag)
			{
				AddStat("$item_durability", 0f, modified: true, "Indestructible");
				return;
			}
			TooltipStat tooltipStat = AddStat("$item_durability", item.GetDurabilityPercentage() * 100f, magicItem.HasEffect(MagicEffectType.ModifyDurability));
			tooltipStat.Min = item.m_durability;
			tooltipStat.Max = item.GetMaxDurability(qualityLevel);
		}
	}

	private void GatherDamages()
	{
		HitData.DamageTypes damageWithMagicEffects = ModifyDamage.GetDamageWithMagicEffects(item);
		float spiritBonus = EitrImbueAttack.GetSpiritBonus(magicItem, damageWithMagicEffects);
		damageWithMagicEffects.m_spirit += spiritBonus;
		player.GetSkills().GetRandomSkillRange(out var min, out var max, item.m_shared.m_skillType);
		bool flag = magicItem.HasEffect(MagicEffectType.ModifyDamage, checkHealthCritical: true);
		bool flag2 = magicItem.HasEffect(MagicEffectType.ModifyPhysicalDamage);
		bool flag3 = magicItem.HasEffect(MagicEffectType.ModifyElementalDamage);
		bool flag4 = CoinHoarder.GetDamageBonus(player) > 0f;
		bool flag5 = magicItem.HasEffect(MagicEffectType.SpellSword);
		bool flag6 = flag | flag4 | flag5;
		AddDamage("$inventory_damage", damageWithMagicEffects.m_damage, min, max, flag6);
		AddDamage("$inventory_blunt", damageWithMagicEffects.m_blunt, min, max, (flag6 | flag2) || magicItem.HasEffect(MagicEffectType.AddBluntDamage));
		AddDamage("$inventory_slash", damageWithMagicEffects.m_slash, min, max, (flag6 | flag2) || magicItem.HasEffect(MagicEffectType.AddSlashingDamage));
		AddDamage("$inventory_pierce", damageWithMagicEffects.m_pierce, min, max, (flag6 | flag2) || magicItem.HasEffect(MagicEffectType.AddPiercingDamage));
		AddDamage("$inventory_fire", damageWithMagicEffects.m_fire, min, max, (flag6 | flag3) || magicItem.HasEffect(MagicEffectType.AddFireDamage));
		AddDamage("$inventory_frost", damageWithMagicEffects.m_frost, min, max, (flag6 | flag3) || magicItem.HasEffect(MagicEffectType.AddFrostDamage));
		AddDamage("$inventory_lightning", damageWithMagicEffects.m_lightning, min, max, (flag6 | flag3) || magicItem.HasEffect(MagicEffectType.AddLightningDamage));
		AddDamage("$inventory_poison", damageWithMagicEffects.m_poison, min, max, (flag6 | flag3) || magicItem.HasEffect(MagicEffectType.AddPoisonDamage));
		AddDamage("$inventory_spirit", damageWithMagicEffects.m_spirit, min, max, (flag6 | flag3) || spiritBonus > 0f || magicItem.HasEffect(MagicEffectType.AddSpiritDamage));
	}

	private void AddDamage(string id, float damage, float minFactor, float maxFactor, bool modified)
	{
		if (damage != 0f)
		{
			TooltipStat tooltipStat = AddStat(id, damage, modified);
			tooltipStat.Min = damage * minFactor;
			tooltipStat.Max = damage * maxFactor;
		}
	}

	private void GatherAttackStaminaUse()
	{
		if (magicItem.HasEffect(MagicEffectType.Bloodlust))
		{
			AddStat("$item_staminause", Bloodlust.GetBloodlustStamina(), modified: true, "Bloodlust");
		}
		else if (!(item.m_shared.m_attack.m_attackStamina <= 0f))
		{
			bool modified = magicItem.HasEffect(MagicEffectType.ModifyAttackStaminaUse);
			float num = ModifyAttackCosts.GetEffectPercentage(magicItem.GetTotalEffectValue(MagicEffectType.ModifyAttackStaminaUse, 0.01f)) * item.m_shared.m_attack.m_attackStamina;
			if (magicItem.HasEffect(MagicEffectType.SpellSword))
			{
				num = Spellsword.GetSpellswordAttackStamina(num);
			}
			AddStat("$item_staminause", num, modified);
		}
	}

	private void GatherEitrUse()
	{
		if (ConjuredArrows.TryGetShotCost(item, out var cost))
		{
			AddStat("$item_eitruse", cost, modified: true);
			return;
		}
		bool flag = magicItem.HasEffect(MagicEffectType.SpellSword);
		if (!(item.m_shared.m_attack.m_attackEitr <= 0f) || flag)
		{
			bool modified = (magicItem.HasEffect(MagicEffectType.ModifyAttackEitrUse) || magicItem.HasEffect(MagicEffectType.DoubleMagicShot)) | flag;
			float num = item.m_shared.m_attack.m_attackEitr;
			if (flag)
			{
				num += Spellsword.GetAdditionalSpellswordAttackEitr(item.m_shared.m_attack.m_attackStamina);
			}
			float effectPercentage = ModifyAttackCosts.GetEffectPercentage(magicItem.GetTotalEffectValue(MagicEffectType.ModifyAttackEitrUse, 0.01f));
			AddStat("$item_eitruse", effectPercentage * num, modified);
		}
	}

	private void GatherHealthUse()
	{
		bool flag = magicItem.HasEffect(MagicEffectType.Bloodlust);
		if (!(item.m_shared.m_attack.m_attackHealth <= 0f) || flag)
		{
			float num = item.m_shared.m_attack.m_attackHealth;
			if (flag)
			{
				num = Bloodlust.GetBloodlustHealth(num, item.m_shared.m_attack.m_attackStamina);
			}
			float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.ModifyAttackHealthUse, 0.01f);
			AddStat("$item_healthuse", ModifyAttackCosts.GetEffectPercentage(totalEffectValue) * num, magicItem.HasEffect(MagicEffectType.ModifyAttackHealthUse));
		}
	}

	private void GatherHealthUsePercentage()
	{
		if (!(item.m_shared.m_attack.m_attackHealthPercentage <= 0f))
		{
			float value = ModifyAttackCosts.GetEffectPercentage(magicItem.GetTotalEffectValue(MagicEffectType.ModifyAttackHealthUse, 0.01f)) * item.m_shared.m_attack.m_attackHealthPercentage;
			AddStat("$item_healthuse", value, magicItem.HasEffect(MagicEffectType.ModifyAttackHealthUse), "Percent");
		}
	}

	private void GatherDrawStaminaUse()
	{
		if (!(item.m_shared.m_attack.m_drawStaminaDrain <= 0f))
		{
			float effectPercentage = ModifyAttackCosts.GetEffectPercentage(magicItem.GetTotalEffectValue(MagicEffectType.ModifyDrawStaminaUse, 0.01f));
			AddStat("$item_staminahold", effectPercentage * item.m_shared.m_attack.m_drawStaminaDrain, magicItem.HasEffect(MagicEffectType.ModifyDrawStaminaUse));
		}
	}

	private void GatherBlockArmor()
	{
		float blockPowerValue = GetBlockPowerValue(out var hasModifiers);
		if (!(blockPowerValue <= 1f))
		{
			AddStat("$item_blockarmor", blockPowerValue, hasModifiers).Secondary = item.GetBlockPowerTooltip(qualityLevel);
		}
	}

	private void GatherBlockForceAndParry()
	{
		float deflectionForceValue = GetDeflectionForceValue(out var hasModifiers);
		if (deflectionForceValue > 1f)
		{
			AddStat("$item_blockforce", deflectionForceValue, hasModifiers);
		}
		if (item.m_shared.m_timedBlockBonus > 1f)
		{
			float parryBonusValue = GetParryBonusValue(out hasModifiers);
			AddStat("$item_parrybonus", parryBonusValue, hasModifiers);
		}
	}

	private void GatherKnockback()
	{
		if (item.m_shared.m_attackForce > 0f)
		{
			AddStat("$item_knockback", CloseQuarter.GetKnockback(item, magicItem), magicItem.HasEffect(MagicEffectType.CloseQuarter, checkHealthCritical: false, includeSocketed: true));
		}
	}

	private void GatherBackstab()
	{
		float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.ModifyBackstab, 0.01f);
		AddStat("$item_backstab", item.m_shared.m_backstabBonus * (1f + totalEffectValue), magicItem.HasEffect(MagicEffectType.ModifyBackstab));
	}

	private void GatherArmor()
	{
		AddStat("$item_armor", item.GetArmor(qualityLevel, Game.m_worldLevel), magicItem.HasEffect(MagicEffectType.ModifyArmor));
	}

	private void GatherEquipmentModifiers()
	{
		bool flag = magicItem.HasEffect(MagicEffectType.ModifyEitrRegen);
		if (flag || item.m_shared.m_eitrRegenModifier > 0f)
		{
			float modifiedRegenValue = ModifyPlayerRegen.GetModifiedRegenValue(item, MagicEffectType.ModifyEitrRegen, item.m_shared.m_eitrRegenModifier);
			AddModifier("$item_eitrregen_modifier", modifiedRegenValue, flag, player.GetEquipmentEitrRegenModifier());
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifyMovementSpeed) || magicItem.HasEffect(MagicEffectType.RemoveSpeedPenalty);
		if (flag || item.m_shared.m_movementModifier != 0f)
		{
			AddModifier("$item_movement_modifier", ModifyMovementSpeed.GetItemMovementModifier(item), flag, player.GetEquipmentMovementModifier());
		}
		flag = magicItem.HasEffect(MagicEffectType.IncreaseHeatResistance);
		if (flag || item.m_shared.m_heatResistanceModifier != 0f)
		{
			AddModifier("$item_heat_modifier", IncreaseHeatResistance.GetHeatResistanceValue(item), flag, player.GetEquipmentHeatResistanceModifier());
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifyJumpStaminaUse);
		if (flag || item.m_shared.m_jumpStaminaModifier != 0f)
		{
			float staminaUse = player.GetEquipmentJumpStaminaModifier();
			((Character)player).m_seman.ModifyJumpStaminaUsage(1f, ref staminaUse, minZero: false);
			AddModifier("$se_jumpstamina", ModifyJumpStaminaUsage.GetJumpStaminaUsageValue(item), flag, staminaUse);
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifyAttackStaminaUse);
		if (flag || item.m_shared.m_attackStaminaModifier != 0f)
		{
			float staminaUse2 = player.GetEquipmentAttackStaminaModifier();
			((Character)player).m_seman.ModifyAttackStaminaUsage(1f, ref staminaUse2, minZero: false);
			float value = item.m_shared.m_attackStaminaModifier - magicItem.GetTotalEffectValue(MagicEffectType.ModifyAttackStaminaUse, 0.01f);
			AddModifier("$se_attackstamina", value, flag, staminaUse2);
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifyBlockStaminaUse);
		if (flag || item.m_shared.m_blockStaminaModifier != 0f)
		{
			float staminaUse3 = player.GetEquipmentBlockStaminaModifier();
			((Character)player).m_seman.ModifyBlockStaminaUsage(1f, ref staminaUse3, minZero: false);
			AddModifier("$se_blockstamina", ModifyBlockStaminaUse.GetModifyBlockStaminaValue(item), flag, staminaUse3);
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifyDodgeStaminaUse);
		if (flag || item.m_shared.m_dodgeStaminaModifier != 0f)
		{
			float staminaUse4 = player.GetEquipmentDodgeStaminaModifier();
			((Character)player).m_seman.ModifyDodgeStaminaUsage(1f, ref staminaUse4, minZero: false);
			AddModifier("$se_dodgestamina", ModifyDodgeStamina.GetModifyDodgeStaminaValue(item), flag, staminaUse4);
		}
		flag = magicItem.HasEffect(MagicEffectType.ModifySprintStaminaUse);
		if (flag || item.m_shared.m_runStaminaModifier != 0f)
		{
			float drain = player.GetEquipmentRunStaminaModifier();
			((Character)player).m_seman.ModifyRunStaminaDrain(1f, ref drain, Vector3.zero, minZero: false);
			AddModifier("$se_runstamina", ModifyRunStaminaDrain.GetModifySprintStaminaValue(item), flag, drain);
		}
	}

	private void AddModifier(string id, float value, bool modified, float playerTotal)
	{
		AddStat(id, value, modified).Secondary = playerTotal;
	}

	private float GetDeflectionForceValue(out bool hasModifiers)
	{
		hasModifiers = magicItem.HasEffect(MagicEffectType.ModifyBlockForce) || magicItem.HasEffect(MagicEffectType.ModifyParry, checkHealthCritical: true) || magicItem.HasEffect(MagicEffectType.Duelist);
		float num = item.GetDeflectionForce(qualityLevel);
		if (!ModifyBlock.RunModifyBlockPatchs(item))
		{
			num = ModifyBlock.GetDeflectionForceValue(null, item, num, didParry: false);
		}
		return num;
	}

	private float GetBlockPowerValue(out bool hasModifiers)
	{
		hasModifiers = magicItem.HasEffect(MagicEffectType.ModifyBlockPower, checkHealthCritical: true) || magicItem.HasEffect(MagicEffectType.ModifyParry, checkHealthCritical: true) || magicItem.HasEffect(MagicEffectType.Duelist);
		float num = item.GetBaseBlockPower(qualityLevel);
		if (!ModifyBlock.RunModifyBlockPatchs(item))
		{
			num = ModifyBlock.GetBlockPowerValue(null, item, num, didParry: false);
		}
		return num;
	}

	private float GetParryBonusValue(out bool hasModifiers)
	{
		hasModifiers = magicItem.HasEffect(MagicEffectType.ModifyParry) || magicItem.HasEffect(MagicEffectType.ModifyParryLowHealth);
		float originalValue = item.m_shared.m_blockPower + (float)Mathf.Max(0, qualityLevel - 1) * item.m_shared.m_blockPowerPerLevel;
		Player player = (ModifyBlock.RunModifyBlockPatchs(item) ? Player.m_localPlayer : null);
		float blockPowerValue = ModifyBlock.GetBlockPowerValue(player, item, originalValue, didParry: false);
		if (blockPowerValue <= 0f)
		{
			return item.m_shared.m_timedBlockBonus;
		}
		return item.m_shared.m_timedBlockBonus * ModifyBlock.GetBlockPowerValue(player, item, originalValue, didParry: true) / blockPowerValue;
	}
}
