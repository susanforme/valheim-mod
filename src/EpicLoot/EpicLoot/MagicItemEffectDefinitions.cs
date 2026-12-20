using System;
using System.Collections.Generic;
using System.Linq;
using EpicLoot.Crafting;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;
using EpicLoot.ShardStones;

namespace EpicLoot;

public static class MagicItemEffectDefinitions
{
	public static Dictionary<string, MagicItemEffectDefinition> AllDefinitions = new Dictionary<string, MagicItemEffectDefinition>();

	private static readonly Dictionary<string, MagicItemEffectDefinition> FallbackDefinitions = new Dictionary<string, MagicItemEffectDefinition>();

	public static event Action OnSetupMagicItemEffectDefinitions;

	public static void Initialize(MagicItemEffectsList config)
	{
		AllDefinitions.Clear();
		FallbackDefinitions.Clear();
		foreach (MagicItemEffectDefinition magicItemEffect in config.MagicItemEffects)
		{
			Add(magicItemEffect);
		}
		OnSetupMagicItemEffectDefinitions?.Invoke();
	}

	public static MagicItemEffectsList GetMagicItemEffectDefinitions()
	{
		return new MagicItemEffectsList
		{
			MagicItemEffects = AllDefinitions.Values.ToList()
		};
	}

	public static void Add(MagicItemEffectDefinition effectDef)
	{
		if (AllDefinitions.ContainsKey(effectDef.Type))
		{
			EpicLoot.LogWarning("Removed previously existing magic effect type: " + effectDef.Type);
			AllDefinitions.Remove(effectDef.Type);
		}
		AllDefinitions.Add(effectDef.Type, effectDef);
		MagicEffectRarity.InvalidateAnchor();
	}

	public static bool TryGet(string type, out MagicItemEffectDefinition effectDef)
	{
		effectDef = null;
		if (type != null && AllDefinitions.TryGetValue(type, out effectDef))
		{
			return effectDef != null;
		}
		return false;
	}

	public static MagicItemEffectDefinition Get(string type)
	{
		if (TryGet(type, out var effectDef))
		{
			return effectDef;
		}
		string text = type ?? string.Empty;
		if (!FallbackDefinitions.TryGetValue(text, out effectDef))
		{
			EpicLoot.LogWarning("Enchantment definition missing for: " + type);
			string text2 = text.Replace("{", "{{").Replace("}", "}}");
			effectDef = new MagicItemEffectDefinition
			{
				DisplayText = "$mod_epicloot_me_unknown_display " + text2 + " ({0:0.##})",
				Requirements = new MagicItemEffectRequirements
				{
					NoRoll = true
				},
				Type = type
			};
			FallbackDefinitions[text] = effectDef;
		}
		return effectDef;
	}

	public static MagicItemEffectDefinition.ValueDef GetRollRange(MagicItemEffectDefinition def, ItemRarity rarity, string legendaryID = null, MagicItemEffectDefinition.ValueDef valuesOverride = null)
	{
		if (valuesOverride != null)
		{
			return valuesOverride;
		}
		if (def == null)
		{
			return null;
		}
		if (!string.IsNullOrEmpty(legendaryID))
		{
			MagicItemEffectDefinition.ValueDef legendaryEffectValues = UniqueLegendaryHelper.GetLegendaryEffectValues(legendaryID, def.Type, rarity);
			if (legendaryEffectValues != null)
			{
				return legendaryEffectValues;
			}
		}
		return def.GetValuesForRarity(rarity);
	}

	public static MagicItemEffectDefinition.ValueDef GetRollRange(string effectType, ItemRarity rarity, string legendaryID = null, MagicItemEffectDefinition.ValueDef valuesOverride = null)
	{
		if (!TryGet(effectType, out var effectDef))
		{
			return valuesOverride;
		}
		return GetRollRange(effectDef, rarity, legendaryID, valuesOverride);
	}

	public static MagicItemEffectDefinition.ValueDef GetRollRange(MagicItem magicItem, string effectType)
	{
		if (magicItem != null)
		{
			return GetRollRange(effectType, magicItem.Rarity, magicItem.LegendaryID);
		}
		return null;
	}

	public static Dictionary<string, float> GetEffectConfig(string type)
	{
		AllDefinitions.TryGetValue(type, out var value);
		if (value != null && value.Config != null)
		{
			return value.Config;
		}
		return null;
	}

	public static List<MagicItemEffectDefinition> GetAvailableEffects(ItemDrop.ItemData itemData, MagicItem magicItem, int ignoreEffectIndex = -1, bool checklootroll = true, bool checkaugment = false, bool checkruneroll = false)
	{
		MagicItemEffect magicItemEffect = null;
		if (ignoreEffectIndex >= 0 && ignoreEffectIndex < magicItem.Effects.Count)
		{
			magicItemEffect = magicItem.Effects[ignoreEffectIndex];
			magicItem.Effects.RemoveAt(ignoreEffectIndex);
		}
		bool rolling = !checkruneroll;
		List<MagicItemEffectDefinition> list = AllDefinitions.Values.Where((MagicItemEffectDefinition x) => x.CheckRequirements(itemData, magicItem, checklootroll, checkaugment, checkruneroll) && FitsSocketedEffects(x, magicItem) && !EnchantCostsHelper.EffectIsDeprecated(x) && (!rolling || ModifyWithLowHealth.MayRoll(x.Type))).ToList();
		if (magicItemEffect != null)
		{
			magicItem.Effects.Insert(ignoreEffectIndex, magicItemEffect);
			if (AllDefinitions.TryGetValue(magicItemEffect.EffectType, out var value) && value.ValuesPerRarity?.GetValueDefForRarity(magicItem.Rarity) != null && !list.Contains(value) && !EnchantCostsHelper.EffectIsDeprecated(value) && (!rolling || ModifyWithLowHealth.MayRoll(value.Type)))
			{
				list.Add(value);
			}
		}
		return list;
	}

	public static List<MagicItemEffect> GetExclusiveBlockers(ItemDrop.ItemData itemData, MagicItem magicItem, int ignoreEffectIndex, MagicItemEffectDefinition candidate, bool checklootroll = true, bool checkaugment = false, bool checkruneroll = false)
	{
		List<MagicItemEffect> list = new List<MagicItemEffect>();
		if (candidate == null || magicItem == null || EnchantCostsHelper.EffectIsDeprecated(candidate))
		{
			return list;
		}
		MagicItemEffectRequirements requirements = candidate.Requirements;
		bool exclusiveSelf = requirements != null && (requirements.ExclusiveSelf || (requirements.ExclusiveEffectTypes?.Contains(candidate.Type) ?? false));
		List<MagicItemEffect> effects = magicItem.Effects;
		List<SocketedEffect> sockets = magicItem.Sockets;
		List<MagicItemEffect> list2 = new List<MagicItemEffect>();
		for (int i = 0; i < effects.Count; i++)
		{
			if (i != ignoreEffectIndex)
			{
				if (BlocksRolled(effects[i].EffectType))
				{
					list.Add(effects[i]);
				}
				else
				{
					list2.Add(effects[i]);
				}
			}
		}
		List<SocketedEffect> list3 = new List<SocketedEffect>();
		foreach (SocketedEffect item in sockets ?? new List<SocketedEffect>())
		{
			if (BlocksSocket(item))
			{
				list.Add(item.Effect);
			}
			else
			{
				list3.Add(item);
			}
		}
		if (list.Count == 0)
		{
			return list;
		}
		magicItem.Effects = list2;
		magicItem.Sockets = list3;
		bool flag;
		try
		{
			flag = candidate.CheckRequirements(itemData, magicItem, checklootroll, checkaugment, checkruneroll) && FitsSocketedEffects(candidate, magicItem);
		}
		finally
		{
			magicItem.Effects = effects;
			magicItem.Sockets = sockets;
		}
		if (!flag)
		{
			list.Clear();
		}
		return list;
		bool BlocksRolled(string other)
		{
			if (!(other == candidate.Type))
			{
				return MagicItemEffectRequirements.EffectsExclude(candidate.Type, other);
			}
			return exclusiveSelf;
		}
		bool BlocksSocket(SocketedEffect socket)
		{
			if (socket != null && socket.IsActive())
			{
				if (!(socket.Effect.EffectType == candidate.Type))
				{
					return MagicItemEffectRequirements.EffectsExclude(candidate.Type, socket.Effect.EffectType);
				}
				if (exclusiveSelf)
				{
					return !ShardSocketManager.AllowMatchingItemEffect(socket.ShardType);
				}
				return false;
			}
			return false;
		}
	}

	private static bool FitsSocketedEffects(MagicItemEffectDefinition candidate, MagicItem magicItem)
	{
		if (magicItem.Sockets == null || magicItem.Sockets.Count == 0)
		{
			return true;
		}
		MagicItemEffectRequirements requirements = candidate.Requirements;
		bool flag = requirements != null && (requirements.ExclusiveSelf || (requirements.ExclusiveEffectTypes?.Contains(candidate.Type) ?? false));
		foreach (SocketedEffect socket in magicItem.Sockets)
		{
			if (socket == null || !socket.IsActive())
			{
				continue;
			}
			string effectType = socket.Effect.EffectType;
			if (effectType == candidate.Type)
			{
				if (flag && !ShardSocketManager.AllowMatchingItemEffect(socket.ShardType))
				{
					return false;
				}
			}
			else if (MagicItemEffectRequirements.EffectsExclude(candidate.Type, effectType))
			{
				return false;
			}
		}
		return true;
	}

	public static bool IsValuelessEffect(string effectType)
	{
		if (!TryGet(effectType, out var effectDef))
		{
			return false;
		}
		if (effectDef.ValuesPerRarity == null)
		{
			EpicLoot.LogWarning("Checking if effect without a ValuesPerRarity block is valueless (" + effectType + ")");
			return false;
		}
		ItemRarity[] all = Rarities.All;
		foreach (ItemRarity rarity in all)
		{
			if (effectDef.ValuesPerRarity.GetValueDefForRarity(rarity) != null)
			{
				return false;
			}
		}
		return true;
	}
}
