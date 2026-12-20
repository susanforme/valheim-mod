using System;
using System.Collections.Generic;
using EpicLoot.Abilities;
using EpicLoot.Config;
using EpicLoot.Crafting;
using EpicLoot.GatedItemType;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.ShardStones;

public static class ShardSocketManager
{
	private readonly struct SocketOccupant(ShardType color, MagicItemEffect effect)
	{
		public readonly ShardType Color = color;

		public readonly MagicItemEffect Effect = effect;
	}

	public static bool RuneSocketingEnabled
	{
		get
		{
			if (ELConfig.AllowRuneSocketing != null)
			{
				return ELConfig.AllowRuneSocketing.Value;
			}
			return true;
		}
	}

	public static bool RuneDiminishingEnabled
	{
		get
		{
			if (ELConfig.RuneDiminishingReturns != null)
			{
				return ELConfig.RuneDiminishingReturns.Value;
			}
			return false;
		}
	}

	public static void OnRuneSocketRulesChanged()
	{
		EquipmentEffectCache.ResetAll();
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null))
		{
			localPlayer.GetComponent<AbilityController>()?.UpdatePlayerAbilities();
			Multiplayer_Player_Patch.WatchMultiplayerMagicEffects_Player_Patch.UpdateRichesAndLuck(localPlayer);
		}
	}

	public static bool ResolveSocketedEffect(ItemDrop.ItemData equipment, ItemDrop.ItemData input, out MagicItemEffect effect, out ShardType color, out ItemRarity rarity)
	{
		effect = null;
		color = ShardType.None;
		rarity = ItemRarity.Magic;
		if (equipment == null || input == null)
		{
			return false;
		}
		if (Shards.IsShard(input))
		{
			color = Shards.GetShardColor(input);
			if (color == ShardType.None)
			{
				return false;
			}
			rarity = Shards.GetShardRarity(input);
			ShardEffectDefinition shardEffect = Shards.GetShardEffect(equipment, color);
			if (shardEffect != null && shardEffect.ValuesPerRarity.TryGetValue(rarity, out var value))
			{
				effect = new MagicItemEffect(shardEffect.EffectType, value);
			}
			return true;
		}
		if (input.IsRunestone() && input.IsMagic(out var magicItem) && magicItem.Effects.Count == 1)
		{
			MagicItemEffect magicItemEffect = magicItem.Effects[0];
			effect = new MagicItemEffect(magicItemEffect.EffectType, magicItemEffect.EffectValue);
			rarity = magicItem.Rarity;
			return true;
		}
		return false;
	}

	private static bool ResolvePlacementEffect(ItemDrop.ItemData equipment, ItemDrop.ItemData input, out MagicItemEffect effect, out ShardType color, out ItemRarity rarity, out string reason)
	{
		reason = null;
		if (!ResolveSocketedEffect(equipment, input, out effect, out color, out rarity))
		{
			reason = "$mod_epicloot_socket_invalidinput";
			return false;
		}
		if (!GatedItemTypeHelper.IsSocketable(equipment))
		{
			reason = "$mod_epicloot_socket_unavailable";
			return false;
		}
		if (color != ShardType.None && effect == null)
		{
			reason = "$mod_epicloot_socket_shardunsupported";
			return false;
		}
		if (color == ShardType.None && !RuneSocketingEnabled)
		{
			reason = "$mod_epicloot_socket_runesdisabled";
			return false;
		}
		return true;
	}

	public static bool CanSocket(ItemDrop.ItemData equipment, ItemDrop.ItemData input, out string reason)
	{
		reason = null;
		if (equipment == null || !equipment.IsMagic(out var magicItem))
		{
			reason = "$mod_epicloot_socket_notmagic";
			return false;
		}
		if (!magicItem.HasOpenSocket())
		{
			reason = "$mod_epicloot_socket_nofreeslot";
			return false;
		}
		if (!ResolvePlacementEffect(equipment, input, out var effect, out var color, out var _, out reason))
		{
			return false;
		}
		if (!CheckExclusiveCategory(equipment, color, SocketedColors(magicItem.Sockets), out reason))
		{
			return false;
		}
		List<SocketOccupant> list = new List<SocketOccupant>();
		foreach (SocketedEffect socket in magicItem.Sockets)
		{
			if (socket != null)
			{
				list.Add(new SocketOccupant(socket.ShardType, socket.IsActive() ? socket.Effect : null));
			}
		}
		if (!CheckEffectRequirements(equipment, magicItem, effect, color, list, out reason))
		{
			return false;
		}
		if (!CheckDuplicateEffect(color, effect, list, out reason))
		{
			return false;
		}
		if (!CheckSocketExclusivity(effect, list, magicItem.Rarity, out reason))
		{
			return false;
		}
		return true;
	}

	public static bool CanCoexist(ItemDrop.ItemData equipment, ItemDrop.ItemData input, IEnumerable<ItemDrop.ItemData> coResident, out string reason)
	{
		reason = null;
		if (equipment == null || !equipment.IsMagic(out var magicItem))
		{
			reason = "$mod_epicloot_socket_notmagic";
			return false;
		}
		if (!ResolvePlacementEffect(equipment, input, out var effect, out var color, out var rarity, out reason))
		{
			return false;
		}
		List<ShardType> list = new List<ShardType>();
		foreach (ItemDrop.ItemData item in coResident)
		{
			list.Add(Shards.GetShardColor(item));
		}
		if (!CheckExclusiveCategory(equipment, color, list, out reason))
		{
			return false;
		}
		List<SocketOccupant> list2 = new List<SocketOccupant>();
		foreach (ItemDrop.ItemData item2 in coResident)
		{
			if (item2 != null && ResolveSocketedEffect(equipment, item2, out var effect2, out var color2, out rarity))
			{
				bool flag = color2 == ShardType.None && !RuneSocketingEnabled;
				list2.Add(new SocketOccupant(color2, flag ? null : effect2));
			}
		}
		if (!CheckEffectRequirements(equipment, magicItem, effect, color, list2, out reason))
		{
			return false;
		}
		if (!CheckDuplicateEffect(color, effect, list2, out reason))
		{
			return false;
		}
		if (!CheckSocketExclusivity(effect, list2, magicItem.Rarity, out reason))
		{
			return false;
		}
		return true;
	}

	private static bool CheckEffectRequirements(ItemDrop.ItemData equipment, MagicItem equipMagicItem, MagicItemEffect effect, ShardType color, List<SocketOccupant> occupants, out string reason)
	{
		reason = null;
		if (!MagicItemEffectDefinitions.TryGet(effect.EffectType, out var effectDef))
		{
			reason = "$mod_epicloot_socket_invalidinput";
			return false;
		}
		List<string> list = new List<string>();
		foreach (SocketOccupant occupant in occupants)
		{
			if (occupant.Effect != null)
			{
				list.Add(occupant.Effect.EffectType);
			}
		}
		if (!effectDef.Requirements.CheckRequirements(equipment, equipMagicItem, out var failure, out var conflictEffectType, effect.EffectType, checklootroll: false, checkaugmentroll: false, checkruneroll: true, color == ShardType.None, list) && (failure != RequirementFailure.ConflictingEffect || !(conflictEffectType == effect.EffectType) || !AllowMatchingItemEffect(color)))
		{
			reason = DescribeRequirementFailure(equipMagicItem, failure, conflictEffectType);
			return false;
		}
		return true;
	}

	private static bool CheckDuplicateEffect(ShardType inputColor, MagicItemEffect effect, List<SocketOccupant> occupants, out string reason)
	{
		reason = null;
		foreach (SocketOccupant occupant in occupants)
		{
			if (occupant.Effect == null || occupant.Effect.EffectType != effect.EffectType)
			{
				continue;
			}
			if (inputColor == ShardType.None || occupant.Color != inputColor)
			{
				if (!ELConfig.AllowDuplicateSocketedEffects.Value)
				{
					reason = "$mod_epicloot_socket_duplicate";
					return false;
				}
				continue;
			}
			if (ELConfig.ShardStackingMode.Value == ShardStackMode.Blocked)
			{
				reason = "$mod_epicloot_socket_duplicate";
				return false;
			}
			if (MagicItemEffectDefinitions.IsValuelessEffect(effect.EffectType))
			{
				reason = "$mod_epicloot_socket_nostackbinary";
				return false;
			}
		}
		return true;
	}

	private static bool CheckSocketExclusivity(MagicItemEffect effect, List<SocketOccupant> occupants, ItemRarity rarity, out string reason)
	{
		reason = null;
		foreach (SocketOccupant occupant in occupants)
		{
			if (occupant.Effect != null && MagicItemEffectRequirements.EffectsExclude(effect.EffectType, occupant.Effect.EffectType))
			{
				string effectText = MagicItem.GetEffectText(occupant.Effect, rarity, showRange: false);
				reason = "$mod_epicloot_socket_conflict: " + effectText;
				return false;
			}
		}
		return true;
	}

	public static void RecomputeSocketValues(ItemDrop.ItemData equipment, MagicItem magicItem)
	{
		if (equipment == null || magicItem == null || magicItem.Sockets.Count == 0)
		{
			return;
		}
		float[] baseValues = new float[magicItem.Sockets.Count];
		for (int i = 0; i < magicItem.Sockets.Count; i++)
		{
			baseValues[i] = float.NaN;
			SocketedEffect socketedEffect = magicItem.Sockets[i];
			if (socketedEffect == null)
			{
				continue;
			}
			socketedEffect.StackMultiplier = 1f;
			if (socketedEffect.ShardType != ShardType.None)
			{
				ShardEffectDefinition shardEffect = Shards.GetShardEffect(equipment, socketedEffect.ShardType);
				if (shardEffect == null || !shardEffect.ValuesPerRarity.TryGetValue(socketedEffect.SourceRarity, out var value))
				{
					socketedEffect.Effect = null;
					continue;
				}
				socketedEffect.Effect = new MagicItemEffect(shardEffect.EffectType, value);
				baseValues[i] = value;
			}
		}
		if (ELConfig.ShardStackingMode.Value != ShardStackMode.Diminishing)
		{
			return;
		}
		float value2 = ELConfig.ShardStackDecayFactor.Value;
		foreach (List<int> item in GroupSocketsByColor(magicItem, baseValues))
		{
			if (item.Count < 2)
			{
				continue;
			}
			item.Sort((int a, int b) =>
			{
				int num3 = baseValues[b].CompareTo(baseValues[a]);
				if (num3 != 0)
				{
					return num3;
				}
				int num4 = magicItem.Sockets[b].SourceRarity.CompareTo(magicItem.Sockets[a].SourceRarity);
				return (num4 == 0) ? a.CompareTo(b) : num4;
			});
			for (int num = 1; num < item.Count; num++)
			{
				SocketedEffect socketedEffect2 = magicItem.Sockets[item[num]];
				float num2 = (socketedEffect2.StackMultiplier = Mathf.Pow(value2, num));
				socketedEffect2.Effect.EffectValue = (float)Math.Round(baseValues[item[num]] * num2, 2);
			}
		}
	}

	public static float GetRuneStackMultiplier(MagicItem magicItem, int index)
	{
		if (!RuneDiminishingEnabled)
		{
			return 1f;
		}
		SocketedEffect socketedEffect = magicItem.Sockets[index];
		if (socketedEffect?.Effect == null || socketedEffect.ShardType != ShardType.None)
		{
			return 1f;
		}
		string effectType = socketedEffect.Effect.EffectType;
		int num = 0;
		foreach (MagicItemEffect effect in magicItem.Effects)
		{
			if (effect.EffectType == effectType)
			{
				num++;
			}
		}
		for (int i = 0; i < magicItem.Sockets.Count; i++)
		{
			SocketedEffect socketedEffect2 = magicItem.Sockets[i];
			if (i != index && socketedEffect2?.Effect != null && !(socketedEffect2.Effect.EffectType != effectType) && (socketedEffect2.ShardType != ShardType.None || RuneRanksAhead(socketedEffect2, i, socketedEffect, index)))
			{
				num++;
			}
		}
		if (num == 0 || MagicItemEffectDefinitions.IsValuelessEffect(effectType))
		{
			return 1f;
		}
		return Mathf.Pow(ELConfig.RuneStackDecayFactor.Value, num);
	}

	private static bool RuneRanksAhead(SocketedEffect a, int aIndex, SocketedEffect b, int bIndex)
	{
		if (a.Effect.EffectValue != b.Effect.EffectValue)
		{
			return a.Effect.EffectValue > b.Effect.EffectValue;
		}
		if (a.SourceRarity != b.SourceRarity)
		{
			return a.SourceRarity > b.SourceRarity;
		}
		return aIndex < bIndex;
	}

	private static List<List<int>> GroupSocketsByColor(MagicItem magicItem, float[] baseValues)
	{
		Dictionary<ShardType, List<int>> dictionary = new Dictionary<ShardType, List<int>>();
		for (int i = 0; i < magicItem.Sockets.Count; i++)
		{
			if (!float.IsNaN(baseValues[i]))
			{
				ShardType shardType = magicItem.Sockets[i].ShardType;
				if (!dictionary.TryGetValue(shardType, out var value))
				{
					value = (dictionary[shardType] = new List<int>());
				}
				value.Add(i);
			}
		}
		return new List<List<int>>(dictionary.Values);
	}

	public static SocketRemoval GetRemovalPolicy(ShardType color, MagicItemEffect effect)
	{
		if (color == ShardType.None)
		{
			if (!RuneSocketingEnabled)
			{
				return SocketRemoval.Free;
			}
			return ELConfig.RuneSocketRemovalMode.Value switch
			{
				RuneSocketMode.Break => SocketRemoval.BreakOnly,
				RuneSocketMode.Permanent => SocketRemoval.Locked,
				_ => SocketRemoval.Free,
			};
		}
		switch (ELConfig.ShardSocketRemovalMode.Value)
		{
		case ShardSocketMode.BreakValueless:
			if (!IsValuelessGrant(effect))
			{
				return SocketRemoval.Free;
			}
			return SocketRemoval.BreakOnly;
		case ShardSocketMode.BreakAll:
			return SocketRemoval.BreakOnly;
		case ShardSocketMode.Permanent:
			return SocketRemoval.Locked;
		default:
			return SocketRemoval.Free;
		}
	}

	public static SocketRemoval GetRemovalPolicy(SocketedEffect socket)
	{
		if (socket != null)
		{
			return GetRemovalPolicy(socket.ShardType, socket.Effect);
		}
		return SocketRemoval.Free;
	}

	public static SocketRemoval GetRemovalPolicy(ItemDrop.ItemData equipment, ItemDrop.ItemData socketed)
	{
		if (!ResolveSocketedEffect(equipment, socketed, out var effect, out var color, out var _))
		{
			return SocketRemoval.Free;
		}
		return GetRemovalPolicy(color, effect);
	}

	private static bool IsValuelessGrant(MagicItemEffect effect)
	{
		if (effect != null)
		{
			return MagicItemEffectDefinitions.IsValuelessEffect(effect.EffectType);
		}
		return false;
	}

	public static string DescribeRemovalPolicy(SocketRemoval policy)
	{
		return policy switch
		{
			SocketRemoval.BreakOnly => "$mod_epicloot_socket_mustbreak",
			SocketRemoval.Locked => "$mod_epicloot_socket_permanent",
			_ => null,
		};
	}

	public static ItemDrop.ItemData ReconstructShardItem(SocketedEffect socketed)
	{
		if (socketed == null || string.IsNullOrEmpty(socketed.SourcePrefab))
		{
			return null;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab(socketed.SourcePrefab);
		if (prefab == null)
		{
			EpicLoot.LogErrorForce("Could not reconstruct socketed item, missing prefab '" + socketed.SourcePrefab + "'");
			return null;
		}
		ItemDrop component = prefab.GetComponent<ItemDrop>();
		if (component == null)
		{
			return null;
		}
		ItemDrop.ItemData itemData = component.m_itemData.Clone();
		itemData.m_dropPrefab = prefab;
		itemData.m_stack = 1;
		itemData.m_worldLevel = Game.m_worldLevel;
		if (socketed.ShardType != ShardType.None)
		{
			return itemData;
		}
		MagicItem magicItem = new MagicItem
		{
			Rarity = socketed.SourceRarity
		};
		if (socketed.Effect != null)
		{
			magicItem.Effects.Add(new MagicItemEffect(socketed.Effect.EffectType, socketed.Effect.EffectValue));
		}
		itemData.SaveMagicItem(magicItem);
		return itemData;
	}

	public static string GetSourcePrefabName(ItemDrop.ItemData input)
	{
		if (input.IsRunestone())
		{
			return $"EtchedRunestone{input.GetMagicItem().Rarity}";
		}
		ShardType shardColor = Shards.GetShardColor(input);
		if (shardColor == ShardType.None)
		{
			return "";
		}
		return $"{shardColor}_{Shards.GetShardRarity(input)}_ShardStone";
	}

	private static void ResetCache()
	{
		if (Player.m_localPlayer != null)
		{
			EquipmentEffectCache.Reset(Player.m_localPlayer);
		}
	}

	private static string DescribeRequirementFailure(MagicItem magicItem, RequirementFailure failure, string conflictEffectType)
	{
		switch (failure)
		{
		case RequirementFailure.ConflictingEffect:
		{
			MagicItemEffect magicItemEffect = ((conflictEffectType != null) ? magicItem.Effects.Find((MagicItemEffect e) => e.EffectType == conflictEffectType) : null);
			if (magicItemEffect != null)
			{
				string effectText = MagicItem.GetEffectText(magicItemEffect, magicItem.Rarity, showRange: false);
				return "$mod_epicloot_socket_conflict: " + effectText;
			}
			return "$mod_epicloot_socket_conflict";
		}
		case RequirementFailure.MissingRequiredEffect:
			return "$mod_epicloot_socket_missingreq";
		case RequirementFailure.RarityNotAllowed:
			return "$mod_epicloot_socket_raritynotallowed";
		case RequirementFailure.ItemPropertyMismatch:
			return "$mod_epicloot_socket_itemreq";
		case RequirementFailure.ItemTypeNotAllowed:
			return "$mod_epicloot_socket_notallowed";
		default:
			return "$mod_epicloot_socket_generic";
		}
	}

	internal static bool AllowMatchingItemEffect(ShardType color)
	{
		if (color == ShardType.None)
		{
			return ELConfig.AllowRunestoneDuplicateItemEffect.Value;
		}
		return ELConfig.AllowShardstoneDuplicateItemEffect.Value;
	}

	private static bool CheckExclusiveCategory(ItemDrop.ItemData equipment, ShardType inputColor, IEnumerable<ShardType> itemLocalColors, out string reason)
	{
		reason = null;
		if (inputColor == ShardType.None)
		{
			return true;
		}
		ShardCategory category = Shards.GetCategory(inputColor);
		if (!Shards.IsExclusive(category))
		{
			return true;
		}
		foreach (ShardType itemLocalColor in itemLocalColors)
		{
			if (itemLocalColor != ShardType.None && Shards.GetCategory(itemLocalColor) == category)
			{
				reason = "$mod_epicloot_socket_" + Shards.ExclusiveCategorySlug(category) + "limit";
				return false;
			}
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null && localPlayer.IsItemEquiped(equipment) && IsExclusiveCategoryEquipped(localPlayer, category, equipment))
		{
			reason = "$mod_epicloot_socket_" + Shards.ExclusiveCategorySlug(category) + "limit";
			return false;
		}
		return true;
	}

	private static IEnumerable<ShardType> SocketedColors(IEnumerable<SocketedEffect> sockets)
	{
		List<ShardType> list = new List<ShardType>();
		foreach (SocketedEffect socket in sockets)
		{
			list.Add(socket?.ShardType ?? ShardType.None);
		}
		return list;
	}

	public static bool IsExclusiveCategoryEquipped(Player player, ShardCategory category, ItemDrop.ItemData excluding, EquipDisplacement.Displaced displaced = default(EquipDisplacement.Displaced))
	{
		foreach (ItemDrop.ItemData item in player.GetMagicEquipment())
		{
			if (item != excluding && !displaced.Contains(item) && item.IsMagic(out var magicItem) && ItemHasCategory(magicItem, category))
			{
				return true;
			}
		}
		return false;
	}

	public static bool ItemHasCategory(MagicItem magicItem, ShardCategory category)
	{
		foreach (SocketedEffect socket in magicItem.Sockets)
		{
			if (socket != null && socket.ShardType != ShardType.None && Shards.GetCategory(socket.ShardType) == category)
			{
				return true;
			}
		}
		return false;
	}
}
