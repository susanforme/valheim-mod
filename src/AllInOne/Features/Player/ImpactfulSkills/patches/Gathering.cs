using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection.Emit;
using HarmonyLib;
using ImpactfulSkills.common;
using UnityEngine;

namespace ImpactfulSkills.patches;

public static class Gathering
{
	[HarmonyPatch(typeof(Pickable))]
	public static class DisableVanillaGatheringLuck
	{
		[HarmonyTranspiler]
		[HarmonyPatch("Interact")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions, generator);
			if (!codeMatcher.TryMatchStartForward("Unable remove vanilla pickable luckydrop.", new CodeMatch(OpCodes.Ldc_I4_0), new CodeMatch(OpCodes.Stloc_0), new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pickable), "m_picked"))))
			{
				return codeMatcher.Instructions();
			}
			int pos = codeMatcher.Pos;
			if (!codeMatcher.TryMatchStartForward("Unable remove vanilla pickable luckydrop.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Pickable), "m_maxLevelBonusChance")), new CodeMatch(OpCodes.Mul), new CodeMatch((CodeInstruction instr) => instr.opcode == OpCodes.Bge_Un || instr.opcode == OpCodes.Bge_Un_S)))
			{
				return codeMatcher.Instructions();
			}
			if (!(codeMatcher.InstructionAt(2).operand is Label label))
			{
				Logger.LogWarning("Unable remove vanilla pickable luckydrop. Vanilla's bonus roll no longer branches to a label. Skipping this patch.");
				return codeMatcher.Instructions();
			}
			codeMatcher.Start().Advance(pos + 2).CreateLabel(out var label2);
			codeMatcher.Insert(new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Func<Pickable, bool>>(UseGatheringLuck), new CodeInstruction(OpCodes.Brfalse, label2), new CodeInstruction(OpCodes.Ldarg_0), new CodeInstruction(OpCodes.Ldarg_1), Transpilers.EmitDelegate<Func<Pickable, Humanoid, int>>(DetermineExtraDrops), new CodeInstruction(OpCodes.Stloc_0), new CodeInstruction(OpCodes.Br, label));
			return codeMatcher.Instructions();
		}

		private static bool UseGatheringLuck(Pickable pickable)
		{
			if (!ValConfig.EnableGathering.Value)
			{
				return false;
			}
			Skills.SkillType pickRaiseSkill = pickable.m_pickRaiseSkill;
			if (pickRaiseSkill == Skills.SkillType.None || pickRaiseSkill == Skills.SkillType.Farming)
			{
				return true;
			}
			if (pickable.m_itemPrefab != null)
			{
				return IsAllowedPickable(pickable);
			}
			return false;
		}

		private static int DetermineExtraDrops(Pickable __instance, Humanoid character)
		{
			if (Player.m_localPlayer == null || __instance.m_picked || __instance.m_itemPrefab == null)
			{
				return 0;
			}
			if (!IsAllowedPickable(__instance))
			{
				Logger.LogDebug("Pickable is not an allowed gathering item.");
				RecordHarvest(__instance, character, 0);
				return 0;
			}
			float num = 0.5f * Player.m_localPlayer.GetBonusSkillLevel(Skills.SkillType.Farming, ValConfig.FarmingBonusesPastLevel100);
			float num2 = UnityEngine.Random.Range(0f, 50f);
			float num3 = num2 + num;
			int num4 = 0;
			Logger.LogDebug($"Gathering roll: luck: {num2} skill: {num}");
			foreach (float luck_level in luck_levels)
			{
				if (num3 > luck_level)
				{
					num4++;
					Logger.LogDebug($"Gathering Luck roll: {num3} > {luck_level}");
					continue;
				}
				break;
			}
			Logger.LogDebug($"Gathering Luck, drop total: {num4}");
			if (num4 > 0)
			{
				Vector3 basePos = __instance.transform.position + Vector3.up * __instance.m_spawnOffset;
				Logger.LogDebug($"Spawning extra drops {num4}");
				DamageText.instance.ShowText(DamageText.TextType.Bonus, __instance.transform.position + Vector3.up * __instance.m_spawnOffset, $"+{num4}", player: true);
				__instance.m_bonusEffect.Create(basePos, Quaternion.identity);
			}
			RecordHarvest(__instance, character, num4);
			Player.m_localPlayer.RaiseSkill(Skills.SkillType.Farming, 1 + num4);
			return num4;
		}

		private static void RecordHarvest(Pickable pickable, Humanoid character, int extraDrops)
		{
			if (character is Player && !pickable.m_pickedLocal)
			{
				int num = 1 + extraDrops;
				if (pickable.m_harvestStat != PlayerStatType.None)
				{
					Game.instance.IncrementPlayerStat(pickable.m_harvestStat, num);
				}
				Game.instance.GetPlayerProfile().IncrementStatPickable(pickable.m_itemPrefab.name, num);
			}
		}
	}

	[HarmonyPatch(typeof(Attack))]
	public static class HarvestRangeIncreasesScythe
	{
		[HarmonyTranspiler]
		[HarmonyPatch("DoMeleeAttack")]
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			CodeMatcher codeMatcher = new CodeMatcher(instructions);
			if (codeMatcher.TryMatchStartForward("Unable to increase vanilla harvest max range.", new CodeMatch(OpCodes.Ldfld, AccessTools.Field(typeof(Attack), "m_harvestRadiusMaxLevel"))))
			{
				codeMatcher.Advance(1).InsertAndAdvance(Transpilers.EmitDelegate<Func<float, float>>(IncreaseHarvestWeaponRange));
			}
			return codeMatcher.Instructions();
		}
	}

	[HarmonyPatch(typeof(Pickable), "Interact")]
	public static class GatheringLuckPatch
	{
		private static void Postfix(ref bool __result, Pickable __instance, Humanoid character)
		{
			if (!ValConfig.EnableGathering.Value || !ValConfig.EnableGatheringAOE.Value || !ValConfig.AOEFeaturesEnabled || !(Player.m_localPlayer != null) || !(character == Player.m_localPlayer) || !(__instance != null) || !(__instance.m_itemPrefab != null))
			{
				return;
			}
			if (!IsAllowedPickable(__instance))
			{
				Logger.LogDebug("Pickable is not a gathering item.");
				return;
			}
			float skillFactor = Player.m_localPlayer.GetSkillFactor(Skills.SkillType.Farming);
			if (!enabled_aoe_gathering && aoe_gathering_activated_at + ValConfig.PlantingAOEHarvestResetSafety.Value < Time.realtimeSinceStartup)
			{
				enabled_aoe_gathering = true;
			}
			Logger.LogDebug($"Checking for AOE gathering {skillFactor * 100f >= (float)ValConfig.FarmingRangeRequiredLevel.Value} && {enabled_aoe_gathering}");
			if (!(skillFactor * 100f >= (float)ValConfig.FarmingRangeRequiredLevel.Value) || !enabled_aoe_gathering)
			{
				return;
			}
			float num = ValConfig.GatheringRangeFactor.Value * SkillCaps.BonusFactor(skillFactor, ValConfig.FarmingBonusesPastLevel100);
			Collider[] array = Physics.OverlapSphere(__instance.transform.position, num, pickableMask);
			List<Pickable> list = AllowedPickablesAmong(array, __instance);
			Logger.LogDebug($"AOE Picking {list.Count} pickables from {array.Length} colliders in harvest range {num}.");
			aoe_gathering_activated_at = Time.realtimeSinceStartup;
			enabled_aoe_gathering = false;
			if (list.Count <= 5)
			{
				foreach (Pickable item in list)
				{
					PickNearby(item);
				}
				enabled_aoe_gathering = true;
			}
			else
			{
				Player.m_localPlayer.StartCoroutine(PickAOE(list));
			}
		}

		private static List<Pickable> AllowedPickablesAmong(Collider[] colliders, Pickable origin)
		{
			List<Pickable> list = new List<Pickable>();
			HashSet<Pickable> hashSet = new HashSet<Pickable>();
			foreach (Collider collider in colliders)
			{
				Pickable pickable = collider.GetComponent<Pickable>() ?? collider.GetComponentInParent<Pickable>();
				if (!(pickable == null) && !(pickable == origin) && hashSet.Add(pickable) && pickable.m_itemPrefab != null && IsAllowedPickable(pickable))
				{
					list.Add(pickable);
				}
			}
			return list;
		}

		private static void PickNearby(Pickable pickable_item)
		{
			if (!(pickable_item == null) && pickable_item.m_nview.IsValid() && pickable_item.CanBePicked())
			{
				pickable_item.m_nview.ClaimOwnership();
				pickable_item.Interact(Player.m_localPlayer, repeat: false, alt: false);
			}
		}

		private static IEnumerator PickAOE(List<Pickable> pickables)
		{
			int iterations = 0;
			foreach (Pickable pickable_item in pickables)
			{
				iterations++;
				if (iterations % 10 == 0)
				{
					yield return new WaitForSeconds(0.1f);
				}
				PickNearby(pickable_item);
			}
			enabled_aoe_gathering = true;
		}
	}

	private static readonly int pickableMask = LayerMask.GetMask("Default", "piece_nonsolid", "item", "Default_small");

	private static readonly HashSet<string> UnallowedPickables = new HashSet<string>();

	private static readonly HashSet<string> AllowedPickables = new HashSet<string>();

	private static readonly Dictionary<int, bool> allowedByPrefab = new Dictionary<int, bool>();

	private static readonly HashSet<int> grownPrefabs = new HashSet<int>();

	private static readonly HashSet<string> cropItems = new HashSet<string>();

	private static ZNetScene indexedScene;

	private static readonly HashSet<string> DefaultUnallowedPickables = new HashSet<string>
	{
		"SurtlingCore", "Flint", "Wood", "Branch", "Stone", "Amber", "AmberPearl", "Coins", "Ruby", "CryptRemains",
		"Obsidian", "Crystal", "Pot_Shard", "DragonEgg", "DvergrMineTreasure", "SulfurRock", "VoltureEgg", "Swordpiece", "MoltenCore", "Hairstrands",
		"Tar", "BlackCore", "GoblinTotem", "Tankard_dvergr", "Lantern", "AncientCoin", "AncientGemstoneGreen", "AncientGemstoneOrange", "AncientGemstoneBlack", "AncientGemstonePurple",
		"GemstoneRed", "GemstoneGreen", "GemstoneBlue", "DyrnwynBladeFragment", "DyrnwynHiltFragment", "DyrnwynTipFragment", "FishingRod", "FrostCore", "RoyalJelly"
	};

	private static List<float> luck_levels = new List<float>();

	private static bool enabled_aoe_gathering = true;

	private static float aoe_gathering_activated_at = 0f;

	public static string GetDefaultUnallowedPickablesString()
	{
		return string.Join(",", DefaultUnallowedPickables);
	}

	private static void PickableLuckLevelsChanged(object s, EventArgs e)
	{
		luck_levels = ParseLuckLevels(ValConfig.GatheringLuckLevels.Value);
	}

	private static List<float> ParseLuckLevels(string value)
	{
		List<float> list = new List<float>();
		string[] array = value.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length != 0)
			{
				if (float.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
				{
					list.Add(result);
				}
				else
				{
					Logger.LogWarning("GatheringLuckLevels entry '" + text + "' is not a number, ignoring it.");
				}
			}
		}
		return list;
	}

	private static void LoadItemList(string value, HashSet<string> items)
	{
		items.Clear();
		string[] array = value.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				items.Add(text);
			}
		}
		allowedByPrefab.Clear();
	}

	private static void UnallowedPickablesChanged(object s, EventArgs e)
	{
		try
		{
			LoadItemList(ValConfig.GatheringDisallowedItems.Value, UnallowedPickables);
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing GatheringDisallowedItems: {arg}");
		}
	}

	private static void AllowedPickablesChanged(object s, EventArgs e)
	{
		try
		{
			LoadItemList(ValConfig.GatheringAllowedItems.Value, AllowedPickables);
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing GatheringAllowedItems: {arg}");
		}
	}

	public static void SetupGatherables()
	{
		luck_levels = ParseLuckLevels(ValConfig.GatheringLuckLevels.Value);
		ValConfig.GatheringLuckLevels.SettingChanged += PickableLuckLevelsChanged;
		try
		{
			LoadItemList(ValConfig.GatheringDisallowedItems.Value, UnallowedPickables);
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing GatheringDisallowedItems, defaults will be used.: {arg}");
			UnallowedPickables.UnionWith(DefaultUnallowedPickables);
		}
		ValConfig.GatheringDisallowedItems.SettingChanged += UnallowedPickablesChanged;
		try
		{
			LoadItemList(ValConfig.GatheringAllowedItems.Value, AllowedPickables);
		}
		catch (Exception arg2)
		{
			Logger.LogWarning($"Error parsing GatheringAllowedItems, no extra items will be allowed.: {arg2}");
		}
		ValConfig.GatheringAllowedItems.SettingChanged += AllowedPickablesChanged;
	}

	public static bool IsAllowedPickable(Pickable pickable)
	{
		EnsureCropIndex();
		ZDO zDO = ((pickable.m_nview != null) ? pickable.m_nview.GetZDO() : null);
		if (zDO == null)
		{
			return DecideAllowed(pickable, Utils.GetPrefabName(pickable.gameObject).GetStableHashCode());
		}
		int prefab = zDO.GetPrefab();
		if (!allowedByPrefab.TryGetValue(prefab, out var value))
		{
			value = DecideAllowed(pickable, prefab);
			allowedByPrefab[prefab] = value;
		}
		return value;
	}

	private static bool DecideAllowed(Pickable pickable, int prefab)
	{
		string name = pickable.m_itemPrefab.name;
		if (UnallowedPickables.Contains(name))
		{
			return false;
		}
		if (AllowedPickables.Contains(name))
		{
			return true;
		}
		switch (pickable.m_pickRaiseSkill)
		{
		case Skills.SkillType.Farming:
			return true;
		case Skills.SkillType.None:
			if (!grownPrefabs.Contains(prefab) && !cropItems.Contains(name))
			{
				return IsFood(pickable.m_itemPrefab);
			}
			return true;
		default:
			return false;
		}
	}

	private static bool IsFood(GameObject itemPrefab)
	{
		ItemDrop.ItemData.SharedData sharedData = itemPrefab.GetComponent<ItemDrop>()?.m_itemData?.m_shared;
		if (sharedData != null)
		{
			if (!(sharedData.m_food > 0f) && !(sharedData.m_foodStamina > 0f))
			{
				return sharedData.m_foodEitr > 0f;
			}
			return true;
		}
		return false;
	}

	private static void EnsureCropIndex()
	{
		ZNetScene instance = ZNetScene.instance;
		if (instance == null || (object)instance == indexedScene)
		{
			return;
		}
		indexedScene = instance;
		grownPrefabs.Clear();
		cropItems.Clear();
		allowedByPrefab.Clear();
		foreach (GameObject prefab in instance.m_prefabs)
		{
			Plant plant = ((prefab != null) ? prefab.GetComponent<Plant>() : null);
			if (plant == null || plant.m_grownPrefabs == null)
			{
				continue;
			}
			GameObject[] array = plant.m_grownPrefabs;
			foreach (GameObject gameObject in array)
			{
				if (!(gameObject == null))
				{
					grownPrefabs.Add(gameObject.name.GetStableHashCode());
					Pickable component = gameObject.GetComponent<Pickable>();
					if (component != null && component.m_itemPrefab != null)
					{
						cropItems.Add(component.m_itemPrefab.name);
					}
				}
			}
		}
		Logger.LogDebug($"Gathering crop index: {grownPrefabs.Count} grown plant prefabs, {cropItems.Count} crop items.");
	}

	private static float IncreaseHarvestWeaponRange(float max_harvest_range)
	{
		if (ValConfig.EnableGathering.Value)
		{
			return ValConfig.GatheringRangeFactor.Value * ValConfig.ScytheHarvestRangeMultiplier.Value + max_harvest_range;
		}
		return max_harvest_range;
	}
}
