using System.Collections.Generic;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.ShardStones;
using UnityEngine;

namespace EpicLoot.Magic.MagicItemEffects.Helpers;

public static class ShardEffectDefinitions
{
	private class OverlayRecord
	{
		public MagicItemEffectDefinition Definition;

		public Dictionary<string, float> OriginalConfig;
	}

	private static readonly Dictionary<string, Dictionary<string, float>> EffectConfigs = new Dictionary<string, Dictionary<string, float>>
	{
		{
			MagicEffectType.Everflow,
			QueenEverflow.DefaultConfig
		},
		{
			MagicEffectType.PerfectDodge,
			PerfectDodge.DefaultConfig
		},
		{
			MagicEffectType.PerfectDodgeGivesSpeed,
			PerfectDodgeGivesSpeed.DefaultConfig
		},
		{
			MagicEffectType.LuckWhileFishing,
			LuckWhileFishing.DefaultConfig
		},
		{
			MagicEffectType.Mercenary,
			Mercenary.DefaultConfig
		},
		{
			MagicEffectType.Coinplated,
			Coinplated.DefaultConfig
		},
		{
			MagicEffectType.Wager,
			Wager.DefaultConfig
		},
		{
			MagicEffectType.Inspiration,
			Inspiration.DefaultConfig
		},
		{
			MagicEffectType.LuckyLoot,
			LuckyLoot.DefaultConfig
		},
		{
			MagicEffectType.Bloodrage,
			Bloodrage.DefaultConfig
		},
		{
			MagicEffectType.AdrenalineIncreasesHealthRegen,
			AdrenalineIncreasesHealthRegen.DefaultConfig
		},
		{
			MagicEffectType.RestingHealthRegen,
			RestingHealthRegen.DefaultConfig
		},
		{
			MagicEffectType.MeteorSummoner,
			MeteorSummoner.DefaultConfig
		},
		{
			MagicEffectType.ShockingCharge,
			EikthyrShockingCharge.DefaultConfig
		},
		{
			MagicEffectType.IcyRetribution,
			ModerIcyRetribution.DefaultConfig
		},
		{
			MagicEffectType.CorpseRot,
			BonemassCorpseRot.DefaultConfig
		},
		{
			MagicEffectType.ForestsAid,
			ElderForestsAid.DefaultConfig
		},
		{
			MagicEffectType.Trailblazer,
			Trailblazer.DefaultConfig
		},
		{
			MagicEffectType.AdrenalineFrostWave,
			AdrenalineFrostWave.DefaultConfig
		},
		{
			MagicEffectType.SummonBatWhenActivatingAdrenaline,
			SummonBatWhenActivatingAdrenaline.DefaultConfig
		},
		{
			MagicEffectType.StrikeCausesLightning,
			StrikeCausesLightning.DefaultConfig
		},
		{
			MagicEffectType.Conduit,
			Conduit.DefaultConfig
		},
		{
			MagicEffectType.HealthGainPerXDamageDone,
			HealthGainPerXDamageDone.DefaultConfig
		},
		{
			MagicEffectType.HealthOnEitrUse,
			HealthOnEitrUse.DefaultConfig
		},
		{
			MagicEffectType.Kindling,
			Kindling.DefaultConfig
		},
		{
			MagicEffectType.KillsReduceNextBloodCost,
			KillsReduceNextBloodCost.DefaultConfig
		},
		{
			MagicEffectType.GainAdrenalineWhenApplyingPoison,
			GainAdrenalineWhenApplyingPoison.DefaultConfig
		},
		{
			MagicEffectType.StormFury,
			StormFury.DefaultConfig
		},
		{
			MagicEffectType.RunningOnEmpty,
			RunningOnEmpty.DefaultConfig
		},
		{
			MagicEffectType.ChanceDoubleDamage,
			ChanceDoubleDamage.DefaultConfig
		},
		{
			MagicEffectType.ChanceToCritOnHit,
			ChanceToCritOnHit.DefaultConfig
		},
		{
			MagicEffectType.BloodDrinker,
			BloodDrinker.DefaultConfig
		},
		{
			MagicEffectType.TravelLight,
			TravelLight.DefaultConfig
		},
		{
			MagicEffectType.BurdenedBlock,
			BurdenedBlock.DefaultConfig
		},
		{
			MagicEffectType.EitrImbueAttack,
			EitrImbueAttack.DefaultConfig
		}
	};

	private static readonly HashSet<string> AdrenalinePoolEffects = new HashSet<string> { MagicEffectType.StormFury };

	private static readonly Dictionary<string, MagicItemEffectDefinition> Synthesized = new Dictionary<string, MagicItemEffectDefinition>();

	private static readonly List<OverlayRecord> Overlays = new List<OverlayRecord>();

	public static void RegisterShardEffectDefinitions()
	{
		RetractPreviousOutput();
		foreach (KeyValuePair<string, ShardEffectDefinition> item in CollectShardEffects())
		{
			if (MagicItemEffectDefinitions.AllDefinitions.TryGetValue(item.Key, out var value) && value != null)
			{
				ApplyConfigOverlay(value, item.Value);
				continue;
			}
			MagicItemEffectDefinition magicItemEffectDefinition = BuildDefinition(item.Key, item.Value);
			MagicItemEffectDefinitions.Add(magicItemEffectDefinition);
			Synthesized[item.Key] = magicItemEffectDefinition;
		}
		RestingHealthRegen.RefreshDisplayText();
	}

	private static void RetractPreviousOutput()
	{
		foreach (KeyValuePair<string, MagicItemEffectDefinition> item in Synthesized)
		{
			if (MagicItemEffectDefinitions.AllDefinitions.TryGetValue(item.Key, out var value) && value == item.Value)
			{
				MagicItemEffectDefinitions.AllDefinitions.Remove(item.Key);
			}
		}
		Synthesized.Clear();
		foreach (OverlayRecord overlay in Overlays)
		{
			if (MagicItemEffectDefinitions.AllDefinitions.TryGetValue(overlay.Definition.Type, out var value2) && value2 == overlay.Definition)
			{
				overlay.Definition.Config = overlay.OriginalConfig;
			}
		}
		Overlays.Clear();
	}

	private static void ApplyConfigOverlay(MagicItemEffectDefinition definition, ShardEffectDefinition shardEffect)
	{
		if (shardEffect.Config == null || shardEffect.Config.Count == 0)
		{
			return;
		}
		Overlays.Add(new OverlayRecord
		{
			Definition = definition,
			OriginalConfig = definition.Config
		});
		Dictionary<string, float> dictionary = ((definition.Config != null) ? new Dictionary<string, float>(definition.Config) : new Dictionary<string, float>());
		foreach (KeyValuePair<string, float> item in shardEffect.Config)
		{
			dictionary[item.Key] = item.Value;
		}
		definition.Config = dictionary;
		EpicLoot.Log($"Shard grid overlaid {shardEffect.Config.Count} Config key(s) onto the existing " + "'" + definition.Type + "' enchantment definition.");
	}

	private static Dictionary<string, ShardEffectDefinition> CollectShardEffects()
	{
		Dictionary<string, ShardEffectDefinition> result = new Dictionary<string, ShardEffectDefinition>();
		Dictionary<string, string> sources = new Dictionary<string, string>();
		foreach (KeyValuePair<ShardType, ShardDefinition> shardEffect in Shards.ShardDefinitions.ShardEffects)
		{
			ShardDefinition value = shardEffect.Value;
			if (value == null)
			{
				continue;
			}
			Consider(value.UniformEffect, $"{shardEffect.Key}/Uniform");
			if (value.TypeEffects == null)
			{
				continue;
			}
			foreach (KeyValuePair<ShardSlotCategory, ShardEffectDefinition> typeEffect in value.TypeEffects)
			{
				Consider(typeEffect.Value, $"{shardEffect.Key}/{typeEffect.Key}");
			}
		}
		return result;
		void Consider(ShardEffectDefinition effect, string source)
		{
			if (effect != null && !string.IsNullOrEmpty(effect.EffectType))
			{
				if (!result.ContainsKey(effect.EffectType))
				{
					result[effect.EffectType] = effect;
					sources[effect.EffectType] = source;
				}
				else if (!SameConfig(result[effect.EffectType].Config, effect.Config))
				{
					EpicLoot.LogWarning("Shard effect '" + effect.EffectType + "' is declared with conflicting Config blocks: " + sources[effect.EffectType] + " wins, " + source + " is ignored. Give every slot that declares this effect the same Config, or leave the duplicates empty.");
				}
			}
		}
	}

	private static bool SameConfig(Dictionary<string, float> a, Dictionary<string, float> b)
	{
		int num = a?.Count ?? 0;
		int num2 = b?.Count ?? 0;
		if (num != num2)
		{
			return false;
		}
		if (num == 0)
		{
			return true;
		}
		foreach (KeyValuePair<string, float> item in a)
		{
			if (!b.TryGetValue(item.Key, out var value) || !Mathf.Approximately(item.Value, value))
			{
				return false;
			}
		}
		return true;
	}

	private static MagicItemEffectDefinition BuildDefinition(string type, ShardEffectDefinition shardEffect)
	{
		string text = type.ToLowerInvariant();
		MagicItemEffectRequirements magicItemEffectRequirements = new MagicItemEffectRequirements
		{
			NoRoll = true
		};
		if (type.Contains("Adrenaline") || AdrenalinePoolEffects.Contains(type))
		{
			magicItemEffectRequirements.ItemHasAdrenaline = true;
		}
		return new MagicItemEffectDefinition
		{
			Type = type,
			DisplayText = "$mod_epicloot_me_" + text + "_display",
			Description = "$mod_epicloot_me_" + text + "_desc",
			Requirements = magicItemEffectRequirements,
			ValuesPerRarity = BuildValues(shardEffect.ValuesPerRarity),
			Config = BuildConfig(type, shardEffect.Config),
			CanBeAugmented = false,
			CanBeDisenchanted = false,
			CanBeRunified = false
		};
	}

	internal static Dictionary<string, float> ConfigWith(string type, Dictionary<string, float> authored)
	{
		return BuildConfig(type, authored);
	}

	private static Dictionary<string, float> BuildConfig(string type, Dictionary<string, float> authored)
	{
		Dictionary<string, float> dictionary = (EffectConfigs.TryGetValue(type, out var value) ? new Dictionary<string, float>(value) : new Dictionary<string, float>());
		if (authored != null)
		{
			foreach (KeyValuePair<string, float> item in authored)
			{
				dictionary[item.Key] = item.Value;
			}
		}
		return dictionary;
	}

	private static MagicItemEffectDefinition.ValuesPerRarityDef BuildValues(Dictionary<ItemRarity, float> valuesPerRarity)
	{
		return new MagicItemEffectDefinition.ValuesPerRarityDef
		{
			Magic = Value(valuesPerRarity, ItemRarity.Magic),
			Rare = Value(valuesPerRarity, ItemRarity.Rare),
			Epic = Value(valuesPerRarity, ItemRarity.Epic),
			Legendary = Value(valuesPerRarity, ItemRarity.Legendary),
			Mythic = Value(valuesPerRarity, ItemRarity.Mythic),
			Ancient = Value(valuesPerRarity, ItemRarity.Ancient)
		};
	}

	private static MagicItemEffectDefinition.ValueDef Value(Dictionary<ItemRarity, float> values, ItemRarity rarity)
	{
		if (values == null || !values.TryGetValue(rarity, out var value))
		{
			return null;
		}
		return new MagicItemEffectDefinition.ValueDef
		{
			MinValue = value,
			MaxValue = value,
			Increment = 1f
		};
	}
}
