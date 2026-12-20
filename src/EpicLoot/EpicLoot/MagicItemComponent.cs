using System;
using System.Collections.Generic;
using EpicLoot.MagicItemEffects;
using EpicLoot.ShardStones;
using Newtonsoft.Json;
using UnityEngine;

namespace EpicLoot;

public sealed class MagicItemComponent
{
	public MagicItem MagicItem;

	internal string Raw;

	private int _socketGridVersion;

	private static readonly HashSet<string> ReportedRarityGaps = new HashSet<string>();

	public ItemDrop.ItemData Item { get; }

	public string Value => MagicItemData.RawOf(Item) ?? "";

	internal MagicItemComponent(ItemDrop.ItemData item)
	{
		Item = item;
	}

	public void SetMagicItem(MagicItem magicItem)
	{
		if (magicItem != null)
		{
			MagicItem = magicItem;
			Raw = Serialize();
			MagicItemData.Store(Item, Raw);
			Indestructible.Sync(Item);
			API.RaiseMagicItemChanged(Item);
			ItemTooltip.InvalidateCache();
			if (!(Player.m_localPlayer == null) && Item.m_equipped && Player.m_localPlayer.IsItemEquiped(Item))
			{
				Multiplayer_Player_Patch.UpdatePlayerZDOForEquipment(Player.m_localPlayer, Item, MagicItem != null);
				EquipmentEffectCache.Reset(Player.m_localPlayer);
				Multiplayer_Player_Patch.WatchMultiplayerMagicEffects_Player_Patch.UpdateRichesAndLuck(Player.m_localPlayer);
			}
		}
	}

	public string Serialize()
	{
		return JsonConvert.SerializeObject(MagicItem, Formatting.None);
	}

	public void Load()
	{
		Reload(MagicItemData.RawOf(Item));
	}

	internal void Reload(string raw)
	{
		Raw = raw;
		MagicItem = Parse(raw);
		_socketGridVersion = 0;
		if (FixupValuelessEffects() | ConvertLegacyEffects())
		{
			SetMagicItemQuietly(MagicItem);
			return;
		}
		if (MagicItem != null && Item.m_shared != null && Item.m_shared.m_maxStackSize > 1)
		{
			string text = Serialize();
			if (!string.Equals(text, raw, StringComparison.Ordinal))
			{
				Raw = text;
				MagicItemData.Store(Item, text);
			}
		}
		Indestructible.Sync(Item);
	}

	internal void RefreshSocketValues()
	{
		if (_socketGridVersion != Shards.GridVersion && MagicItem != null && Item.m_shared != null)
		{
			_socketGridVersion = Shards.GridVersion;
			ShardSocketManager.RecomputeSocketValues(Item, MagicItem);
		}
	}

	private MagicItem Parse(string raw)
	{
		if (raw == null)
		{
			return null;
		}
		try
		{
			return JsonConvert.DeserializeObject<MagicItem>(raw);
		}
		catch (Exception ex)
		{
			EpicLoot.LogError("[MagicItemComponent] Could not deserialize MagicItem json data! (" + Item?.m_shared?.m_name + "): " + ex.Message);
			return null;
		}
	}

	internal void Unload()
	{
		Indestructible.Revert(Item);
	}

	internal void SetMagicItemQuietly(MagicItem magicItem)
	{
		bool suppressChangeEvents = API.SuppressChangeEvents;
		API.SuppressChangeEvents = true;
		try
		{
			SetMagicItem(magicItem);
		}
		finally
		{
			API.SuppressChangeEvents = suppressChangeEvents;
		}
	}

	public static MagicItem VanillaMagicFor(string sharedName)
	{
		return sharedName switch
		{
			"$item_helmet_dverger" => new MagicItem
			{
				Rarity = ItemRarity.Rare,
				Effects =
				{
					new MagicItemEffect(MagicEffectType.DvergerCirclet)
				},
				TypeNameOverride = "$mod_epicloot_circlet"
			},
			"$item_beltstrength" => new MagicItem
			{
				Rarity = ItemRarity.Rare,
				Effects =
				{
					new MagicItemEffect(MagicEffectType.Megingjord)
				},
				TypeNameOverride = "$mod_epicloot_belt"
			},
			"$item_wishbone" => new MagicItem
			{
				Rarity = ItemRarity.Epic,
				Effects =
				{
					new MagicItemEffect(MagicEffectType.Wishbone)
				},
				TypeNameOverride = "$mod_epicloot_remains"
			},
			_ => null,
		};
	}

	private bool FixupValuelessEffects()
	{
		if (MagicItem == null)
		{
			return false;
		}
		bool result = false;
		foreach (MagicItemEffect effect in MagicItem.Effects)
		{
			if (MagicItemEffectDefinitions.IsValuelessEffect(effect.EffectType))
			{
				if (!Mathf.Approximately(effect.EffectValue, 1f))
				{
					EpicLoot.Log("Fixing up effect on " + MagicItem.DisplayName + ": effect=" + effect.EffectType);
					effect.EffectValue = 1f;
					result = true;
				}
			}
			else
			{
				WarnOnceAboutMissingRarityValues(effect.EffectType, MagicItem.Rarity);
			}
		}
		return result;
	}

	private bool ConvertLegacyEffects()
	{
		if (MagicItem == null)
		{
			return false;
		}
		int stableHashCode = (Raw ?? string.Empty).GetStableHashCode();
		bool flag = false;
		foreach (MagicItemEffect effect in MagicItem.Effects)
		{
			flag |= IncreaseDrop.ConvertLegacyValue(effect);
			flag |= MultiShot.ConvertLegacyTripleShot(effect, MagicItem.Rarity, stableHashCode);
		}
		for (int i = 0; i < MagicItem.Sockets.Count; i++)
		{
			SocketedEffect socketedEffect = MagicItem.Sockets[i];
			flag |= IncreaseDrop.ConvertLegacyValue(socketedEffect?.Effect);
			flag |= socketedEffect != null && MultiShot.ConvertLegacyTripleShot(socketedEffect.Effect, socketedEffect.SourceRarity, stableHashCode + i + 1);
		}
		return flag;
	}

	private static void WarnOnceAboutMissingRarityValues(string effectType, ItemRarity rarity)
	{
		if (MagicItemEffectDefinitions.TryGet(effectType, out var effectDef) && effectDef.ValuesPerRarity?.GetValueDefForRarity(rarity) == null && ReportedRarityGaps.Add($"{effectType}/{rarity}"))
		{
			EpicLoot.LogWarningForce($"Enchantment '{effectType}' has no values for rarity {rarity} in the " + "loaded magiceffects.json. Items carrying it at that rarity will show a blank value. If you are on a dedicated server, the server's copy of magiceffects.json is the one in use.");
		}
	}
}
