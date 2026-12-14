using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using ImpactfulSkills.common;
using ImpactfulSkills.compatibility;
using Jotunn.Configs;
using Jotunn.Managers;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class AnimalWhisper
{
	[HarmonyPatch(typeof(Procreation), "MakePregnant")]
	public static class AnimalPregnancyXP
	{
		private static void Postfix(Procreation __instance)
		{
			if (ValConfig.EnableAnimalWhisper.Value)
			{
				ValConfig.ReportBreeding(__instance, false);
			}
		}
	}

	[HarmonyPatch(typeof(Procreation), "Procreate")]
	public static class AnimalBirthXP
	{
		private static void Prefix(Procreation __instance, out bool __state)
		{
			__state = ValConfig.EnableAnimalWhisper.Value && __instance.IsPregnant();
		}

		private static void Postfix(Procreation __instance, bool __state)
		{
			if (__state && !__instance.IsPregnant())
			{
				ValConfig.ReportBreeding(__instance, true);
			}
		}
	}

	[HarmonyPatch(typeof(Game), "Start")]
	public static class RegisterTamingXPRPC
	{
		private static void Postfix()
		{
			ZRoutedRpc.instance.Register<ZDOID>(AllInOne.NetworkProtocol.Taming, RPC_TamingXP);
		}
	}

	[HarmonyPatch(typeof(Tameable), "DecreaseRemainingTime")]
	public static class IncreaseTamingSpeed
	{
		private static void Prefix(Tameable __instance, ref float time)
		{
			if (ValConfig.EnableAnimalWhisper.Value)
			{
				Player closestPlayer = Player.GetClosestPlayer(__instance.transform.position, 30f);
				if (!(closestPlayer == null) && !(closestPlayer.m_nview == null) && closestPlayer.m_nview.IsValid())
				{
					float num = AnimalTaming.PublishedSkillFactor(closestPlayer);
					float num2 = time * (1f + num * (ValConfig.AnimalTamingSpeedFactor.Value - 1f));
					Logger.LogDebug($"animal taming remaining time {time}, modified: {num2} by {closestPlayer.GetPlayerName()}");
					time = num2;
					ZRoutedRpc.instance.InvokeRoutedRPC(closestPlayer.m_nview.GetZDO().GetOwner(), AllInOne.NetworkProtocol.Taming, __instance.m_nview.GetZDO().m_uid);
				}
			}
		}
	}

	private class HiveBonus
	{
		public int level;

		public int bonus;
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
			if (ValConfig.EnableBeeBonuses.Value && __instance.m_nview.IsOwner())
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
			if (!AllInOne.Settings.Ready || !ValConfig.EnableBeeBiomeUnrestricted.Value || !__instance.m_nview || !__instance.m_nview.IsValid())
			{
				return true;
			}
			if (AllInOne.Upgrade46.Flag(__instance.m_nview, AllInOne.SaveKeys.SkillHive, "IS_BHIVE"))
			{
				__result = true;
				return false;
			}
			if (__instance.m_nview.IsOwner() && Player.m_localPlayer && Player.m_localPlayer.GetSkillLevel(AnimalHandling) >= (float)ValConfig.BeeBiomeUnrestrictedLevel.Value)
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
			if (!ValConfig.EnableAnimalWhisper.Value || __instance == null || __result == null || __result.Count == 0 || Player.m_localPlayer == null)
			{
				return;
			}
			Character component = __instance.GetComponent<Character>();
			if (component == null || !component.IsTamed())
			{
				return;
			}
			float num = Vector3.Distance(Player.m_localPlayer.transform.position, __instance.transform.position);
			if (num > ValConfig.AnimalHandlingLootRange.Value)
			{
				Logger.LogDebug($"Player too far away from the tamed creature for increased loot: {num}");
				return;
			}
			float num2 = (ValConfig.TamedAnimalLootIncreaseFactor.Value - 1f) * Player.m_localPlayer.GetBonusSkillFactor(AnimalHandling, ValConfig.AnimalHandlingBonusesPastLevel100);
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
			if (ValConfig.EnableAnimalWhisper.Value && !(Player.m_localPlayer == null) && !(__instance == null))
			{
				Character component = __instance.gameObject.GetComponent<Character>();
				if ((object)component != null && component.IsTamed() && !(Vector3.Distance(Player.m_localPlayer.transform.position, __instance.transform.position) > ValConfig.AnimalHandlingLootRange.Value))
				{
					Player.m_localPlayer.RaiseSkill(AnimalHandling, ValConfig.AnimalTamingSkillGainRate.Value);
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
		SkillConfig skillConfig = new SkillConfig();
		skillConfig.Name = "$skill_AnimalHandling";
		skillConfig.Description = "$skill_AnimalHandling_description";
		skillConfig.Icon = ImpactfulSkills.EmbeddedResourceBundle.LoadAsset<Sprite>("Assets/Custom/Icons/skill_icons/animalWhisper.png");
		skillConfig.Identifier = "midnightsfx.animalwhisper";
		skillConfig.IncreaseStep = 0.1f;
		AnimalHandling = SkillManager.Instance.AddSkill(skillConfig);
		ConsoleSkillNames.Register(skillConfig);
	}

	private static void RPC_TamingXP(long sender, ZDOID id)
	{
		var animal = ZDOMan.instance?.GetZDO(id);
		if (!AllInOne.Settings.Ready || !Player.m_localPlayer || animal == null || animal.GetOwner() != sender ||
			Vector3.Distance(animal.GetPosition(), Player.m_localPlayer.transform.position) > 30 ||
			!ZNetScene.instance.GetPrefab(animal.GetPrefab())?.GetComponent<Tameable>()) return;
		if (ValConfig.EnableAnimalWhisper.Value && !(Player.m_localPlayer == null))
		{
			Player.m_localPlayer.RaiseSkill(AnimalHandling, ValConfig.AnimalTamingSkillGainRate.Value);
		}
	}

	public static void GrantHoneyHarvestXP(int honey)
	{
		if (ValConfig.EnableBeeBonuses.Value && !(Player.m_localPlayer == null) && honey > 0)
		{
			Player.m_localPlayer.RaiseSkill(AnimalHandling, (float)honey * ValConfig.BeeHarvestXP.Value);
		}
	}

	public static int HoneyHarvestBonus(int honey)
	{
		if (!ValConfig.EnableBeeBonuses.Value || Player.m_localPlayer == null || honey <= 0)
		{
			return 0;
		}
		if (Player.m_localPlayer.GetSkillLevel(AnimalHandling) < (float)ValConfig.BetterBeesLevel.Value)
		{
			return 0;
		}
		return RollBonusAmount((float)honey * ValConfig.BeeHoneyOutputIncreaseBySkill.Value * Player.m_localPlayer.GetBonusSkillFactor(AnimalHandling, ValConfig.AnimalHandlingBonusesPastLevel100));
	}

	internal static int ShownHoneyBonus(Beehive hive, int level)
	{
		if (hive_bonuses.TryGetValue(hive, out var value) && value.level == level)
		{
			return value.bonus;
		}
		int num = HoneyHarvestBonus(level);
		if (ZenBeehive.HandlesExtraction)
		{
			num = Mathf.Clamp(num, 0, ZenBeehive.StackRoom(hive, level));
		}
		RememberShownHoneyBonus(hive, level, num);
		return num;
	}

	internal static void RememberShownHoneyBonus(Beehive hive, int level, int bonus)
	{
		if (hive_bonuses.TryGetValue(hive, out var value))
		{
			value.level = level;
			value.bonus = bonus;
		}
		else
		{
			hive_bonuses.Add(hive, new HiveBonus
			{
				level = level,
				bonus = bonus
			});
		}
	}

	private static void HarvesterCollects(Beehive hive, int honey)
	{
		if (!ValConfig.EnableBeeBonuses.Value || Player.m_localPlayer == null || hive == null)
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
		if (!ValConfig.AnimalHandlingFractionalDropsAsChance.Value)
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
