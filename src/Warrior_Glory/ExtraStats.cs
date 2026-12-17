using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;
using ValheimCommon.Performance;
using Warrior_Glory;
public static class ExtraStats
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool AttackSpeed = false;
		public const bool WetImmune = false;
		public const bool Tooltips = false;
		public const bool FoodStats = false;
		public const bool BlockReturn = false;
		public const bool SkillLevelBonus = false;
	}

	public enum ExtraStatType
	{
		Health,
		Stamina,
		Eitr,
		AttackSpeed,
		WetImmune,
		BlockStaminaReturn,
		BlockHealthReturn,
		BlockEitrReturn,
		SkillLevelBonus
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
		public string CustomSkillName;
		public Skills.SkillType Skill;
		public ExtraStatEntry(string prefab, ExtraStatType stat, string skill, float value, ExtraSourceType source)
			: this(prefab, stat, value, source)
		{
			CustomSkillName = skill;
		}

		public ExtraStatEntry(string prefab, ExtraStatType stat, Skills.SkillType skill, float value, ExtraSourceType source)
			: this(prefab, stat, value, source)
		{
			Skill = skill;
		}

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
		private static void Warrior_Glory_FoodBonuses(Player __instance, ref float hp, ref float stamina, ref float eitr)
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
				BlockReturns blockReturnsForPrefab = GetBlockReturnsForPrefab(name, ExtraSourceType.ItemDrop);
				if (extraHp == 0f && extraStamina == 0f && extraEitr == 0f && displayAttackSpeedPercent == 0f && !wetImmune && !blockReturnsForPrefab.HasAny)
				{
					return;
				}
				string text = BuildExtraStatsTooltipBlock(extraHp, extraStamina, extraEitr, displayAttackSpeedPercent, wetImmune) + BuildBlockReturnTooltip(blockReturnsForPrefab);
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
				InsertSkillTooltip(__instance, ref __result);
				string name = __instance.name;
				string prefabName = Utils.GetPrefabName(name);
				DLogTooltip("SE GetTooltipString for " + name + " (clean=" + prefabName + ")");
				GetStatusEffectBonuses(name, out var extraHp, out var extraStamina, out var extraEitr, out var _, out var displayAttackSpeedPercent, out var wetImmune);
				BlockReturns blockReturnsForPrefab = GetBlockReturnsForPrefab(prefabName, ExtraSourceType.StatusEffect);
				if (extraHp == 0f && extraStamina == 0f && extraEitr == 0f && displayAttackSpeedPercent == 0f && !wetImmune && !blockReturnsForPrefab.HasAny)
				{
					return;
				}
				string text = BuildExtraStatsTooltipBlock(extraHp, extraStamina, extraEitr, displayAttackSpeedPercent, wetImmune) + BuildBlockReturnTooltip(blockReturnsForPrefab);
				if (!string.IsNullOrEmpty(text))
				{
					if (text.StartsWith("\n"))
					{
						text = text.Substring(1);
					}
					DLogTooltip($"Appending SE extras for {name} (clean={prefabName}): HP {extraHp}, Stamina {extraStamina}, Eitr {extraEitr}, AttackSpeed(Display)% {displayAttackSpeedPercent}, WetImmune {wetImmune}");
					if (blockReturnsForPrefab.HasAny && !string.IsNullOrEmpty(__result) && !__result.EndsWith("\n"))
					{
						__result += "\n";
					}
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
		private static void Warrior_Glory_StartAttack(Humanoid __instance, Character target, bool secondaryAttack, ref bool __result)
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
		private static void Warrior_Glory_UpdateAttack(Humanoid __instance, ref float dt)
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
		private static void Warrior_Glory_MaintainAttackSpeed(Humanoid __instance, float fixedDeltaTime)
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
		private static void Warrior_Glory_ScaleFreezeFrame(Character __instance, ref float duration)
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
		private static void Warrior_Glory_ReapplyAttackSpeed(CharacterAnimEvent __instance, float dt)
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

	private struct BlockReturns
	{
		public float Stamina;
		public float Health;
		public float Eitr;
		public bool HasAny
		{
			get
			{
				if (!(Stamina > 0f) && !(Health > 0f))
				{
					return Eitr > 0f;
				}
				return true;
			}
		}

		public void Add(BlockReturns other)
		{
			Stamina += other.Stamina;
			Health += other.Health;
			Eitr += other.Eitr;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
	public static class Humanoid_BlockAttack_ExtraStatsPatch
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			MethodInfo methodInfo = AccessTools.Method(typeof(HitData), "BlockDamage", new Type[1] { typeof(float) });
			MethodInfo methodInfo2 = AccessTools.Method(typeof(Humanoid_BlockAttack_ExtraStatsPatch), "ApplyBlockReturns");
			int num = 0;
			foreach (CodeInstruction item in list)
			{
				if (methodInfo != null && item.Calls(methodInfo))
				{
					num++;
				}
			}
			if (num != 1 || methodInfo2 == null)
			{
				Debug.LogWarning("[ExtraStats] BlockAttack success marker not found uniquely; block return patch skipped.");
				return list;
			}
			LocalBuilder operand = generator.DeclareLocal(typeof(bool));
			List<CodeInstruction> list2 = new List<CodeInstruction>();
			list2.Add(new CodeInstruction(OpCodes.Ldc_I4_0));
			list2.Add(new CodeInstruction(OpCodes.Stloc, operand));
			foreach (CodeInstruction item2 in list)
			{
				if (item2.opcode == OpCodes.Ret)
				{
					CodeInstruction codeInstruction = new CodeInstruction(OpCodes.Ldarg_0);
					codeInstruction.labels.AddRange(item2.labels);
					item2.labels.Clear();
					list2.Add(codeInstruction);
					list2.Add(new CodeInstruction(OpCodes.Ldloc, operand));
					list2.Add(new CodeInstruction(OpCodes.Call, methodInfo2));
				}
				list2.Add(item2);
				if (item2.Calls(methodInfo))
				{
					list2.Add(new CodeInstruction(OpCodes.Ldc_I4_1));
					list2.Add(new CodeInstruction(OpCodes.Stloc, operand));
				}
			}
			return list2;
		}

		private static void ApplyBlockReturns(Humanoid humanoid, bool succeeded)
		{
			try
			{
				if (!succeeded || !(humanoid is Player player))
				{
					return;
				}
				if (_blockReturnNview == null)
				{
					_blockReturnNview = AccessTools.FieldRefAccess<Character, ZNetView>("m_nview");
				}
				ZNetView zNetView = _blockReturnNview(player);
				if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner() || player.IsDead())
				{
					return;
				}
				BlockReturns blockReturns = default;
				Inventory inventory = player.GetInventory();
				if (inventory != null)
				{
					foreach (ItemDrop.ItemData equippedItem in inventory.GetAllItems())
					{
						if (equippedItem != null && equippedItem.m_equipped && !(equippedItem.m_dropPrefab == null))
						{
							blockReturns.Add(GetBlockReturnsForPrefab(EquipmentNames.Read(equippedItem.m_dropPrefab), ExtraSourceType.ItemDrop));
						}
					}
				}
				if (player.m_seman != null && player.m_seman.m_statusEffects != null)
				{
					foreach (StatusEffect statusEffect in player.m_seman.m_statusEffects)
					{
						if (!(statusEffect == null))
						{
							blockReturns.Add(GetBlockReturnsForPrefab(Utils.GetPrefabName(statusEffect.name), ExtraSourceType.StatusEffect));
						}
					}
				}
				if (blockReturns.HasAny)
				{
					if (blockReturns.Stamina > 0f && !float.IsInfinity(blockReturns.Stamina))
					{
						player.AddStamina(blockReturns.Stamina);
					}
					if (blockReturns.Health > 0f && !float.IsInfinity(blockReturns.Health))
					{
						player.Heal(blockReturns.Health);
					}
					if (blockReturns.Eitr > 0f && !float.IsInfinity(blockReturns.Eitr))
					{
						player.AddEitr(blockReturns.Eitr);
					}
				}
			}
			catch (Exception ex)
			{
				LogError("Exception in Humanoid_BlockAttack_ExtraStatsPatch: " + ex);
			}
		}
	}

	private sealed class EffectData
	{
		public readonly List<Bonus> Bonuses = new List<Bonus>();
	}

	private sealed class Bonus
	{
		public readonly Skills.SkillType Skill;
		public readonly float Value;
		public Bonus(Skills.SkillType skill, float value)
		{
			Skill = skill;
			Value = value;
		}
	}

	public static bool DEBUG = false;
	public static readonly List<ExtraStatEntry> ExtraStatsConfig = new List<ExtraStatEntry>
	{
		new ExtraStatEntry("ArmorBlackJuggernautCape_DO", ExtraStatType.BlockStaminaReturn, 5f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorCharredWarlordCape_DO", ExtraStatType.BlockHealthReturn, 3f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorCharredWarlordCape_DO", ExtraStatType.Health, 30f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorLegionaryBelt_DO", ExtraStatType.Stamina, 15f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorCaptainCape_DO", ExtraStatType.Stamina, 15f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("ArmorNocturneBladeCape_DO", ExtraStatType.Stamina, 20f, ExtraSourceType.ItemDrop),
		new ExtraStatEntry("SE_LegionaryArmor_DO", ExtraStatType.SkillLevelBonus, "Throwing", 2f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_SilentThornArmor_DO", ExtraStatType.SkillLevelBonus, "Throwing", 2f, ExtraSourceType.StatusEffect),
		new ExtraStatEntry("SE_NocturneBladeArmor_DO", ExtraStatType.SkillLevelBonus, "Throwing", 10f, ExtraSourceType.StatusEffect)
	};
	private static readonly ConditionalWeakTable<Humanoid, HumanoidState> _attackState = new ConditionalWeakTable<Humanoid, HumanoidState>();
	private static AccessTools.FieldRef<Character, ZSyncAnimation> _zanimRef;
	private static bool _attackInit;
	private const float HitFreeze_Default = 0.15f;
	private const float HitFreeze_Epsilon = 0.01f;
	private const float HitFreeze_Min = 0.03f;
	private static AccessTools.FieldRef<SEMan, Character> _semanCharacterRef;
	private static bool _wetInit;
	private static AccessTools.FieldRef<Character, ZNetView> _blockReturnNview;
	private static ConditionalWeakTable<StatusEffect, EffectData> Owned = new ConditionalWeakTable<StatusEffect, EffectData>();
	private static bool initialized;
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

	private static BlockReturns GetBlockReturnsForPrefab(string prefabName, ExtraSourceType source)
	{
		BlockReturns result = default;
		if (string.IsNullOrEmpty(prefabName))
		{
			return result;
		}
		foreach (ExtraStatEntry item in ExtraStatsConfig)
		{
			if (item.SourceType == source && string.Equals(item.PrefabName, prefabName, StringComparison.OrdinalIgnoreCase) && item.Value > 0f && !float.IsInfinity(item.Value))
			{
				switch (item.StatType)
				{
				case ExtraStatType.BlockStaminaReturn:
					result.Stamina += item.Value;
					break;
				case ExtraStatType.BlockHealthReturn:
					result.Health += item.Value;
					break;
				case ExtraStatType.BlockEitrReturn:
					result.Eitr += item.Value;
					break;
				}
			}
		}
		return result;
	}

	private static string BuildBlockReturnTooltip(BlockReturns value)
	{
		if (!value.HasAny)
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder();
		string text = "$block_stamina_return_DO";
		string text2 = "$block_health_return_DO";
		string text3 = "$block_eitr_return_DO";
		if (Localization.instance != null)
		{
			text = Localization.instance.Localize(text);
			text2 = Localization.instance.Localize(text2);
			text3 = Localization.instance.Localize(text3);
		}
		if (value.Stamina > 0f)
		{
			stringBuilder.Append($"\n{text}: <color=#ffff80>+{value.Stamina:F0}</color>");
		}
		if (value.Health > 0f)
		{
			stringBuilder.Append($"\n{text2}: <color=#f27979>+{value.Health:F0}</color>");
		}
		if (value.Eitr > 0f)
		{
			stringBuilder.Append($"\n{text3}: <color=#8686ee>+{value.Eitr:F0}</color>");
		}
		return stringBuilder.ToString();
	}

	public static void Initialize(AssetBundle bundle, ManualLogSource logger)
	{
		if (initialized || !ExtraStatsConfig.Exists((ExtraStatEntry d) => d.StatType == ExtraStatType.SkillLevelBonus && d.SourceType == ExtraSourceType.StatusEffect))
		{
			return;
		}
		if (bundle == null)
		{
			throw new ArgumentNullException("bundle");
		}
		Dictionary<string, StatusEffect> dictionary = new Dictionary<string, StatusEffect>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		StatusEffect[] array = bundle.LoadAllAssets<StatusEffect>();
		foreach (StatusEffect statusEffect in array)
		{
			if (!(statusEffect == null))
			{
				if (dictionary.ContainsKey(statusEffect.name))
				{
					hashSet.Add(statusEffect.name);
				}
				else
				{
					dictionary.Add(statusEffect.name, statusEffect);
				}
			}
		}
		ConditionalWeakTable<StatusEffect, EffectData> conditionalWeakTable = new ConditionalWeakTable<StatusEffect, EffectData>();
		int num2 = 0;
		foreach (ExtraStatEntry def in ExtraStatsConfig)
		{
			if (def.StatType != ExtraStatType.SkillLevelBonus || def.SourceType != ExtraSourceType.StatusEffect)
			{
				continue;
			}
			if (hashSet.Contains(def.PrefabName) || !dictionary.TryGetValue(def.PrefabName, out var value))
			{
				logger?.LogWarning("[ExtraStats] Missing or ambiguous own asset: " + def.PrefabName);
				continue;
			}
			if (!(value is SE_Stats) || value.GetType().GetMethod("GetTooltipString", Type.EmptyTypes)?.DeclaringType != typeof(SE_Stats))
			{
				logger?.LogWarning("[ExtraStats] Unsupported tooltip implementation: " + def.PrefabName);
				continue;
			}
			Skills.SkillType skill;
			try
			{
				skill = ((def.CustomSkillName == null) ? def.Skill : CustomSkills.GetSkillType(def.CustomSkillName));
			}
			catch (Exception ex)
			{
				logger?.LogWarning("[ExtraStats] Invalid skill for " + def.PrefabName + ": " + ex.Message);
				continue;
			}
			if (skill != Skills.SkillType.None && !float.IsNaN(def.Value) && !float.IsInfinity(def.Value) && def.Value != 0f)
			{
				EffectData value2 = conditionalWeakTable.GetValue(value, (StatusEffect _) => new EffectData());
				if (!value2.Bonuses.Exists((Bonus b) => b.Skill == skill && b.Value == def.Value))
				{
					value2.Bonuses.Add(new Bonus(skill, def.Value));
					num2++;
				}
			}
		}
		if (num2 == 0)
		{
			return;
		}
		Owned = conditionalWeakTable;
		Harmony harmony = new Harmony(typeof(ExtraStats).Assembly.GetName().Name + ".ExtraStats.SkillLevelBonus");
		try
		{
			harmony.Patch(AccessTools.Method(typeof(StatusEffect), "Clone"), null, new HarmonyMethod(typeof(ExtraStats), "ClonePostfix"));
			harmony.Patch(AccessTools.Method(typeof(SEMan), "ModifySkillLevel"), null, new HarmonyMethod(typeof(ExtraStats), "ModifySkillLevelPostfix"));
			initialized = true;
		}
		catch (Exception arg)
		{
			harmony.UnpatchSelf();
			Owned = new ConditionalWeakTable<StatusEffect, EffectData>();
			logger?.LogError($"[ExtraStats] Initialization failed: {arg}");
		}
	}

	private static void ClonePostfix(StatusEffect __instance, StatusEffect __result)
	{
		if ((object)__result != null && Owned.TryGetValue(__instance, out var data))
		{
			Owned.GetValue(__result, (StatusEffect _) => data);
		}
	}

	private static void ModifySkillLevelPostfix(SEMan __instance, Skills.SkillType skill, ref float level)
	{
		if (skill == Skills.SkillType.None)
		{
			return;
		}
		List<StatusEffect> statusEffects = __instance.GetStatusEffects();
		for (int i = 0; i < statusEffects.Count; i++)
		{
			if (!Owned.TryGetValue(statusEffects[i], out var value))
			{
				continue;
			}
			foreach (Bonus bonuse in value.Bonuses)
			{
				if (bonuse.Skill == skill || bonuse.Skill == Skills.SkillType.All)
				{
					level += bonuse.Value;
				}
			}
		}
	}

	private static string SkillLine(Skills.SkillType skill, float value)
	{
		string text = "$skill_" + skill.ToString().ToLower();
		string arg = Localization.instance.Localize(text);
		return string.Format("{0} <color=orange>{1}</color>\n", arg, value.ToString("+0;-0"));
	}

	private static void InsertSkillTooltip(SE_Stats __instance, ref string __result)
	{
		if (!Owned.TryGetValue(__instance, out var value) || Localization.instance == null)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (Bonus bonuse in value.Bonuses)
		{
			stringBuilder.Append(SkillLine(bonuse.Skill, bonuse.Value));
		}
		if (stringBuilder.Length == 0)
		{
			return;
		}
		string text = __result ?? string.Empty;
		StringBuilder stringBuilder2 = new StringBuilder();
		HitData.DamageTypes percentigeDamageModifiers = __instance.m_percentigeDamageModifiers;
		AppendDamage(stringBuilder2, "$inventory_blunt", percentigeDamageModifiers.m_blunt);
		AppendDamage(stringBuilder2, "$inventory_slash", percentigeDamageModifiers.m_slash);
		AppendDamage(stringBuilder2, "$inventory_pierce", percentigeDamageModifiers.m_pierce);
		AppendDamage(stringBuilder2, "$inventory_chop", percentigeDamageModifiers.m_chop);
		AppendDamage(stringBuilder2, "$inventory_pickaxe", percentigeDamageModifiers.m_pickaxe);
		AppendDamage(stringBuilder2, "$inventory_fire", percentigeDamageModifiers.m_fire);
		AppendDamage(stringBuilder2, "$inventory_frost", percentigeDamageModifiers.m_frost);
		AppendDamage(stringBuilder2, "$inventory_lightning", percentigeDamageModifiers.m_lightning);
		AppendDamage(stringBuilder2, "$inventory_poison", percentigeDamageModifiers.m_poison);
		AppendDamage(stringBuilder2, "$inventory_spirit", percentigeDamageModifiers.m_spirit);
		if (__instance.m_ttl > 1f)
		{
			stringBuilder2.AppendFormat("$se_ttl: <color=orange>{0}</color>\n", __instance.m_ttl.ToString());
		}
		string text2 = stringBuilder2.ToString();
		int num = text.Length;
		if (text2.Length > 0)
		{
			int num2 = text.LastIndexOf(text2, StringComparison.Ordinal);
			if (num2 >= 0)
			{
				num = num2;
			}
			else
			{
				Skills.SkillType skillType = ((__instance.m_skillLevel2 != Skills.SkillType.None) ? __instance.m_skillLevel2 : __instance.m_skillLevel);
				if (skillType != Skills.SkillType.None)
				{
					float value2 = ((__instance.m_skillLevel2 != Skills.SkillType.None) ? __instance.m_skillLevelModifier2 : __instance.m_skillLevelModifier);
					string text3 = SkillLine(skillType, value2);
					num2 = text.LastIndexOf(text3, StringComparison.Ordinal);
					if (num2 >= 0)
					{
						num = num2 + text3.Length;
					}
				}
			}
		}
		string text4 = ((num > 0 && text[num - 1] != '\n') ? "\n" : "");
		__result = text.Insert(num, text4 + stringBuilder.ToString());
	}

	private static void AppendDamage(StringBuilder sb, string key, float value)
	{
		if (value != 0f)
		{
			sb.AppendFormat("{0}: <color=orange>{1}%</color>\n", key, (value * 100f).ToString("+0;-0"));
		}
	}
}
