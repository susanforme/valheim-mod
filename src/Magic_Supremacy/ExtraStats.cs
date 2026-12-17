using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using UnityEngine;
using ValheimCommon.Performance;
public static class ExtraStats
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool AttackSpeed = false;
		public const bool WetImmune = false;
		public const bool Tooltips = false;
		public const bool FoodStats = false;
	}

	public enum ExtraStatType
	{
		Health,
		Stamina,
		Eitr,
		AttackSpeed,
		WetImmune
	}

	public enum ExtraSourceType
	{
		ItemDrop,
		StatusEffect
	}

	public class ExtraStatEntry
	{
		public string PrefabName;
		public ExtraStatType StatType;
		public float Value;
		public float? DisplayValue;
		public ExtraSourceType SourceType;
		public ExtraStatEntry(string prefab, ExtraStatType stat, float value, ExtraSourceType source)
		{
			PrefabName = prefab;
			StatType = stat;
			Value = value;
			DisplayValue = null;
			SourceType = source;
		}

		public ExtraStatEntry(string prefab, ExtraStatType stat, float value, float? displayValue, ExtraSourceType source)
		{
			PrefabName = prefab;
			StatType = stat;
			Value = value;
			DisplayValue = displayValue;
			SourceType = source;
		}
	}

	[HarmonyPatch(typeof(Player), "GetTotalFoodValue")]
	public static class Player_GetTotalFoodValue_ExtraStatsPatch
	{
		[HarmonyPostfix]
		private static void Magic_Supremacy_FoodBonuses(Player __instance, ref float hp, ref float stamina, ref float eitr)
		{
			if (__instance == null)
			{
				return;
			}
			float num = 0f;
			float num2 = 0f;
			float num3 = 0f;
			try
			{
				Inventory inventory = __instance.GetInventory();
				if (inventory != null)
				{
					foreach (ItemDrop.ItemData equippedItem in inventory.GetAllItems())
					{
						if (equippedItem != null && equippedItem.m_equipped && !(equippedItem.m_dropPrefab == null))
						{
							string name = EquipmentNames.Read(equippedItem.m_dropPrefab);
							GetItemDropBonusesForPrefab(name, out var extraHp, out var extraStamina, out var extraEitr, out var _, out var _);
							if (extraHp != 0f || extraStamina != 0f || extraEitr != 0f)
							{
								num += extraHp;
								num2 += extraStamina;
								num3 += extraEitr;
							}
						}
					}
				}
				if (__instance.m_seman != null && __instance.m_seman.m_statusEffects != null)
				{
					foreach (StatusEffect statusEffect in __instance.m_seman.m_statusEffects)
					{
						if (!(statusEffect == null))
						{
							string name2 = statusEffect.name;
							GetStatusEffectBonuses(name2, out var extraHp2, out var extraStamina2, out var extraEitr2, out var _, out var _);
							if (extraHp2 != 0f || extraStamina2 != 0f || extraEitr2 != 0f)
							{
								num += extraHp2;
								num2 += extraStamina2;
								num3 += extraEitr2;
							}
						}
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in ExtraStats Player.GetTotalFoodValue Postfix: " + ex);
			}
			if (num != 0f || num2 != 0f || num3 != 0f)
			{
				hp += num;
				stamina += num2;
				eitr += num3;
			}
		}
	}

	[HarmonyPatch]
	public static class ItemData_StaticGetTooltip_ExtraStatsPatch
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

		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			try
			{
				if (item == null || item.m_dropPrefab == null)
				{
					return;
				}
				string name = item.m_dropPrefab.name;
				DLogTooltip("Static GetTooltip Postfix called for " + name + ", " + $"q={qualityLevel}, crafting={crafting}, worldLevel={worldLevel}, " + $"stackOverride={stackOverride}, appending={appending}");
				GetItemDropBonusesForPrefab(name, out var extraHp, out var extraStamina, out var extraEitr, out var _, out var displayAttackSpeedPercent, out var wetImmune);
				if (extraHp == 0f && extraStamina == 0f && extraEitr == 0f && displayAttackSpeedPercent == 0f && !wetImmune)
				{
					return;
				}
				string text = BuildExtraStatsTooltipBlock(extraHp, extraStamina, extraEitr, displayAttackSpeedPercent, wetImmune);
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
					DLogTooltip("Inserting ItemDrop extras before special/effect section for " + name);
					__result = __result.Insert(num, text);
				}
				else
				{
					DLogTooltip("No special/effect section found, appending ItemDrop extras at end for " + name);
					__result += text;
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in ItemData_StaticGetTooltip_ExtraStatsPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
	public static class SE_Stats_GetTooltipString_ExtraStatsPatch
	{
		private static void Postfix(SE_Stats __instance, ref string __result)
		{
			try
			{
				if (__instance == null)
				{
					return;
				}
				string name = __instance.name;
				string prefabName = Utils.GetPrefabName(name);
				DLogTooltip("SE GetTooltipString for " + name + " (clean=" + prefabName + ")");
				GetStatusEffectBonuses(name, out var extraHp, out var extraStamina, out var extraEitr, out var _, out var displayAttackSpeedPercent, out var wetImmune);
				if (extraHp == 0f && extraStamina == 0f && extraEitr == 0f && displayAttackSpeedPercent == 0f && !wetImmune)
				{
					return;
				}
				string text = BuildExtraStatsTooltipBlock(extraHp, extraStamina, extraEitr, displayAttackSpeedPercent, wetImmune);
				if (!string.IsNullOrEmpty(text))
				{
					if (text.StartsWith("\n"))
					{
						text = text.Substring(1);
					}
					DLogTooltip($"Appending SE extras for {name} (clean={prefabName}): HP {extraHp}, Stamina {extraStamina}, Eitr {extraEitr}, AttackSpeed(Display)% {displayAttackSpeedPercent}, WetImmune {wetImmune}");
					__result += text;
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SE_Stats_GetTooltipString_ExtraStatsPatch: " + ex);
			}
		}
	}

	private sealed class HumanoidState
	{
		public float DesiredSpeed = 1f;
		public float LastAppliedSpeed = 1f;
		public bool HasDesiredSpeed;
		public bool WasInAttack;
		public int ActiveAttackDepth;
		public float ActiveAttackMul = 1f;
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack", new Type[]
	{
		typeof(Character),
		typeof(bool)
	})]
	public static class Humanoid_StartAttack_AttackSpeedPatch
	{
		[HarmonyPostfix]
		private static void Magic_Supremacy_StartAttack(Humanoid __instance, Character target, bool secondaryAttack, ref bool __result)
		{
			EnsureAttackInit();
			if (!__result)
			{
				return;
			}
			float num = HasStat(ExtraStatType.AttackSpeed) ? ComputeTotalAttackSpeedPercentForHumanoid(__instance) : 0f;
			// A prior attack may still need its speed restored after a rule change.
			if (num == 0f && !_attackState.TryGetValue(__instance, out _)) return;
			HumanoidState attackState = GetAttackState(__instance);
			if (num == 0f)
			{
				attackState.DesiredSpeed = 1f;
				attackState.HasDesiredSpeed = false;
				ApplyAnimSpeed(__instance, attackState, 1f);
				attackState.ActiveAttackDepth = 0;
				attackState.ActiveAttackMul = 1f;
				return;
			}
			float num2 = 1f + num / 100f;
			if (num2 <= 0f || float.IsNaN(num2) || float.IsInfinity(num2))
			{
				attackState.DesiredSpeed = 1f;
				attackState.HasDesiredSpeed = false;
				ApplyAnimSpeed(__instance, attackState, 1f);
				attackState.ActiveAttackDepth = 0;
				attackState.ActiveAttackMul = 1f;
			}
			else
			{
				attackState.DesiredSpeed = num2;
				attackState.HasDesiredSpeed = true;
				ApplyAnimSpeed(__instance, attackState, num2);
				attackState.ActiveAttackDepth++;
				attackState.ActiveAttackMul = num2;
				DLogAttackSpeed($"StartAttack: total AttackSpeed%={num} → mul={num2} (activeDepth={attackState.ActiveAttackDepth})");
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "Stop")]
	public static class Attack_Stop_AttackSpeedResetPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Attack __instance)
		{
			try
			{
				EnsureAttackInit();
				if (__instance != null)
				{
					Humanoid character = __instance.m_character;
					if (!(character == null))
					{
						ResetForHumanoid(character);
						DLogAttackSpeed("Attack.Stop: ResetForHumanoid");
					}
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UpdateAttack")]
	public static class Humanoid_UpdateAttack_AttackSpeedDtPatch
	{
		[HarmonyPrefix]
		private static void Magic_Supremacy_UpdateAttack(Humanoid __instance, ref float dt)
		{
			try
			{
				EnsureAttackInit();
				if (__instance == null)
				{
					return;
				}
				if (_attackState.TryGetValue(__instance, out var attackState) && attackState.ActiveAttackDepth > 0)
				{
					float activeAttackMul = attackState.ActiveAttackMul;
					if (!(activeAttackMul <= 0f) && !float.IsNaN(activeAttackMul) && !float.IsInfinity(activeAttackMul))
					{
						dt *= activeAttackMul;
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in Humanoid_UpdateAttack_AttackSpeedDtPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "CustomFixedUpdate")]
	public static class Humanoid_CustomFixedUpdate_AttackSpeedPatch
	{
		[HarmonyPostfix]
		private static void Magic_Supremacy_MaintainAttackSpeed(Humanoid __instance, float fixedDeltaTime)
		{
			EnsureAttackInit();
			// Preserve attack transitions even when the previous attack had
			// no bonus. Only a never-attacking, idle character needs no state.
			bool flag = __instance.InAttack();
			if (!_attackState.TryGetValue(__instance, out var attackState))
			{
				if (!flag) return;
				attackState = GetAttackState(__instance);
			}
			if (flag)
			{
				if (attackState.HasDesiredSpeed)
				{
					ApplyAnimSpeed(__instance, attackState, attackState.DesiredSpeed);
				}
				else
				{
					ApplyAnimSpeed(__instance, attackState, 1f);
				}
			}
			else if (attackState.WasInAttack)
			{
				ApplyAnimSpeed(__instance, attackState, 1f);
				attackState.HasDesiredSpeed = false;
				attackState.DesiredSpeed = 1f;
			}
			attackState.WasInAttack = flag;
		}
	}

	[HarmonyPatch(typeof(Character), "RPC_Stagger")]
	public static class Character_RPC_Stagger_AttackSpeedResetPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Character __instance, long sender, Vector3 forceDirection)
		{
			try
			{
				EnsureAttackInit();
				Humanoid humanoid = __instance as Humanoid;
				if (!(humanoid == null))
				{
					ResetForHumanoid(humanoid);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Character), "OnDeath")]
	public static class Character_OnDeath_AttackSpeedResetPatch
	{
		[HarmonyPostfix]
		private static void Postfix(Character __instance)
		{
			try
			{
				EnsureAttackInit();
				Humanoid humanoid = __instance as Humanoid;
				if (!(humanoid == null))
				{
					ResetForHumanoid(humanoid);
				}
			}
			catch (Exception)
			{
			}
		}
	}

	[HarmonyPatch(typeof(Character), "FreezeFrame")]
	public static class Character_FreezeFrame_AttackSpeedScalePatch
	{
		[HarmonyPrefix]
		private static void Magic_Supremacy_ScaleFreezeFrame(Character __instance, ref float duration)
		{
			try
			{
				EnsureAttackInit();
				if (__instance == null || Mathf.Abs(duration - 0.15f) > 0.01f)
				{
					return;
				}
				Humanoid humanoid = __instance as Humanoid;
				if (humanoid == null)
				{
					return;
				}
				if (!_attackState.TryGetValue(humanoid, out var attackState) || !attackState.HasDesiredSpeed)
				{
					return;
				}
				float desiredSpeed = attackState.DesiredSpeed;
				if (!(desiredSpeed <= 1.001f) && !float.IsNaN(desiredSpeed) && !float.IsInfinity(desiredSpeed))
				{
					float num = duration / desiredSpeed;
					if (num < 0.03f)
					{
						num = 0.03f;
					}
					DLogAttackSpeed($"FreezeFrame scale: {duration:F3} -> {num:F3} (mul={desiredSpeed:F3})");
					duration = num;
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in Character_FreezeFrame_AttackSpeedScalePatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(CharacterAnimEvent), "UpdateFreezeFrame")]
	public static class CharacterAnimEvent_UpdateFreezeFrame_ReapplySpeedPatch
	{
		[HarmonyPostfix]
		private static void Magic_Supremacy_ReapplyAttackSpeed(CharacterAnimEvent __instance, float dt)
		{
			try
			{
				EnsureAttackInit();
				if (__instance == null)
				{
					return;
				}
				Humanoid humanoid = __instance.GetComponentInParent<Character>() as Humanoid;
				if (humanoid != null && _attackState.TryGetValue(humanoid, out var attackState))
				{
					if (attackState.HasDesiredSpeed && (attackState.ActiveAttackDepth > 0 || humanoid.InAttack()))
					{
						ApplyAnimSpeed(humanoid, attackState, attackState.DesiredSpeed);
					}
					else
					{
						ApplyAnimSpeed(humanoid, attackState, 1f);
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in CharacterAnimEvent_UpdateFreezeFrame_ReapplySpeedPatch: " + ex);
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(int),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	public static class SEMan_AddStatusEffect_ByHash_WetImmunePatch
	{
		[HarmonyPrefix]
		private static bool Prefix(SEMan __instance, int nameHash, bool resetTime, int itemLevel, float skillLevel, short variant)
		{
			try
			{
				EnsureWetInit();
				if (nameHash != SEMan.s_statusEffectWet)
				{
					return true;
				}
				Character character = null;
				try
				{
					character = _semanCharacterRef(__instance);
				}
				catch (Exception)
				{
					character = null;
				}
				if (character != null && HasWetImmune(character))
				{
					DLogWet($"Blocked Wet (AddStatusEffect by hash) due to WetImmune | variant={variant}");
					return false;
				}
			}
			catch (Exception ex2)
			{
				LogError("Exception in SEMan_AddStatusEffect_ByHash_WetImmunePatch: " + ex2);
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(SEMan), "AddStatusEffect", new Type[]
	{
		typeof(StatusEffect),
		typeof(bool),
		typeof(int),
		typeof(float),
		typeof(short)
	})]
	public static class SEMan_AddStatusEffect_BySE_WetImmunePatch
	{
		[HarmonyPrefix]
		private static bool Prefix(SEMan __instance, StatusEffect statusEffect, bool resetTime, int itemLevel, float skillLevel, short variant, ref StatusEffect __result)
		{
			try
			{
				if (statusEffect == null)
				{
					return true;
				}
				if (statusEffect.NameHash() != SEMan.s_statusEffectWet)
				{
					return true;
				}
				Character character = statusEffect.m_character;
				if (character != null && HasWetImmune(character))
				{
					DLogWet($"Blocked Wet (AddStatusEffect by SE) due to WetImmune | variant={variant}");
					__result = null;
					return false;
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in SEMan_AddStatusEffect_BySE_WetImmunePatch: " + ex);
			}
			return true;
		}
	}

	public static bool DEBUG = false;
	public static readonly List<ExtraStatEntry> ExtraStatsConfig = new List<ExtraStatEntry>
	{
		new ExtraStatEntry("ArmorInspirationTrinketPlains_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorInspirationTrinketMistlands_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorInspirationTrinketAshlands_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorBloodcallerTrinket_DO", ExtraStatType.Health, 5f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorMushroomcallerLegs_DO", ExtraStatType.Eitr, 5f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorTotemcallerLegs_DO", ExtraStatType.Health, 5f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorDeathcallerHelmet_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorFrostcallerChest_DO", ExtraStatType.Eitr, 15f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorFirecallerLegs_DO", ExtraStatType.Eitr, 20f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorStonecallerLegs_DO", ExtraStatType.Eitr, 20f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorWindcallerHelmet_DO", ExtraStatType.Eitr, 25f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorLightcallerHelmet_DO", ExtraStatType.Eitr, 25f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorStormcallerChest_DO", ExtraStatType.Eitr, 30f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorBloodcallerLegs_DO", ExtraStatType.Health, 35f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorFrostcallerCape_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorWindcallerCape_DO", ExtraStatType.Stamina, 20f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorBloodcallerCape_DO", ExtraStatType.Health, 50f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("SE_MushroomcallerTome_DO", ExtraStatType.Eitr, 10f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_DeathcallerTome_DO", ExtraStatType.Eitr, 15f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_FrostcallerTome_DO", ExtraStatType.Eitr, 15f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_FirecallerTome_DO", ExtraStatType.Eitr, 20f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_StonecallerTome_DO", ExtraStatType.Eitr, 20f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_LightcallerTome_DO", ExtraStatType.Eitr, 20f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_StormcallerTome_DO", ExtraStatType.Eitr, 25f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_TotemcallerUtility_DO", ExtraStatType.Health, 10f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_WindcallerUtility_DO", ExtraStatType.Stamina, 15f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_BloodcallerBuff_DO", ExtraStatType.Health, 50f, ExtraSourceType.StatusEffect)
	};
	private static readonly ConditionalWeakTable<Humanoid, HumanoidState> _attackState = new ConditionalWeakTable<Humanoid, HumanoidState>();
	private static AccessTools.FieldRef<Character, ZSyncAnimation> _zanimRef;
	private static bool _attackInit;
	private const float HitFreeze_Default = 0.15f;
	private const float HitFreeze_Epsilon = 0.01f;
	private const float HitFreeze_Min = 0.03f;
	private static AccessTools.FieldRef<SEMan, Character> _semanCharacterRef;
	private static bool _wetInit;
	private static void LogInfo(string msg)
	{
	}

	private static void LogError(string msg)
	{
	}

	private static void DLogAttackSpeed(string msg)
	{
	}

	private static void DLogWet(string msg)
	{
	}

	private static void DLogTooltip(string msg)
	{
	}

	private static void GetItemDropBonusesForPrefab(string prefabName, out float extraHp, out float extraStamina, out float extraEitr, out float extraAttackSpeedPercent, out float displayAttackSpeedPercent, out bool wetImmune)
	{
		extraHp = 0f;
		extraStamina = 0f;
		extraEitr = 0f;
		extraAttackSpeedPercent = 0f;
		displayAttackSpeedPercent = 0f;
		wetImmune = false;
		if (string.IsNullOrEmpty(prefabName))
		{
			return;
		}
		for (int i = 0; i < ExtraStatsConfig.Count; i++)
		{
			ExtraStatEntry extraStatEntry = ExtraStatsConfig[i];
			if (extraStatEntry.SourceType == ExtraSourceType.ItemDrop && string.Equals(prefabName, extraStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
			{
				switch (extraStatEntry.StatType)
				{
				case ExtraStatType.Health:
					extraHp += extraStatEntry.Value;
					break;
				case ExtraStatType.Stamina:
					extraStamina += extraStatEntry.Value;
					break;
				case ExtraStatType.Eitr:
					extraEitr += extraStatEntry.Value;
					break;
				case ExtraStatType.AttackSpeed:
					extraAttackSpeedPercent += extraStatEntry.Value;
					displayAttackSpeedPercent += (extraStatEntry.DisplayValue.HasValue ? extraStatEntry.DisplayValue.Value : extraStatEntry.Value);
					break;
				case ExtraStatType.WetImmune:
					wetImmune = true;
					break;
				}
			}
		}
	}

	private static void GetItemDropBonusesForPrefab(string prefabName, out float extraHp, out float extraStamina, out float extraEitr, out float extraAttackSpeedPercent, out bool wetImmune)
	{
		GetItemDropBonusesForPrefab(prefabName, out extraHp, out extraStamina, out extraEitr, out extraAttackSpeedPercent, out var _, out wetImmune);
	}

	private static void GetStatusEffectBonuses(string seRawName, out float extraHp, out float extraStamina, out float extraEitr, out float extraAttackSpeedPercent, out float displayAttackSpeedPercent, out bool wetImmune)
	{
		extraHp = 0f;
		extraStamina = 0f;
		extraEitr = 0f;
		extraAttackSpeedPercent = 0f;
		displayAttackSpeedPercent = 0f;
		wetImmune = false;
		if (string.IsNullOrEmpty(seRawName))
		{
			return;
		}
		string prefabName = Utils.GetPrefabName(seRawName);
		for (int i = 0; i < ExtraStatsConfig.Count; i++)
		{
			ExtraStatEntry extraStatEntry = ExtraStatsConfig[i];
			if (extraStatEntry.SourceType == ExtraSourceType.StatusEffect && string.Equals(prefabName, extraStatEntry.PrefabName, StringComparison.OrdinalIgnoreCase))
			{
				switch (extraStatEntry.StatType)
				{
				case ExtraStatType.Health:
					extraHp += extraStatEntry.Value;
					break;
				case ExtraStatType.Stamina:
					extraStamina += extraStatEntry.Value;
					break;
				case ExtraStatType.Eitr:
					extraEitr += extraStatEntry.Value;
					break;
				case ExtraStatType.AttackSpeed:
					extraAttackSpeedPercent += extraStatEntry.Value;
					displayAttackSpeedPercent += (extraStatEntry.DisplayValue.HasValue ? extraStatEntry.DisplayValue.Value : extraStatEntry.Value);
					break;
				case ExtraStatType.WetImmune:
					wetImmune = true;
					break;
				}
			}
		}
	}

	private static void GetStatusEffectBonuses(string seRawName, out float extraHp, out float extraStamina, out float extraEitr, out float extraAttackSpeedPercent, out bool wetImmune)
	{
		GetStatusEffectBonuses(seRawName, out extraHp, out extraStamina, out extraEitr, out extraAttackSpeedPercent, out var _, out wetImmune);
	}

	private static string BuildExtraStatsTooltipBlock(float extraHp, float extraStamina, float extraEitr, float displayAttackSpeedPercent, bool wetImmune)
	{
		if (extraHp == 0f && extraStamina == 0f && extraEitr == 0f && displayAttackSpeedPercent == 0f && !wetImmune)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text = "$health_DO";
		string text2 = "$stamina_DO";
		string text3 = "$eitr_DO";
		string text4 = "$attackspeed_DO";
		string text5 = "$immune_DO";
		string text6 = "$wet_DO";
		if (Localization.instance != null)
		{
			text = Localization.instance.Localize(text);
			text2 = Localization.instance.Localize(text2);
			text3 = Localization.instance.Localize(text3);
			text4 = Localization.instance.Localize(text4);
			text5 = Localization.instance.Localize(text5);
			text6 = Localization.instance.Localize(text6);
		}
		if (extraHp != 0f)
		{
			string arg = ((extraHp >= 0f) ? "+" : "");
			stringBuilder.Append($"\n{text}: <color=#f27979>{arg}{extraHp:F0}</color>");
		}
		if (extraStamina != 0f)
		{
			string arg2 = ((extraStamina >= 0f) ? "+" : "");
			stringBuilder.Append($"\n{text2}: <color=#ffff80>{arg2}{extraStamina:F0}</color>");
		}
		if (extraEitr != 0f)
		{
			string arg3 = ((extraEitr >= 0f) ? "+" : "");
			stringBuilder.Append($"\n{text3}: <color=#8686ee>{arg3}{extraEitr:F0}</color>");
		}
		if (displayAttackSpeedPercent != 0f)
		{
			int num = Mathf.RoundToInt(displayAttackSpeedPercent);
			string arg4 = ((num >= 0) ? "+" : "");
			stringBuilder.Append($"\n{text4}: <color=orange>{arg4}{num}%</color>");
		}
		if (wetImmune)
		{
			stringBuilder.Append("\n" + text5 + ": <color=orange>" + text6 + "</color>");
		}
		return stringBuilder.ToString();
	}

	// External integrations can edit this list. Check the current rules
	// before walking equipment and fetching native names for a missing stat.
	private static bool HasStat(ExtraStatType type)
	{
		foreach (var entry in ExtraStatsConfig)
			if (entry != null && entry.StatType == type) return true;
		return false;
	}

	private static bool HasWetImmune(Character c)
	{
		if (c == null || !HasStat(ExtraStatType.WetImmune))
		{
			return false;
		}
		try
		{
			Player player = c as Player;
			if (player != null)
			{
				Inventory inventory = player.GetInventory();
				if (inventory != null)
				{
					foreach (ItemDrop.ItemData itemData in inventory.GetAllItems())
					{
						if (itemData != null && itemData.m_equipped && !(itemData.m_dropPrefab == null))
						{
							string name = EquipmentNames.Read(itemData.m_dropPrefab);
							GetItemDropBonusesForPrefab(name, out var _, out var _, out var _, out var _, out var _, out var wetImmune);
							if (wetImmune)
							{
								DLogWet("WetImmune from ItemDrop: " + name);
								return true;
							}
						}
					}
				}
			}
			if (c.m_seman != null && c.m_seman.m_statusEffects != null)
			{
				List<StatusEffect> statusEffects = c.m_seman.m_statusEffects;
				for (int j = 0; j < statusEffects.Count; j++)
				{
					StatusEffect statusEffect = statusEffects[j];
					if (!(statusEffect == null))
					{
						string name2 = statusEffect.name;
						GetStatusEffectBonuses(name2, out var _, out var _, out var _, out var _, out var _, out var wetImmune2);
						if (wetImmune2)
						{
							string prefabName = Utils.GetPrefabName(name2);
							DLogWet("WetImmune from StatusEffect: " + name2 + " (clean=" + prefabName + ")");
							return true;
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError("Exception in HasWetImmune: " + ex);
		}
		return false;
	}

	private static void EnsureAttackInit()
	{
		if (!_attackInit)
		{
			_attackInit = true;
			_zanimRef = AccessTools.FieldRefAccess<Character, ZSyncAnimation>("m_zanim");
		}
	}

	private static HumanoidState GetAttackState(Humanoid h)
	{
		return _attackState.GetValue(h, (Humanoid _) => new HumanoidState());
	}

	private static void ApplyAnimSpeed(Humanoid h, HumanoidState state, float speed)
	{
		ZSyncAnimation zSyncAnimation = null;
		try
		{
			zSyncAnimation = _zanimRef(h);
		}
		catch (Exception)
		{
			return;
		}
		if (!(zSyncAnimation == null) && !Mathf.Approximately(state.LastAppliedSpeed, speed))
		{
			zSyncAnimation.SetSpeed(speed);
			state.LastAppliedSpeed = speed;
		}
	}

	private static void ResetForHumanoid(Humanoid h)
	{
		if (!(h == null))
		{
			EnsureAttackInit();
			if (!_attackState.TryGetValue(h, out var attackState)) return;
			ApplyAnimSpeed(h, attackState, 1f);
			attackState.HasDesiredSpeed = false;
			attackState.DesiredSpeed = 1f;
			attackState.WasInAttack = false;
			attackState.ActiveAttackDepth = 0;
			attackState.ActiveAttackMul = 1f;
		}
	}

	private static float ComputeTotalAttackSpeedPercentForHumanoid(Humanoid h)
	{
		float num = 0f;
		if (h == null)
		{
			return 0f;
		}
		try
		{
			Player player = h as Player;
			if (player != null)
			{
				Inventory inventory = player.GetInventory();
				if (inventory != null)
				{
					foreach (ItemDrop.ItemData itemData in inventory.GetAllItems())
					{
						if (itemData != null && itemData.m_equipped && !(itemData.m_dropPrefab == null))
						{
							string name = EquipmentNames.Read(itemData.m_dropPrefab);
							GetItemDropBonusesForPrefab(name, out var _, out var _, out var _, out var extraAttackSpeedPercent, out var _, out var _);
							if (extraAttackSpeedPercent != 0f)
							{
								num += extraAttackSpeedPercent;
								DLogAttackSpeed($"AttackSpeed from ItemDrop: {name} → {extraAttackSpeedPercent}%");
							}
						}
					}
				}
			}
			if (h.m_seman != null && h.m_seman.m_statusEffects != null)
			{
				List<StatusEffect> statusEffects = h.m_seman.m_statusEffects;
				for (int j = 0; j < statusEffects.Count; j++)
				{
					StatusEffect statusEffect = statusEffects[j];
					if (!(statusEffect == null))
					{
						string name2 = statusEffect.name;
						GetStatusEffectBonuses(name2, out var _, out var _, out var _, out var extraAttackSpeedPercent2, out var _, out var _);
						if (extraAttackSpeedPercent2 != 0f)
						{
							num += extraAttackSpeedPercent2;
							string prefabName = Utils.GetPrefabName(name2);
							DLogAttackSpeed($"AttackSpeed from StatusEffect: {name2} (clean={prefabName}) → {extraAttackSpeedPercent2}%");
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			LogError("Exception in ComputeTotalAttackSpeedPercentForHumanoid: " + ex);
		}
		return num;
	}

	private static void EnsureWetInit()
	{
		if (!_wetInit)
		{
			_wetInit = true;
			_semanCharacterRef = AccessTools.FieldRefAccess<SEMan, Character>("m_character");
		}
	}
}
