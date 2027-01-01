using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.SkillFeatures;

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
			if (!Settings.Ready || !PerkConfig.EnableGathering.Value)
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
			if (!Settings.Ready || Player.m_localPlayer == null || character != Player.m_localPlayer || __instance.m_picked || __instance.m_pickedLocal || __instance.m_itemPrefab == null)
			{
				return 0;
			}
			if (!IsAllowedPickable(__instance))
			{
				Logger.LogDebug("Pickable is not an allowed gathering item.");
				RecordHarvest(__instance, character, 0);
				return 0;
			}
			float level = Player.m_localPlayer.GetBonusSkillLevel(Skills.SkillType.Farming, PerkConfig.FarmingBonusesPastLevel100);
			float num = 0.5f * level;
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
			// Both systems use the same percentile. Do not add two luck rolls.
			num4 = FarmingForaging.BonusYield(__instance, num4, level, 1f - num2 / 50f);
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
		// Pickable.Interact returns the animation flag, not a harvest result.
		// Only the first transition to pickedLocal may initiate a chain.
		[HarmonyPrefix]
		private static void AllInOne_BeginGathering(Pickable __instance, Humanoid character, bool alt, out bool __state)
		{
			__state = false;
			if (!Settings.Ready || !PerkConfig.AOEFeaturesEnabled || picking || Planting.AreaHarvest.Sweeping || !Player.m_localPlayer ||
				character != Player.m_localPlayer || !__instance || !__instance.m_itemPrefab ||
				__instance.m_picked || __instance.m_pickedLocal) return;
			var planting = Planting.ModContext.config;
			if (planting != null && planting.ModActive && planting.EnableBulkHarvest &&
				(alt || ZInput.GetKey(planting.KeyboardHarvestModifierKey, logWarning: false))) return;
			__state = true;
		}

		[HarmonyPostfix]
		private static void AllInOne_EndGathering(Pickable __instance, Humanoid character, bool __state, bool __runOriginal)
		{
			if (!__state || !__runOriginal || !Settings.Ready || !__instance || !__instance.m_pickedLocal ||
				!Player.m_localPlayer || character != Player.m_localPlayer || !PerkConfig.AOEFeaturesEnabled ||
				!PrivateArea.CheckAccess(__instance.transform.position, 0f, flash: false)) return;
			var player = Player.m_localPlayer;
			bool primary = PerkConfig.EnableGathering.Value && PerkConfig.EnableGatheringAOE.Value;
			if (PerkConfig.EnableGathering.Value && !IsAllowedPickable(__instance)) return;
			if (!primary && !FarmingForaging.CanForage()) return;
			int token = Work.Begin(Time.realtimeSinceStartup, PerkConfig.PlantingAOEHarvestResetSafety.Value);
			if (token == 0) return;
			bool deferred = false;
			try
			{
				if (!primary)
				{
					FarmingForaging.TryAoeForage(__instance, player);
					return;
				}
				float factor = player.GetSkillFactor(Skills.SkillType.Farming);
				if (factor * 100f < PerkConfig.FarmingRangeRequiredLevel.Value) return;
				float radius = PerkConfig.GatheringRangeFactor.Value * SkillCaps.BonusFactor(factor, PerkConfig.FarmingBonusesPastLevel100);
				if (!(radius > 0f)) return;
				var center = __instance.transform.position;
				var candidates = new HashSet<Pickable>();
				foreach (var collider in Physics.OverlapSphere(center, radius, pickableMask))
				{
					if (!collider) continue;
					var item = collider.GetComponentInParent<Pickable>();
					if (item && item != __instance && !item.m_picked && !item.m_pickedLocal) candidates.Add(item);
				}
				if (candidates.Count == 0) return;
				player.StartCoroutine(PickAOE(candidates, player, center, radius, token));
				deferred = true;
			}
			finally
			{
				if (!deferred) Work.End(token);
			}
		}

		private static IEnumerator PickAOE(HashSet<Pickable> candidates, Player player, Vector3 origin, float radius, int token)
		{
			try
			{
				int iterations = 0;
				foreach (var item in candidates)
				{
					if (++iterations % 10 == 0) yield return new WaitForSeconds(.1f);
					if (!Work.Active(token) || !Settings.Ready || !PerkConfig.EnableGathering.Value ||
						!PerkConfig.EnableGatheringAOE.Value || !PerkConfig.AOEFeaturesEnabled ||
						!player || player != Player.m_localPlayer || player.IsDead() || player.IsTeleporting()) yield break;
					PickNearby(item, player, origin, radius);
				}
			}
			finally { Work.End(token); }
		}
	}

	internal static bool PickNearby(Pickable item, Player player, Vector3 origin, float radius)
	{
		if (!Settings.Ready || picking || !item || !item.m_nview || !item.m_nview.IsValid() ||
			!item.m_itemPrefab || item.m_picked || item.m_pickedLocal || !item.CanBePicked() ||
			PerkConfig.EnableGathering.Value && !IsAllowedPickable(item) ||
			!WorldAccess.Within(origin, item.transform.position, radius) ||
			!PrivateArea.CheckAccess(item.transform.position, 0f, flash: false)) return false;
		picking = true;
		try
		{
			// Vanilla RPC_Pick resolves concurrent requests on the existing owner.
			item.Interact(player, repeat: false, alt: false);
			return item.m_pickedLocal;
		}
		finally { picking = false; }
	}

	private static readonly GatherWork Work = new();
	private static bool picking;
	// Include the seed interaction of an unlocked gathering sweep. Its Drop
	// can run synchronously, before the postfix starts the nearby work.
	internal static bool AreaPickup(Pickable item, Player player)
	{
		if (picking) return true;
		if (!PerkConfig.AOEFeaturesEnabled || item.m_pickedLocal || !item.m_itemPrefab ||
			PerkConfig.EnableGathering?.Value == true && !IsAllowedPickable(item)) return false;
		if (PerkConfig.EnableGathering?.Value == true && PerkConfig.EnableGatheringAOE.Value)
		{
			float factor = player.GetSkillFactor(Skills.SkillType.Farming);
			return factor > 0 && factor * 100f >= PerkConfig.FarmingRangeRequiredLevel.Value;
		}
		var settings = SkillServices.Settings;
		return settings != null && FarmingForaging.CanForage() && item.m_pickRaiseSkill == Skills.SkillType.Farming &&
			(!settings.ForagingAoeRespawningOnly.Value || item.m_respawnTimeMinutes > 0) &&
			settings.ForagingAoeMaxExtraPickablesAt100.Value > 0 &&
			SkillRuntime.GetLevel(player, Skills.SkillType.Farming, signed: false) >= settings.ForagingAoeUnlockLevel.Value;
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


	public static string GetDefaultUnallowedPickablesString()
	{
		return string.Join(",", DefaultUnallowedPickables);
	}

	private static void PickableLuckLevelsChanged(object s, EventArgs e)
	{
		luck_levels = ParseLuckLevels(PerkConfig.GatheringLuckLevels.Value);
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
			LoadItemList(PerkConfig.GatheringDisallowedItems.Value, UnallowedPickables);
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
			LoadItemList(PerkConfig.GatheringAllowedItems.Value, AllowedPickables);
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing GatheringAllowedItems: {arg}");
		}
	}

	public static void SetupGatherables()
	{
		luck_levels = ParseLuckLevels(PerkConfig.GatheringLuckLevels.Value);
		PerkConfig.GatheringLuckLevels.SettingChanged += PickableLuckLevelsChanged;
		try
		{
			LoadItemList(PerkConfig.GatheringDisallowedItems.Value, UnallowedPickables);
		}
		catch (Exception arg)
		{
			Logger.LogWarning($"Error parsing GatheringDisallowedItems, defaults will be used.: {arg}");
			UnallowedPickables.UnionWith(DefaultUnallowedPickables);
		}
		PerkConfig.GatheringDisallowedItems.SettingChanged += UnallowedPickablesChanged;
		try
		{
			LoadItemList(PerkConfig.GatheringAllowedItems.Value, AllowedPickables);
		}
		catch (Exception arg2)
		{
			Logger.LogWarning($"Error parsing GatheringAllowedItems, no extra items will be allowed.: {arg2}");
		}
		PerkConfig.GatheringAllowedItems.SettingChanged += AllowedPickablesChanged;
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

	internal static void ResetSession()
	{
		indexedScene = null;
		grownPrefabs.Clear();
		cropItems.Clear();
		allowedByPrefab.Clear();
		Work.Reset();
		picking = false;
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
		if (Settings.Ready && PerkConfig.EnableGathering.Value)
		{
			return PerkConfig.GatheringRangeFactor.Value * PerkConfig.ScytheHarvestRangeMultiplier.Value + max_harvest_range;
		}
		return max_harvest_range;
	}
}
