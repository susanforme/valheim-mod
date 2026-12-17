using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;
using ValheimCommon.Performance;

namespace Hunter_Legacy;

public static class ItemDropExtendedStats
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Skill = false;
		public const bool CarryWeight = false;
		public const bool Adrenaline = false;
		public const bool MaxFallSpeed = false;
		public const bool FallDamage = false;
		public const bool Jump = false;
		public const bool Tooltips = false;
	}

	public enum ExtendedStatType
	{
		SkillLevelBonus,
		CarryWeightBonus,
		AdrenalineGainModifier,
		MaxFallSpeed,
		FallDamageModifier,
		JumpModifier
	}

	public class ExtendedStatEntry
	{
		public string PrefabName;
		public ExtendedStatType StatType;
		public Skills.SkillType SkillType;
		public string CustomSkillName;
		public float Value;
		public Vector3 VectorValue;
		public ExtendedStatEntry(string prefab, ExtendedStatType statType, float value)
		{
			PrefabName = prefab;
			StatType = statType;
			SkillType = Skills.SkillType.None;
			CustomSkillName = null;
			Value = value;
			VectorValue = Vector3.zero;
		}

		public ExtendedStatEntry(string prefab, ExtendedStatType statType, Skills.SkillType skillType, float value)
		{
			PrefabName = prefab;
			StatType = statType;
			SkillType = skillType;
			CustomSkillName = null;
			Value = value;
			VectorValue = Vector3.zero;
		}

		public ExtendedStatEntry(string prefab, ExtendedStatType statType, string customSkillName, float value)
		{
			PrefabName = prefab;
			StatType = statType;
			SkillType = Skills.SkillType.None;
			CustomSkillName = customSkillName;
			Value = value;
			VectorValue = Vector3.zero;
		}

		public ExtendedStatEntry(string prefab, ExtendedStatType statType, Vector3 vectorValue)
		{
			PrefabName = prefab;
			StatType = statType;
			SkillType = Skills.SkillType.None;
			CustomSkillName = null;
			Value = 0f;
			VectorValue = vectorValue;
		}
	}

	[HarmonyPatch(typeof(Skills), "GetSkillLevel")]
	public static class Skills_GetSkillLevel_ItemDropExtendedStatsPatch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_SkillBonus(Skills __instance, Skills.SkillType skillType, ref float __result)
		{
			try
			{
				if (__instance == null)
				{
					return;
				}
				Player player = __instance.m_player;
				if (!(player == null) && skillType != Skills.SkillType.None)
				{
					float equippedSkillBonus = GetEquippedSkillBonus(player, skillType);
					if (equippedSkillBonus != 0f)
					{
						__result += equippedSkillBonus;
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in Skills_GetSkillLevel_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "GetMaxCarryWeight")]
	public static class Player_GetMaxCarryWeight_ItemDropExtendedStatsPatch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_CarryWeight(Player __instance, ref float __result)
		{
			try
			{
				if (__instance == null)
				{
					return;
				}
				float equippedBonusByType = GetEquippedBonusByType(__instance, ExtendedStatType.CarryWeightBonus);
				if (equippedBonusByType != 0f)
				{
					__result += equippedBonusByType;
					if (__result < 0f)
					{
						__result = 0f;
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in Player_GetMaxCarryWeight_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyAdrenaline")]
	public static class SEMan_ModifyAdrenaline_ItemDropExtendedStatsPatch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_Adrenaline(SEMan __instance, float baseValue, ref float use)
		{
			try
			{
				Player playerFromSEMan = GetPlayerFromSEMan(__instance);
				if (!(playerFromSEMan == null))
				{
					float equippedBonusByType = GetEquippedBonusByType(playerFromSEMan, ExtendedStatType.AdrenalineGainModifier);
					if (equippedBonusByType != 0f)
					{
						use += baseValue * equippedBonusByType;
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SEMan_ModifyAdrenaline_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyWalkVelocity")]
	public static class SEMan_ModifyWalkVelocity_ItemDropExtendedStatsPatch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_WalkVelocity(SEMan __instance, ref Vector3 vel)
		{
			try
			{
				Player playerFromSEMan = GetPlayerFromSEMan(__instance);
				if (!(playerFromSEMan == null))
				{
					ApplyEquippedMaxFallSpeed(playerFromSEMan, ref vel);
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SEMan_ModifyWalkVelocity_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyFallDamage")]
	public static class SEMan_ModifyFallDamage_ItemDropExtendedStatsPatch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_FallDamage(SEMan __instance, float baseDamage, ref float damage)
		{
			try
			{
				Player playerFromSEMan = GetPlayerFromSEMan(__instance);
				if (!(playerFromSEMan == null))
				{
					ApplyEquippedFallDamageModifiers(playerFromSEMan, baseDamage, ref damage);
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SEMan_ModifyFallDamage_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ApplyStatusEffectJumpMods")]
	public static class SEMan_ApplyStatusEffectJumpMods_ItemDropExtendedStatsPatch
	{
		[HarmonyPrefix]
		private static void Hunter_Legacy_BeforeJump(ref Vector3 jump, out Vector3 __state)
		{
			__state = jump;
		}

		[HarmonyPostfix]
		private static void Hunter_Legacy_AfterJump(SEMan __instance, ref Vector3 jump, Vector3 __state)
		{
			try
			{
				Player playerFromSEMan = GetPlayerFromSEMan(__instance);
				if (!(playerFromSEMan == null))
				{
					Vector3 equippedVectorBonusByType = GetEquippedVectorBonusByType(playerFromSEMan, ExtendedStatType.JumpModifier);
					if (!(equippedVectorBonusByType == Vector3.zero))
					{
						Vector3 vector = __state;
						Vector3 vector2 = new Vector3(vector.x * equippedVectorBonusByType.x, vector.y * equippedVectorBonusByType.y, vector.z * equippedVectorBonusByType.z);
						jump += vector2;
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SEMan_ApplyStatusEffectJumpMods_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch]
	public static class ItemData_StaticGetTooltip_ItemDropExtendedStatsPatch
	{
		private static MethodBase TargetMethod()
		{
			return AccessTools.Method(typeof(ItemDrop.ItemData), "GetTooltip", new Type[6]
			{
				typeof(ItemDrop.ItemData),
				typeof(int),
				typeof(bool),
				typeof(float),
				typeof(int),
				typeof(bool)
			});
		}

		[HarmonyPostfix]
		private static void Hunter_Legacy_Tooltip(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			try
			{
				if (item == null || item.m_dropPrefab == null)
				{
					return;
				}
				string text = BuildExtendedTooltipBlock(item);
				if (string.IsNullOrEmpty(text))
				{
					return;
				}
				float skillLevel = 0f;
				if (Player.m_localPlayer != null)
				{
					skillLevel = Player.m_localPlayer.GetSkillLevel(item.m_shared.m_skillType);
				}
				string statusEffectTooltip = item.GetStatusEffectTooltip(qualityLevel, skillLevel);
				string chainTooltip = item.GetChainTooltip(qualityLevel, skillLevel);
				string setStatusEffectTooltip = item.GetSetStatusEffectTooltip(qualityLevel, skillLevel);
				int num = -1;
				if (!string.IsNullOrEmpty(statusEffectTooltip))
				{
					int num2 = __result.IndexOf(statusEffectTooltip, StringComparison.Ordinal);
					if (num2 >= 0)
					{
						num = ((num2 - 2 >= 0 && __result.Substring(num2 - 2, 2) == "\n\n") ? (num2 - 2) : num2);
					}
				}
				if (num < 0 && !string.IsNullOrEmpty(chainTooltip))
				{
					int num3 = __result.IndexOf(chainTooltip, StringComparison.Ordinal);
					if (num3 >= 0)
					{
						num = ((num3 - 2 >= 0 && __result.Substring(num3 - 2, 2) == "\n\n") ? (num3 - 2) : num3);
					}
				}
				if (num < 0)
				{
					int num4 = __result.IndexOf("\n$item_eitrregen_modifier:", StringComparison.Ordinal);
					if (num4 >= 0)
					{
						num = num4;
					}
				}
				if (num < 0 && !string.IsNullOrEmpty(setStatusEffectTooltip))
				{
					int num5 = __result.IndexOf("\n\n$item_seteffect", StringComparison.Ordinal);
					if (num5 >= 0)
					{
						num = num5;
					}
				}
				if (num < 0)
				{
					int num6 = __result.IndexOf("\n$item_fulladrenaline:", StringComparison.Ordinal);
					if (num6 >= 0)
					{
						num = num6;
					}
				}
				if (num >= 0)
				{
					__result = __result.Insert(num, text);
				}
				else
				{
					__result += text;
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in ItemData_StaticGetTooltip_ItemDropExtendedStatsPatch: " + ex);
			}
		}
	}

	public static readonly List<ExtendedStatEntry> ExtendedStatsConfig = new List<ExtendedStatEntry>
	{
		new ExtendedStatEntry("ArmorForestSentinelQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorForestSentinelQuiver_DO", ExtendedStatType.SkillLevelBonus, Skills.SkillType.Bows, 5f),
		new ExtendedStatEntry("ArmorFrostpeakHarrierQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorGoldenStriderQuiver_DO", ExtendedStatType.CarryWeightBonus, 60f),
		new ExtendedStatEntry("ArmorNocturneArrowQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorSapphireFalconQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorAshenExileQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorGraveMercenaryQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorGraveMercenaryQuiver_DO", ExtendedStatType.SkillLevelBonus, Skills.SkillType.Crossbows, 5f),
		new ExtendedStatEntry("ArmorDreadRenegadeQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorDemonHunterQuiver_DO", ExtendedStatType.CarryWeightBonus, 20f),
		new ExtendedStatEntry("ArmorSapphireFalconUtility_DO", ExtendedStatType.CarryWeightBonus, 100f),
		new ExtendedStatEntry("ArmorGraveMercenaryBag_DO", ExtendedStatType.CarryWeightBonus, 100f),
		new ExtendedStatEntry("ArmorDreadRenegadeCape_DO", ExtendedStatType.CarryWeightBonus, 50f),
		new ExtendedStatEntry("ArmorNocturneArrowCape_DO", ExtendedStatType.FallDamageModifier, -1f),
		new ExtendedStatEntry("ArmorNocturneArrowCape_DO", ExtendedStatType.MaxFallSpeed, 5f),
		new ExtendedStatEntry("ArmorForestSentinelBelt_DO", ExtendedStatType.SkillLevelBonus, "Slingshots", 7f),
		new ExtendedStatEntry("ArmorForestSentinelBelt_DO", ExtendedStatType.CarryWeightBonus, 100f)
	};
	private static AccessTools.FieldRef<SEMan, Character> _semanCharacterRef;
	private static bool _semanInit;
	private static void LogError(string msg)
	{
	}

	private static void EnsureSEManInit()
	{
		if (!_semanInit)
		{
			_semanInit = true;
			_semanCharacterRef = AccessTools.FieldRefAccess<SEMan, Character>("m_character");
		}
	}

	private static Player GetPlayerFromSEMan(SEMan seman)
	{
		if (seman == null)
		{
			return null;
		}
		try
		{
			EnsureSEManInit();
			return _semanCharacterRef(seman) as Player;
		}
		catch (Exception ex)
		{
			LogError("Exception in GetPlayerFromSEMan: " + ex);
			return null;
		}
	}

	private static Skills.SkillType ResolveSkillType(ExtendedStatEntry entry)
	{
		if (entry == null)
		{
			return Skills.SkillType.None;
		}
		if (!string.IsNullOrWhiteSpace(entry.CustomSkillName))
		{
			return CustomSkills.GetSkillType(entry.CustomSkillName);
		}
		return entry.SkillType;
	}

	private static string GetSkillLocalizationKey(ExtendedStatEntry entry)
	{
		if (entry == null)
		{
			return string.Empty;
		}
		Skills.SkillType skillType = ResolveSkillType(entry);
		if (!string.IsNullOrWhiteSpace(entry.CustomSkillName))
		{
			int num = (int)skillType;
			return "$skill_" + num;
		}
		return "$skill_" + skillType.ToString().ToLowerInvariant();
	}

	// The public list can change at runtime. Check it before reading Unity
	// prefab names, which allocate strings even when the stat has no entries.
	private static bool HasStat(ExtendedStatType type)
	{
		foreach (var entry in ExtendedStatsConfig)
			if (entry.StatType == type) return true;
		return false;
	}

	private static bool HasSkillBonus(Skills.SkillType requested)
	{
		foreach (var entry in ExtendedStatsConfig)
		{
			if (entry.StatType != ExtendedStatType.SkillLevelBonus) continue;
			// Resolve custom IDs only after matching the equipped prefab.
			if (!string.IsNullOrWhiteSpace(entry.CustomSkillName)) return true;
			if (entry.SkillType == Skills.SkillType.All || entry.SkillType == requested) return true;
		}
		return false;
	}

	private static float GetEquippedSkillBonus(Player player, Skills.SkillType requestedSkill)
	{
		if (player == null)
		{
			return 0f;
		}
		float num = 0f;
		try
		{
			Inventory inventory = player.GetInventory();
			if (inventory == null || !HasSkillBonus(requestedSkill))
			{
				return 0f;
			}
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || !itemData.m_equipped || itemData.m_dropPrefab == null)
				{
					continue;
				}
				string name = EquipmentNames.Read(itemData.m_dropPrefab);
				for (int j = 0; j < ExtendedStatsConfig.Count; j++)
				{
					ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[j];
					if (extendedStatEntry.StatType == ExtendedStatType.SkillLevelBonus && string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
					{
						Skills.SkillType skillType = ResolveSkillType(extendedStatEntry);
						if (skillType == Skills.SkillType.All || skillType == requestedSkill)
						{
							num += extendedStatEntry.Value;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError("Exception in GetEquippedSkillBonus: " + ex);
		}
		return num;
	}

	private static float GetEquippedBonusByType(Player player, ExtendedStatType statType)
	{
		if (player == null)
		{
			return 0f;
		}
		float num = 0f;
		try
		{
			Inventory inventory = player.GetInventory();
			if (inventory == null || !HasStat(statType))
			{
				return 0f;
			}
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || !itemData.m_equipped || itemData.m_dropPrefab == null)
				{
					continue;
				}
				string name = EquipmentNames.Read(itemData.m_dropPrefab);
				for (int j = 0; j < ExtendedStatsConfig.Count; j++)
				{
					ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[j];
					if (extendedStatEntry.StatType == statType && string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
					{
						num += extendedStatEntry.Value;
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError($"Exception in GetEquippedBonusByType({statType}): " + ex);
		}
		return num;
	}

	private static Vector3 GetEquippedVectorBonusByType(Player player, ExtendedStatType statType)
	{
		if (player == null)
		{
			return Vector3.zero;
		}
		Vector3 zero = Vector3.zero;
		try
		{
			Inventory inventory = player.GetInventory();
			if (inventory == null || !HasStat(statType))
			{
				return Vector3.zero;
			}
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || !itemData.m_equipped || itemData.m_dropPrefab == null)
				{
					continue;
				}
				string name = EquipmentNames.Read(itemData.m_dropPrefab);
				for (int j = 0; j < ExtendedStatsConfig.Count; j++)
				{
					ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[j];
					if (extendedStatEntry.StatType == statType && string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
					{
						zero += extendedStatEntry.VectorValue;
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError($"Exception in GetEquippedVectorBonusByType({statType}): " + ex);
		}
		return zero;
	}

	private static void ApplyEquippedMaxFallSpeed(Player player, ref Vector3 vel)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			Inventory inventory = player.GetInventory();
			if (inventory == null || !HasStat(ExtendedStatType.MaxFallSpeed))
			{
				return;
			}
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || !itemData.m_equipped || itemData.m_dropPrefab == null)
				{
					continue;
				}
				string name = EquipmentNames.Read(itemData.m_dropPrefab);
				for (int j = 0; j < ExtendedStatsConfig.Count; j++)
				{
					ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[j];
					if (extendedStatEntry.StatType == ExtendedStatType.MaxFallSpeed && string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase) && !(extendedStatEntry.Value <= 0f))
					{
						if (vel.y < 0f - extendedStatEntry.Value)
						{
							vel.y = 0f - extendedStatEntry.Value;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError("Exception in ApplyEquippedMaxFallSpeed: " + ex);
		}
	}

	private static void ApplyEquippedFallDamageModifiers(Player player, float baseDamage, ref float damage)
	{
		if (player == null)
		{
			return;
		}
		try
		{
			Inventory inventory = player.GetInventory();
			if (inventory == null)
			{
				return;
			}
			if (!HasStat(ExtendedStatType.FallDamageModifier))
			{
				if (damage < 0f) damage = 0f;
				return;
			}
			List<ItemDrop.ItemData> items = inventory.GetAllItems();
			for (int i = 0; i < items.Count; i++)
			{
				ItemDrop.ItemData itemData = items[i];
				if (itemData == null || !itemData.m_equipped || itemData.m_dropPrefab == null)
				{
					continue;
				}
				string name = EquipmentNames.Read(itemData.m_dropPrefab);
				for (int j = 0; j < ExtendedStatsConfig.Count; j++)
				{
					ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[j];
					if (extendedStatEntry.StatType == ExtendedStatType.FallDamageModifier && string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
					{
						damage += baseDamage * extendedStatEntry.Value;
					}
				}
			}
			if (damage < 0f)
			{
				damage = 0f;
			}
		}
		catch (Exception ex)
		{
			LogError("Exception in ApplyEquippedFallDamageModifiers: " + ex);
		}
	}

	private static string BuildExtendedTooltipBlock(ItemDrop.ItemData item)
	{
		if (item == null || item.m_dropPrefab == null)
		{
			return string.Empty;
		}
		string name = item.m_dropPrefab.name;
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < ExtendedStatsConfig.Count; i++)
		{
			ExtendedStatEntry extendedStatEntry = ExtendedStatsConfig[i];
			if (!string.Equals(name, extendedStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			switch (extendedStatEntry.StatType)
			{
			case ExtendedStatType.SkillLevelBonus:
			{
				string skillLocalizationKey = GetSkillLocalizationKey(extendedStatEntry);
				string arg = skillLocalizationKey;
				if (Localization.instance != null)
				{
					arg = Localization.instance.Localize(skillLocalizationKey);
				}
				stringBuilder.AppendFormat("\n{0} <color=orange>{1}</color>", arg, extendedStatEntry.Value.ToString("+0;-0"));
				break;
			}
			case ExtendedStatType.CarryWeightBonus:
				stringBuilder.AppendFormat("\n$se_max_carryweight: <color=orange>{0}</color>", extendedStatEntry.Value.ToString("+0;-0"));
				break;
			case ExtendedStatType.AdrenalineGainModifier:
				stringBuilder.AppendFormat("\n$se_adrenaline: <color=orange>{0}%</color>", (extendedStatEntry.Value * 100f).ToString("+0;-0"));
				break;
			case ExtendedStatType.MaxFallSpeed:
				stringBuilder.AppendFormat("\n$item_limitfallspeed: <color=orange>{0}m/s</color>", extendedStatEntry.Value.ToString("0"));
				break;
			case ExtendedStatType.FallDamageModifier:
				stringBuilder.AppendFormat("\n$item_falldamage: <color=orange>{0}%</color>", (extendedStatEntry.Value * 100f).ToString("+0;-0"));
				break;
			case ExtendedStatType.JumpModifier:
			{
				Vector3 vectorValue = extendedStatEntry.VectorValue;
				if (vectorValue.y != 0f && vectorValue.y != 1f && vectorValue.y > -1f && vectorValue.x > -1f)
				{
					stringBuilder.AppendFormat("\n$se_jumpheight: <color=orange>{0}%</color>", (vectorValue.y * 100f).ToString("+0;-0"));
				}
				if ((vectorValue.x != 0f || vectorValue.z != 0f) && vectorValue.y > -1f && vectorValue.x > -1f)
				{
					stringBuilder.AppendFormat("\n$se_jumplength: <color=orange>{0}%</color>", (Mathf.Max(vectorValue.x, vectorValue.z) * 100f).ToString("+0;-0"));
				}
				break;
			}
			}
		}
		return stringBuilder.ToString();
	}
}
