using System.Collections.Generic;
using System.Linq;
using EpicLoot.LegendarySystem;

namespace EpicLoot.Compendium;

public static class EffectGroupsSection
{
	private class Source
	{
		public MagicItemEffect Effect;

		public ItemRarity Rarity;

		public string Line;
	}

	private const string CategoryColor = "#e0c080ff";

	private const string OtherCategory = "$mod_epicloot_effects_other";

	private static readonly (string Category, string[] Effects)[] Categories = new (string, string[])[9]
	{
		("$mod_epicloot_effects_onhit", new string[69]
		{
			MagicEffectType.ChanceToCritOnHit,
			MagicEffectType.ChanceDoubleDamage,
			MagicEffectType.Executioner,
			MagicEffectType.Opportunist,
			MagicEffectType.Assassin,
			MagicEffectType.Sniper,
			MagicEffectType.HeadHunter,
			MagicEffectType.Firebrand,
			MagicEffectType.StrikeCausesLightning,
			MagicEffectType.ChainLightning,
			MagicEffectType.ShockingCharge,
			MagicEffectType.StormFury,
			MagicEffectType.StormRider,
			MagicEffectType.FrostDamageAOE,
			MagicEffectType.IcyRetribution,
			MagicEffectType.Frostwalker,
			MagicEffectType.Earthshaker,
			MagicEffectType.KineticQuake,
			MagicEffectType.OverwhelmingLaunch,
			MagicEffectType.Paralyze,
			MagicEffectType.Slow,
			MagicEffectType.Vanish,
			MagicEffectType.Mercenary,
			MagicEffectType.NineSteps,
			MagicEffectType.Conduit,
			MagicEffectType.EitrWeave,
			MagicEffectType.OffSetAttack,
			MagicEffectType.Hexen,
			MagicEffectType.SpiritAnimal,
			MagicEffectType.MeteorSummoner,
			MagicEffectType.LifeSiphon,
			MagicEffectType.LifeGainOnHit,
			MagicEffectType.HealthGainPerXDamageDone,
			MagicEffectType.EitrLeech,
			MagicEffectType.StaminaOnKill,
			MagicEffectType.LifeAfterKill,
			MagicEffectType.IncreaseAllPoisonDamageDone,
			MagicEffectType.PhysToFire,
			MagicEffectType.PhysToFrost,
			MagicEffectType.PhysToLightning,
			MagicEffectType.PhysToPoison,
			MagicEffectType.PoisonToTrueDamage,
			MagicEffectType.ModifyDamage,
			MagicEffectType.ModifyDamageLowHealth,
			MagicEffectType.ModifyPhysicalDamage,
			MagicEffectType.ModifyElementalDamage,
			MagicEffectType.AddBluntDamage,
			MagicEffectType.AddSlashingDamage,
			MagicEffectType.AddPiercingDamage,
			MagicEffectType.AddFireDamage,
			MagicEffectType.AddFrostDamage,
			MagicEffectType.AddLightningDamage,
			MagicEffectType.AddPoisonDamage,
			MagicEffectType.AddSpiritDamage,
			MagicEffectType.SpellSword,
			MagicEffectType.CoinHoarder,
			MagicEffectType.DodgeBuff,
			MagicEffectType.EitrInfusion,
			MagicEffectType.EitrImbueAttack,
			MagicEffectType.IncreaseDamageDuringDaytime,
			MagicEffectType.IncreaseDamageDuringNighttime,
			MagicEffectType.DamageBonusFromPlayerWeight,
			MagicEffectType.DamageIncreaseFromMovementPenalty,
			MagicEffectType.IncreaseHarvestDamage,
			MagicEffectType.ConvertPhysicalDamageToLightning,
			MagicEffectType.CoilingVenom,
			MagicEffectType.IcyWeight,
			MagicEffectType.ReduceArmorIncreaseDamage,
			MagicEffectType.NecroticFire
		}),
		("$mod_epicloot_effects_onblock", new string[22]
		{
			MagicEffectType.StaggerOnBlock,
			MagicEffectType.LuckyBlock,
			MagicEffectType.AnchoredBlock,
			MagicEffectType.BloodBaseBlock,
			MagicEffectType.BloodStaggerBlock,
			MagicEffectType.BurdenedBlock,
			MagicEffectType.DayBlocker,
			MagicEffectType.NightBlocker,
			MagicEffectType.PhysToFireOnBlock,
			MagicEffectType.PhysToFrostOnBlock,
			MagicEffectType.PhysToLightningOnBlock,
			MagicEffectType.PhysToPoisonOnBlock,
			MagicEffectType.EitrBarrier,
			MagicEffectType.EitrShield,
			MagicEffectType.Warding,
			MagicEffectType.ElementalWarding,
			MagicEffectType.Bulwark,
			MagicEffectType.Immovable,
			MagicEffectType.ReduceStaggerTaken,
			MagicEffectType.LifeGainOnBlock,
			MagicEffectType.EitrGainOnBlock,
			MagicEffectType.StaminaGainOnBlock
		}),
		("$mod_epicloot_effects_ondodge", new string[7]
		{
			MagicEffectType.PerfectDodge,
			MagicEffectType.PerfectDodgeGivesHealth,
			MagicEffectType.PerfectDodgeGivesStamina,
			MagicEffectType.PerfectDodgeGivesEitr,
			MagicEffectType.PerfectDodgeGivesSpeed,
			MagicEffectType.DecreaseDodgeCost,
			MagicEffectType.ModifyDodgeStaminaUse
		}),
		("$mod_epicloot_effects_adrenaline", new string[11]
		{
			MagicEffectType.AdrenalineCharge,
			MagicEffectType.AdrenalineFrostWave,
			MagicEffectType.AdrenalineIncreasesHealthRegen,
			MagicEffectType.BurningAdrenaline,
			MagicEffectType.DamageTakenGivesAdrenaline,
			MagicEffectType.EitrUseGivesAdrenaline,
			MagicEffectType.GainAdrenalineFromHarvesting,
			MagicEffectType.GainAdrenalineWhenApplyingPoison,
			MagicEffectType.GainAdrenalineWhenSacrificingHealth,
			MagicEffectType.UseAdrenalineAsStamina,
			MagicEffectType.SummonBatWhenActivatingAdrenaline
		}),
		("$mod_epicloot_effects_protection", new string[16]
		{
			MagicEffectType.HealthOnEitrUse,
			MagicEffectType.StaminaReturnFromEitr,
			MagicEffectType.GainEitrWhenSacrificingHealth,
			MagicEffectType.Everflow,
			MagicEffectType.RunningOnEmpty,
			MagicEffectType.Undying,
			MagicEffectType.Kindling,
			MagicEffectType.DamageReductionAtNight,
			MagicEffectType.DayArmor,
			MagicEffectType.ArmorFromMovementPenalty,
			MagicEffectType.Coinplated,
			MagicEffectType.FeatherFall,
			MagicEffectType.ReduceFallDamage,
			MagicEffectType.IncreaseHeatResistance,
			MagicEffectType.Warmth,
			MagicEffectType.Waterproof
		}),
		("$mod_epicloot_effects_ranged", new string[21]
		{
			MagicEffectType.QuickDraw,
			MagicEffectType.DoubleMagicShot,
			MagicEffectType.TripleBowShot,
			MagicEffectType.ExplosiveArrows,
			MagicEffectType.PiercingBolts,
			MagicEffectType.ElementalArchery,
			MagicEffectType.Artillery,
			MagicEffectType.AmmoConservation,
			MagicEffectType.ModifyProjectileSpeed,
			MagicEffectType.ModifyFireRate,
			MagicEffectType.ModifyMagicFireRate,
			MagicEffectType.ReduceEitrCost,
			MagicEffectType.ConvertEitrCostToStaminaCost,
			MagicEffectType.ConsumeEitrFirstForBloodCosts,
			MagicEffectType.KillsReduceNextBloodCost,
			MagicEffectType.ShieldThrow,
			MagicEffectType.Throwable,
			MagicEffectType.RecallWeapon,
			MagicEffectType.HomingMissile,
			MagicEffectType.ModifySummonDamage,
			MagicEffectType.ModifySummonHealth
		}),
		("$mod_epicloot_effects_movement", new string[10]
		{
			MagicEffectType.ModifySprintStaminaUse,
			MagicEffectType.ModifyJumpStaminaUse,
			MagicEffectType.DoubleJump,
			MagicEffectType.BurningSpeed,
			MagicEffectType.Trailblazer,
			MagicEffectType.SailingSpeed,
			MagicEffectType.DaySailingSpeed,
			MagicEffectType.ModifyGrapplePullSpeed,
			MagicEffectType.ModifyGrappleFlightTime,
			MagicEffectType.Megingjord
		}),
		("$mod_epicloot_effects_gathering", new string[14]
		{
			MagicEffectType.IncreaseMiningDrop,
			MagicEffectType.IncreaseTreeDrop,
			MagicEffectType.BountifulHarvest,
			MagicEffectType.HelsHarvest,
			MagicEffectType.ForestsAid,
			MagicEffectType.GreenThumb,
			MagicEffectType.QuarryMark,
			MagicEffectType.CorpseRot,
			MagicEffectType.LuckyCraft,
			MagicEffectType.FreeBuild,
			MagicEffectType.ModifyBuildDistance,
			MagicEffectType.RollCleanse,
			MagicEffectType.LuckWhileFishing,
			MagicEffectType.ReduceFishingStaminaCost
		}),
		("$mod_epicloot_effects_utility", new string[23]
		{
			MagicEffectType.ModifyNoise,
			MagicEffectType.ModifyPickupRange,
			MagicEffectType.ModifyDiscoveryRadius,
			MagicEffectType.DayDiscovery,
			MagicEffectType.ModifyWispRange,
			MagicEffectType.Glowing,
			MagicEffectType.Comfortable,
			MagicEffectType.Apportation,
			MagicEffectType.Luck,
			MagicEffectType.LuckyLoot,
			MagicEffectType.Riches,
			MagicEffectType.Prosperity,
			MagicEffectType.Wager,
			MagicEffectType.Andvaranaut,
			MagicEffectType.SkuldsThread,
			MagicEffectType.Wishbone,
			MagicEffectType.DvergerCirclet,
			MagicEffectType.DecreaseForsakenCooldown,
			MagicEffectType.DecreaseMeadCooldown,
			MagicEffectType.InstantMead,
			MagicEffectType.AutoMead,
			MagicEffectType.PotionEfficacy,
			MagicEffectType.ModifyLowHealth
		})
	};

	private static readonly HashSet<string> Hidden = new HashSet<string>
	{
		MagicEffectType.ModifyDurability,
		MagicEffectType.Indestructible,
		MagicEffectType.Weightless,
		MagicEffectType.ReduceWeight
	};

	private static readonly Dictionary<string, string> CategoryOf = (from x in Categories.SelectMany(((string Category, string[] Effects) c) => c.Effects.Select((string e) => (e: e, Category: c.Category)))
		group x by x.e).ToDictionary((IGrouping<string, (string e, string Category)> g) => g.Key, (IGrouping<string, (string e, string Category)> g) => g.First().Category);

	public static void Build(MagicPages instance)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer)
		{
			return;
		}
		Dictionary<string, List<Source>> dictionary = new Dictionary<string, List<Source>>();
		foreach (ItemDrop.ItemData item in localPlayer.GetMagicEquipment())
		{
			foreach (MagicItemEffect effect in item.GetMagicItem().GetEffects(null, includeSocketed: true))
			{
				Add(dictionary, effect, item.GetRarity(), MagicItem.GetEffectText(effect, item.GetRarity(), showRange: false) + " (" + item.GetDecoratedName() + ")");
			}
		}
		foreach (LegendarySetProgress item2 in SetBonusEvaluator.GetEquippedSetProgress(localPlayer))
		{
			foreach (SetBonusInfo setBonuse in item2.Set.SetBonuses)
			{
				ItemRarity? itemRarity = ((setBonuse.Effect == null) ? ((ItemRarity?)null) : item2.GetTier(setBonuse));
				if (itemRarity.HasValue)
				{
					MagicItemEffect magicItemEffect = new MagicItemEffect(setBonuse.Effect.Type, SetBonusEvaluator.GetBonusValue(setBonuse, itemRarity.Value));
					MagicItemEffectDefinition effectDef = MagicItemEffectDefinitions.Get(magicItemEffect.EffectType);
					Add(dictionary, magicItemEffect, itemRarity.Value, MagicItem.GetEffectText(effectDef, magicItemEffect.EffectValue) + " (" + item2.Set.Name + ")");
				}
			}
		}
		Dictionary<string, List<string>> dictionary2 = new Dictionary<string, List<string>>();
		foreach (string key2 in dictionary.Keys)
		{
			if (!StatSourceLines.Shown.Contains(key2) && !Hidden.Contains(key2))
			{
				string key = (CategoryOf.TryGetValue(key2, out var value) ? value : "$mod_epicloot_effects_other");
				if (!dictionary2.TryGetValue(key, out var value2))
				{
					value2 = new List<string>();
					dictionary2.Add(key, value2);
				}
				value2.Add(key2);
			}
		}
		if (dictionary2.Count == 0)
		{
			return;
		}
		instance.MagicPagesTextArea.Add("");
		instance.MagicPagesTextArea.Add($"<size={24}>$mod_epicloot_misc_header</size>");
		foreach (string item3 in Categories.Select(((string Category, string[] Effects) x) => x.Category).Concat(new string[1] { "$mod_epicloot_effects_other" }))
		{
			if (!dictionary2.TryGetValue(item3, out var value3))
			{
				continue;
			}
			instance.MagicPagesTextArea.Add(string.Format("<size={0}><color={1}>{2}</color></size>", 20, "#e0c080ff", item3));
			foreach (string item4 in value3)
			{
				AddGroup(instance, item4, dictionary[item4]);
			}
		}
	}

	private static void Add(Dictionary<string, List<Source>> byEffect, MagicItemEffect effect, ItemRarity rarity, string line)
	{
		if (!byEffect.TryGetValue(effect.EffectType, out var value))
		{
			value = new List<Source>();
			byEffect.Add(effect.EffectType, value);
		}
		value.Add(new Source
		{
			Effect = effect,
			Rarity = rarity,
			Line = line
		});
	}

	private static void AddGroup(MagicPages instance, string effectType, List<Source> sources)
	{
		MagicItemEffectDefinition effectDef = MagicItemEffectDefinitions.Get(effectType);
		float value = sources.Sum((Source x) => x.Effect.EffectValue);
		string effectText = MagicItem.GetEffectText(effectDef, value);
		ItemRarity rarity = (ItemRarity)sources.Max((Source x) => (int)x.Rarity);
		bool flag = StatSourceLines.IsDormant(effectType);
		string lineColor = (flag ? "#6f6f6fff" : "#c0c0c0ff");
		string arg = (flag ? ("<color=#6f6f6fff><i>" + effectText + "</i></color>") : ("<color=" + EpicLoot.GetRarityColor(rarity) + ">" + effectText + "</color>"));
		string[] content = sources.Select((Source x) => " <color=" + lineColor + ">- " + x.Line + "</color>").ToArray();
		instance.MagicPagesTextArea.Add($"<size={18}>{arg}</size>", content);
	}
}
