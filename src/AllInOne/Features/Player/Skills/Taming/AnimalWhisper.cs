using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

public static class AnimalWhisper
{
	internal static bool PerksActive => Settings.Ready && SkillServices.Settings.Taming.Perks &&
		SkillRegistry.IsSkillEnabled(AnimalHandling);
	private static bool Bees => PerksActive && PerkConfig.EnableBeeBonuses.Value;

	[HarmonyPatch(typeof(Procreation), "MakePregnant")]
	public static class AnimalPregnancyXP
	{
		private static void Prefix(Procreation __instance, out bool __state) => __state = __instance.IsPregnant();

		private static void Postfix(Procreation __instance, bool __state)
		{
			if (!__state && __instance.IsPregnant() && SkillServices.Settings.Taming.Enabled && !MonsterMayhemTamingCompat.OwnsTamingRuntime)
			{
				BreedingRewards.ReportBreeding(__instance, false);
			}
		}
	}

	[HarmonyPatch(typeof(Procreation), "Procreate")]
	public static class AnimalBirthXP
	{
		private static void Prefix(Procreation __instance, out bool __state)
		{
			__state = PerksActive && __instance.IsPregnant();
		}

		private static void Postfix(Procreation __instance, bool __state)
		{
			if (__state && !__instance.IsPregnant())
			{
				BreedingRewards.ReportBreeding(__instance, true);
			}
		}
	}

	private class HiveBonus
	{
		public int level;

		public int bonus;

		public float rate;

		public bool fractional;
	}

	[HarmonyPatch(typeof(Beehive), "Awake")]
	public static class RegisterHoneyHarvestedRPC
	{
		public static void Postfix(Beehive __instance)
		{
			if (!(__instance.m_nview == null) && __instance.m_nview.GetZDO() != null)
			{
				__instance.m_nview.Register(AllInOne.NetworkProtocol.Honey, delegate(long sender, int honey)
				{
					if (__instance.m_nview.IsValid() && __instance.m_nview.GetZDO().GetOwner() == sender && honey > 0 && honey <= __instance.m_maxHoney)
						HarvesterCollects(__instance, honey);
				});
			}
		}
	}

	[HarmonyPatch(typeof(Beehive), "RPC_Extract")]
	public static class BetterBeeProduction
	{
		public static void Prefix(Beehive __instance, long caller)
		{
			if (Bees && __instance.m_nview.IsOwner())
			{
				int honeyLevel = __instance.GetHoneyLevel();
				if (honeyLevel > 0)
				{
					__instance.m_nview.InvokeRPC(caller, AllInOne.NetworkProtocol.Honey, honeyLevel);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Beehive), "GetHoverText")]
	public static class HiveHoverShowsBonus
	{
		private static bool Prepare()
		{
			return HoneyBonusActive;
		}

		private static void Prefix(Beehive __instance)
		{
			armed_hive = __instance;
		}

		private static void Postfix()
		{
			armed_hive = null;
		}
	}

	[HarmonyPatch(typeof(Beehive), "GetHoneyLevel")]
	public static class BeeHivesMoreProductionBySkill
	{
		public static void Postfix(Beehive __instance, ref int __result)
		{
			if (!(armed_hive == null) && !(__instance != armed_hive))
			{
				armed_hive = null;
				if (__result > 0)
				{
					__result += ShownHoneyBonus(__instance, __result);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Beehive), "CheckBiome")]
	public static class BehivesInAnyBiome
	{
		public static bool Prefix(Beehive __instance, ref bool __result)
		{
			if (!PerksActive || !PerkConfig.EnableBeeBiomeUnrestricted.Value || !__instance.m_nview || !__instance.m_nview.IsValid())
			{
				return true;
			}
			if (AllInOne.Upgrade46.Flag(__instance.m_nview, AllInOne.SaveKeys.SkillHive, "IS_BHIVE"))
			{
				__result = true;
				return false;
			}
			if (__instance.m_nview.IsOwner() && Player.m_localPlayer && Player.m_localPlayer.GetSkillLevel(AnimalHandling) >= (float)PerkConfig.BeeBiomeUnrestrictedLevel.Value)
			{
				__instance.m_nview.GetZDO().Set(AllInOne.SaveKeys.SkillHive, value: true);
				__result = true;
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(CharacterDrop), "GenerateDropList")]
	public static class ScaleTamedAnimalLoot
	{
		[HarmonyPriority(0)]
		private static void Postfix(CharacterDrop __instance, List<KeyValuePair<GameObject, int>> __result)
		{
			if (!PerksActive || __instance == null || __result == null || __result.Count == 0 || Player.m_localPlayer == null)
			{
				return;
			}
			Character component = __instance.GetComponent<Character>();
			if (component == null || !component.IsTamed())
			{
				return;
			}
			float num = Vector3.Distance(Player.m_localPlayer.transform.position, __instance.transform.position);
			if (num > PerkConfig.AnimalHandlingLootRange.Value)
			{
				Logger.LogDebug($"Player too far away from the tamed creature for increased loot: {num}");
				return;
			}
			float num2 = (PerkConfig.TamedAnimalLootIncreaseFactor.Value - 1f) * Player.m_localPlayer.GetBonusSkillFactor(AnimalHandling, PerkConfig.AnimalHandlingBonusesPastLevel100);
			if (num2 <= 0f)
			{
				return;
			}
			for (int i = 0; i < __result.Count; i++)
			{
				KeyValuePair<GameObject, int> keyValuePair = __result[i];
				if (!(keyValuePair.Key == null) && keyValuePair.Value > 0)
				{
					int num3 = RollBonusAmount((float)keyValuePair.Value * num2);
					if (num3 > 0)
					{
						int num4 = Mathf.Min(keyValuePair.Value + num3, Mathf.Max(100, keyValuePair.Value));
						Logger.LogDebug($"AnimalWhisper loot scaling {keyValuePair.Key.name}: {keyValuePair.Value} -> {num4}");
						__result[i] = new KeyValuePair<GameObject, int>(keyValuePair.Key, num4);
					}
				}
			}
		}
	}

	[HarmonyPatch(typeof(Tameable), "OnDeath")]
	public static class TamedAnimalSlaughterXP
	{
		private static void Postfix(Tameable __instance)
		{
			if (PerksActive && !(Player.m_localPlayer == null) && !(__instance == null))
			{
				Character component = __instance.gameObject.GetComponent<Character>();
				if ((object)component != null && component.IsTamed() && !(Vector3.Distance(Player.m_localPlayer.transform.position, __instance.transform.position) > PerkConfig.AnimalHandlingLootRange.Value))
				{
					Award(Player.m_localPlayer, PerkConfig.AnimalTamingSkillGainRate.Value, "Slaughter");
				}
			}
		}
	}

	public static Skills.SkillType AnimalHandling = Skills.SkillType.None;

	private static readonly ConditionalWeakTable<Beehive, HiveBonus> hive_bonuses = new ConditionalWeakTable<Beehive, HiveBonus>();

	internal static Beehive armed_hive;

	private const string HoneyHarvestedRPC = AllInOne.NetworkProtocol.Honey;

	private static bool HoneyBonusActive
	{
		get
		{
			if (ZenBeehive.HandlesExtraction)
			{
				return ZenBeehive.BonusSupported;
			}
			return true;
		}
	}

	public static void SetupAnimalSkill()
	{
		AnimalHandling = (Skills.SkillType)SkillPairs.Taming;
		SkillServices.Settings.HookCustomSkillEnablement(PerkConfig.EnableAnimalWhisper, SkillPairs.Taming);
	}

	internal static void Award(Player player, float amount, string source) =>
		SkillXpRouter.Raise(player, AnimalHandling, SkillPairs.LegacyAmount(SkillPairs.Taming, amount), source);

	public static void GrantHoneyHarvestXP(int honey)
	{
		if (Bees && !(Player.m_localPlayer == null) && honey > 0)
		{
			Award(Player.m_localPlayer, honey * PerkConfig.BeeHarvestXP.Value, "Bee harvest");
		}
	}

	private static float HoneyBonusRate()
	{
		var player = Player.m_localPlayer;
		if (!Bees || player == null || (!PerkConfig.LinearRewards.Value &&
			player.GetSkillLevel(AnimalHandling) < PerkConfig.BetterBeesLevel.Value)) return 0f;
		return PerkConfig.BeeHoneyOutputIncreaseBySkill.Value *
			player.GetBonusSkillFactor(AnimalHandling, PerkConfig.AnimalHandlingBonusesPastLevel100);
	}

	internal static int ShownHoneyBonus(Beehive hive, int level)
	{
		if (!Bees || level <= 0) return 0;
		float rate = HoneyBonusRate();
		if (hive_bonuses.TryGetValue(hive, out var value) && value.level == level && value.rate == rate &&
			value.fractional == PerkConfig.AnimalHandlingFractionalDropsAsChance.Value) return value.bonus;
		int bonus = RollBonusAmount(level * rate);
		if (ZenBeehive.HandlesExtraction) bonus = Mathf.Clamp(bonus, 0, ZenBeehive.StackRoom(hive, level));
		RememberShownHoneyBonus(hive, level, bonus, rate);
		return bonus;
	}

	internal static void RememberShownHoneyBonus(Beehive hive, int level, int bonus, float? rate = null)
	{
		if (!Bees) return;
		if (!hive_bonuses.TryGetValue(hive, out var value))
		{
			value = new HiveBonus();
			hive_bonuses.Add(hive, value);
		}
		value.level = level;
		value.bonus = bonus;
		value.rate = rate ?? HoneyBonusRate();
		value.fractional = PerkConfig.AnimalHandlingFractionalDropsAsChance.Value;
	}

	private static void HarvesterCollects(Beehive hive, int honey)
	{
		if (!Bees || Player.m_localPlayer == null || hive == null)
		{
			return;
		}
		honey = Mathf.Clamp(honey, 0, hive.m_maxHoney);
		if (honey <= 0)
		{
			return;
		}
		int num = 0;
		if (HoneyBonusActive)
		{
			num = ShownHoneyBonus(hive, honey);
			hive_bonuses.Remove(hive);
		}
		if (num > 0 && hive.m_honeyItem != null && hive.m_spawnPoint != null)
		{
			for (int i = 0; i < num; i++)
			{
				Vector2 vector = Random.insideUnitCircle * 0.5f;
				Vector3 position = hive.m_spawnPoint.position + new Vector3(vector.x, 0.25f * (float)(honey + i), vector.y);
				Object.Instantiate(hive.m_honeyItem, position, Quaternion.identity).SetStack(Game.instance.ScaleDrops(hive.m_honeyItem.m_itemData, 1));
			}
			Game.instance.IncrementPlayerStat(PlayerStatType.BeesHarvested, num);
		}
		GrantHoneyHarvestXP(honey + num);
	}

	private static int RollBonusAmount(float bonus)
	{
		if (bonus <= 0f)
		{
			return 0;
		}
		if (!PerkConfig.AnimalHandlingFractionalDropsAsChance.Value)
		{
			return Mathf.RoundToInt(bonus);
		}
		int num = Mathf.FloorToInt(bonus);
		float num2 = bonus - (float)num;
		if (num2 > 0f && Random.value < num2)
		{
			num++;
		}
		return num;
	}
}
