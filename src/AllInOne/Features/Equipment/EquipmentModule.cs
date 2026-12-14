// Adapted for AllInOne from Skarif-FastSwap. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace AllInOne.Equipment
{

	public static class EquipmentModule
	{
		public static ConfigEntry<bool> ModEnabled;

		internal static bool Active => AllInOne.Settings.Ready && ModEnabled.Value;

		public static ConfigEntry<float> SprintSheathStaminaCost;

		public static ConfigEntry<bool> AllowAttackCancelUnsheathe;

		public static ConfigEntry<bool> AllowWeaponSwitchWhileRunning;

		public static ConfigEntry<bool> LimitSlowdownRemovalToEquipmentAndConsumables;

		public static float UnsheatheTimer = 0f;

		public static bool OverrideMinorActionForAttack = false;

		private static int s_layer1EmptyStateHash = 0;

		public static readonly AccessTools.FieldRef<Character, Animator> GetAnimator = AccessTools.FieldRefAccess<Character, Animator>("m_animator");

		public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> GetRightItem = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_rightItem");

		public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> GetLeftItem = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_leftItem");

		public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> GetHiddenRightItem = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_hiddenRightItem");

		public static readonly AccessTools.FieldRef<Humanoid, ItemDrop.ItemData> GetHiddenLeftItem = AccessTools.FieldRefAccess<Humanoid, ItemDrop.ItemData>("m_hiddenLeftItem");

		internal static void ResetSession()
		{
			UnsheatheTimer = 0f;
			OverrideMinorActionForAttack = false;
		}

		internal static void Bind()
		{
			Swimming.Bind();
			ModEnabled = AllInOne.Settings.Bind("FastSwap - General", "Enabled", true, Loc.T("FastSwap.Enabled"), Loc.T("config.FastSwap.Enabled.help"));
			SprintSheathStaminaCost = AllInOne.Settings.Bind("FastSwap - Balance", "SprintStaminaCost", 0f, Loc.T("FastSwap.Sprint_Stamina_Cost"), Loc.T("config.FastSwap.SprintStaminaCost.help"));
			AllowAttackCancelUnsheathe = AllInOne.Settings.Bind("FastSwap - Features", "AllowAttackCancel", true, Loc.T("FastSwap.Allow_Attack_Cancel"), Loc.T("config.FastSwap.AllowAttackCancel.help"));
			AllowWeaponSwitchWhileRunning = AllInOne.Settings.Bind("FastSwap - Features", "AllowWeaponSwitchWhileRunning", true, Loc.T("FastSwap.Allow_Weapon_Switch_While_Running"), Loc.T("config.FastSwap.AllowWeaponSwitchWhileRunning.help"));
			LimitSlowdownRemovalToEquipmentAndConsumables = AllInOne.Settings.Bind("FastSwap - Features", "LimitSlowdownRemovalToEquipmentAndConsumables", true, Loc.T("FastSwap.Limit_Slowdown_Removal_To_Equipment_And_Consumables"), Loc.T("config.FastSwap.LimitSlowdownRemovalToEquipmentAndConsumables.help"));
		}

		public static bool CanApplySprintStamina(Player player)
		{
			if (player == null)
			{
				return false;
			}
			if (player.IsSwimming() || !player.IsOnGround())
			{
				return false;
			}
			return player.IsRunning();
		}

		public static bool IsSprintRestrictedItem(ItemDrop.ItemData item)
		{
			if (IsHandItem(item) && item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Tool)
			{
				return item.m_shared.m_buildPieces == null;
			}
			return false;
		}

		public static bool IsHandItem(ItemDrop.ItemData item)
		{
			if (item == null)
			{
				return false;
			}
			switch (item.m_shared.m_itemType)
			{
			case ItemDrop.ItemData.ItemType.OneHandedWeapon:
			case ItemDrop.ItemData.ItemType.Bow:
			case ItemDrop.ItemData.ItemType.Shield:
			case ItemDrop.ItemData.ItemType.TwoHandedWeapon:
			case ItemDrop.ItemData.ItemType.Torch:
			case ItemDrop.ItemData.ItemType.Tool:
			case ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft:
				return true;
			default:
				return false;
			}
		}

		public static void ApplySprintStamina(Player player)
		{
			if (CanApplySprintStamina(player))
			{
				float num = Mathf.Max(0f, SprintSheathStaminaCost.Value);
				if (player.HaveStamina(num))
				{
					player.UseStamina(num);
					return;
				}
				Hud.instance?.StaminaBarEmptyFlash();
				player.SetRun(run: false);
			}
		}

		public static void ForceInterruptEquipHip(Player player)
		{
			UnsheatheTimer = 0f;
			Animator animator = GetAnimator(player);
			if (animator == null || animator.layerCount <= 1)
			{
				return;
			}
			animator.ResetTrigger("equip_hip");
			if (s_layer1EmptyStateHash == 0)
			{
				int stateID = Animator.StringToHash("Empty");
				if (animator.HasState(1, stateID))
				{
					s_layer1EmptyStateHash = stateID;
				}
				else
				{
					s_layer1EmptyStateHash = Animator.StringToHash("None");
				}
			}
			if (s_layer1EmptyStateHash != 0)
			{
				animator.Play(s_layer1EmptyStateHash, 1, 0f);
				animator.Update(0f);
			}
		}
	}
	[HarmonyPatch(typeof(Player), "ToggleEquipped")]
	public static class Patch_Player_ToggleEquipped
	{
		public struct ToggleState
		{
			public bool Track;

			public bool Queued;

			public bool Equipped;
		}

		[HarmonyPrefix]
		public static bool Prefix(Player __instance, ItemDrop.ItemData item, ref bool __result, out ToggleState __state)
		{
			__state = default(ToggleState);
			if (!EquipmentModule.Active || __instance != Player.m_localPlayer || !EquipmentModule.IsSprintRestrictedItem(item))
			{
				return true;
			}
			__result = true;
			if (!EquipmentModule.AllowWeaponSwitchWhileRunning.Value && __instance.IsRunning())
			{
				return false;
			}
			if (__instance.InAttack() || __instance.InDodge() || __instance.IsDead())
			{
				return false;
			}
			__state = new ToggleState
			{
				Track = true,
				Queued = __instance.IsEquipActionQueued(item),
				Equipped = __instance.IsItemEquiped(item)
			};
			return true;
		}

		[HarmonyPostfix]
		public static void Postfix(Player __instance, ItemDrop.ItemData item, bool __result, ToggleState __state)
		{
			if (__result && __state.Track && ((!__state.Queued && __instance.IsEquipActionQueued(item)) || __state.Equipped != __instance.IsItemEquiped(item)))
			{
				EquipmentModule.ApplySprintStamina(__instance);
			}
		}
	}
	public static class HandEquipmentAttackCancel
	{
		private static readonly AccessTools.FieldRef<Player, List<Player.MinorActionData>> GetActionQueue = AccessTools.FieldRefAccess<Player, List<Player.MinorActionData>>("m_actionQueue");

		private static readonly AccessTools.FieldRef<Player, string> GetActionAnimation = AccessTools.FieldRefAccess<Player, string>("m_actionAnimation");

		private static readonly AccessTools.FieldRef<Character, ZSyncAnimation> GetZanim = AccessTools.FieldRefAccess<Character, ZSyncAnimation>("m_zanim");

		public static bool CanInterrupt(Player player)
		{
			if (!player.InAttack() && !player.InDodge() && !player.IsDead() && player.CanMove() && !player.IsKnockedBack())
			{
				return !player.IsStaggering();
			}
			return false;
		}

		public static bool TryComplete(Player player)
		{
			List<Player.MinorActionData> list = GetActionQueue(player);
			if (list.Count == 0)
			{
				return false;
			}
			Player.MinorActionData minorActionData = list[0];
			if (!EquipmentModule.IsHandItem(minorActionData.m_item) || (minorActionData.m_type != Player.MinorActionData.ActionType.Equip && minorActionData.m_type != Player.MinorActionData.ActionType.Unequip))
			{
				return false;
			}
			Animator animator = EquipmentModule.GetAnimator(player);
			if (animator != null && animator.layerCount > 1 && (IsOtherMinorAction(animator.GetCurrentAnimatorStateInfo(1)) || (animator.IsInTransition(1) && IsOtherMinorAction(animator.GetNextAnimatorStateInfo(1)))))
			{
				return false;
			}
			if (minorActionData.m_type == Player.MinorActionData.ActionType.Equip)
			{
				if (!player.EquipItem(minorActionData.m_item))
				{
					return false;
				}
			}
			else
			{
				player.UnequipItem(minorActionData.m_item);
			}
			list.Remove(minorActionData);
			GetZanim(player)?.SetBool("equipping", value: false);
			if (GetActionAnimation(player) == "equipping")
			{
				GetActionAnimation(player) = null;
			}
			return true;
		}

		private static bool IsOtherMinorAction(AnimatorStateInfo state)
		{
			if (state.tagHash == Animator.StringToHash("minoraction") && state.shortNameHash != Animator.StringToHash("Changing equipment") && state.shortNameHash != Animator.StringToHash("EquipExit"))
			{
				return state.shortNameHash != Animator.StringToHash("equip_hip");
			}
			return false;
		}
	}
	[HarmonyPatch(typeof(Player), "PlayerAttackInput")]
	public static class Patch_Player_PlayerAttackInput
	{
		[HarmonyPrefix]
		public static void Prefix(Player __instance, bool ___m_attack, bool ___m_attackHold, bool ___m_secondaryAttack, bool ___m_secondaryAttackHold)
		{
			if (EquipmentModule.Active && EquipmentModule.AllowAttackCancelUnsheathe.Value && !(__instance != Player.m_localPlayer) && (___m_attack || ___m_attackHold || ___m_secondaryAttack || ___m_secondaryAttackHold) && HandEquipmentAttackCancel.CanInterrupt(__instance) && HandEquipmentAttackCancel.TryComplete(__instance))
			{
				EquipmentModule.ForceInterruptEquipHip(__instance);
			}
		}
	}
	[HarmonyPatch(typeof(Player), "CheckRun")]
	public static class Patch_Player_CheckRun
	{
		private static readonly AccessTools.FieldRef<Player, List<Player.MinorActionData>> GetActionQueue = AccessTools.FieldRefAccess<Player, List<Player.MinorActionData>>("m_actionQueue");

		[HarmonyTranspiler]
		public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			MethodInfo objB = AccessTools.Method(typeof(Humanoid), "ClearActionQueue");
			MethodInfo operand = AccessTools.Method(typeof(Patch_Player_CheckRun), "ClearActionQueueForRun");
			int num = 0;
			foreach (CodeInstruction item in list)
			{
				if ((item.opcode == OpCodes.Callvirt || item.opcode == OpCodes.Call) && object.Equals(item.operand, objB))
				{
					item.opcode = OpCodes.Call;
					item.operand = operand;
					num++;
				}
			}
			if (num != 1)
			{
				throw new InvalidOperationException("FastSwap: expected one CheckRun queue-clear call, found " + num);
			}
			return list;
		}

		public static void ClearActionQueueForRun(Player player)
		{
			List<Player.MinorActionData> list = GetActionQueue(player);
			if (!Settings.Ready || player != Player.m_localPlayer)
			{
				list.Clear();
				return;
			}
			list.RemoveAll(Discard);
		}

		private static bool Discard(Player.MinorActionData action)
		{
			if (action == null) return true;
			bool equip = action.m_type is Player.MinorActionData.ActionType.Equip or Player.MinorActionData.ActionType.Unequip;
			return !RunPolicy.Keep(Settings.Ready, action.m_type == Player.MinorActionData.ActionType.Reload,
				equip, equip && EquipmentModule.IsHandItem(action.m_item), AllInOnePlugin.EquipWhileRunning.Value,
				AllInOnePlugin.ReloadWhileRunning.Value, EquipmentModule.Active && EquipmentModule.AllowWeaponSwitchWhileRunning.Value);
		}
	}
	[HarmonyPatch(typeof(ZInput), "GetButtonDown")]
	public static class Patch_ZInput_GetButtonDown
	{
		[HarmonyPostfix]
		public static void Postfix(string name, ref bool __result)
		{
			if (__result || name == null || !name.StartsWith("Hotbar") || (name.Length != 7 && name.Length != 10) || name[6] < '1' || name[6] > '8' || (name.Length == 10 && !name.EndsWith("Alt")) || !EquipmentModule.Active || !EquipmentModule.AllowWeaponSwitchWhileRunning.Value || Player.m_localPlayer == null || (!ZInput.GetButton("Run") && !ZInput.GetKey(KeyCode.LeftShift) && !ZInput.GetKey(KeyCode.RightShift)))
			{
				return;
			}
			InputAction inputAction = ZInput.instance?.GetButtonDef(name)?.ButtonAction;
			if (inputAction == null || !inputAction.enabled)
			{
				return;
			}
			foreach (InputBinding binding in inputAction.bindings)
			{
				if (!binding.isComposite && !binding.isPartOfComposite && !string.IsNullOrEmpty(binding.effectivePath) && InputSystem.FindControl(binding.effectivePath) is KeyControl { wasPressedThisFrame: not false })
				{
					__result = true;
					break;
				}
			}
		}
	}
	[HarmonyPatch(typeof(Player), "InMinorActionSlowdown")]
	public static class Patch_Player_InMinorActionSlowdown
	{
		private static readonly int MinorActionTag = Animator.StringToHash("minoraction");

		private static readonly int EquipHip = Animator.StringToHash("equip_hip");

		private static readonly int EquipHead = Animator.StringToHash("equip_head");

		private static readonly int ChangingEquipment = Animator.StringToHash("Changing equipment");

		private static readonly int EquipExit = Animator.StringToHash("EquipExit");

		private static readonly int Eat = Animator.StringToHash("eat");

		[HarmonyPostfix]
		public static void Postfix(Player __instance, ref bool __result)
		{
			if (!__result || !EquipmentModule.Active || __instance != Player.m_localPlayer)
			{
				return;
			}
			if (!EquipmentModule.LimitSlowdownRemovalToEquipmentAndConsumables.Value)
			{
				__result = false;
				return;
			}
			Animator animator = EquipmentModule.GetAnimator(__instance);
			if (!(animator == null) && animator.layerCount > 1)
			{
				__result = ShouldKeepSlowdown(animator.GetCurrentAnimatorStateInfo(1)) || (animator.IsInTransition(1) && ShouldKeepSlowdown(animator.GetNextAnimatorStateInfo(1)));
			}
		}

		private static bool ShouldKeepSlowdown(AnimatorStateInfo state)
		{
			if (state.tagHash != MinorActionTag)
			{
				return false;
			}
			int shortNameHash = state.shortNameHash;
			if (shortNameHash != EquipHip && shortNameHash != EquipHead && shortNameHash != ChangingEquipment && shortNameHash != EquipExit)
			{
				return shortNameHash != Eat;
			}
			return false;
		}
	}
	[HarmonyPatch(typeof(Humanoid), "HideHandItems")]
	public static class Patch_Humanoid_HideHandItems
	{
		[HarmonyPrefix]
		public static void Prefix(Humanoid __instance)
		{
			if (EquipmentModule.Active && __instance is Player player && player == Player.m_localPlayer && (EquipmentModule.GetRightItem(player) != null || EquipmentModule.GetLeftItem(player) != null) && EquipmentModule.CanApplySprintStamina(player))
			{
				float value = EquipmentModule.SprintSheathStaminaCost.Value;
				if (player.HaveStamina(value))
				{
					player.UseStamina(value);
					return;
				}
				Hud.instance?.StaminaBarEmptyFlash();
				player.SetRun(run: false);
			}
		}
	}
	[HarmonyPatch(typeof(Humanoid), "ShowHandItems")]
	public static class Patch_Humanoid_ShowHandItems
	{
		[HarmonyPrefix]
		public static void Prefix(Humanoid __instance)
		{
			if (!EquipmentModule.Active || !(__instance is Player player) || !(player == Player.m_localPlayer) || (EquipmentModule.GetHiddenRightItem(player) == null && EquipmentModule.GetHiddenLeftItem(player) == null))
			{
				return;
			}
			if (EquipmentModule.CanApplySprintStamina(player))
			{
				float value = EquipmentModule.SprintSheathStaminaCost.Value;
				if (player.HaveStamina(value))
				{
					player.UseStamina(value);
				}
				else
				{
					Hud.instance?.StaminaBarEmptyFlash();
					player.SetRun(run: false);
				}
			}
			EquipmentModule.UnsheatheTimer = 1.2f;
		}
	}
	[HarmonyPatch(typeof(Humanoid), "StartAttack")]
	public static class Patch_Humanoid_StartAttack
	{
		[HarmonyPrefix]
		public static void Prefix(Humanoid __instance)
		{
			if (EquipmentModule.Active && EquipmentModule.AllowAttackCancelUnsheathe.Value && __instance is Player player && player == Player.m_localPlayer && HandEquipmentAttackCancel.CanInterrupt(player) && (HandEquipmentAttackCancel.TryComplete(player) || !(EquipmentModule.UnsheatheTimer <= 0f)))
			{
				EquipmentModule.OverrideMinorActionForAttack = true;
				EquipmentModule.ForceInterruptEquipHip(player);
			}
		}

		[HarmonyPostfix]
		public static void Postfix(Humanoid __instance, bool __result)
		{
			EquipmentModule.OverrideMinorActionForAttack = false;
			if (__result && __instance is Player)
			{
				EquipmentModule.UnsheatheTimer = 0f;
			}
		}
	}
	[HarmonyPatch(typeof(Player), "UpdateAttackBowDraw")]
	public static class Patch_Player_UpdateAttackBowDraw
	{
		private static readonly int MinorAction = Animator.StringToHash("minoraction");

		private static readonly int MinorActionFast = Animator.StringToHash("minoraction_fast");

		private static readonly int EquipHip = Animator.StringToHash("equip_hip");

		[HarmonyPrefix]
		public static void Prefix(Player __instance, bool ___m_attackHold, bool ___m_blocking, ref float ___m_attackDrawTime, out bool __state)
		{
			__state = EquipmentModule.OverrideMinorActionForAttack;
			if (!EquipmentModule.Active || !EquipmentModule.AllowAttackCancelUnsheathe.Value || __instance != Player.m_localPlayer || !___m_attackHold || ___m_blocking || __instance.IsAttached() || EquipmentModule.UnsheatheTimer <= 0f || !HandEquipmentAttackCancel.CanInterrupt(__instance))
			{
				return;
			}
			Animator animator = EquipmentModule.GetAnimator(__instance);
			if (!(animator == null) && animator.layerCount > 1 && !IsOtherAction(animator.GetCurrentAnimatorStateInfo(1)) && (!animator.IsInTransition(1) || !IsOtherAction(animator.GetNextAnimatorStateInfo(1))))
			{
				EquipmentModule.ForceInterruptEquipHip(__instance);
				EquipmentModule.OverrideMinorActionForAttack = true;
				if (___m_attackDrawTime < 0f)
				{
					___m_attackDrawTime = 0f;
				}
			}
		}

		private static bool IsOtherAction(AnimatorStateInfo state)
		{
			if (state.tagHash == MinorAction || state.tagHash == MinorActionFast)
			{
				return state.shortNameHash != EquipHip;
			}
			return false;
		}

		[HarmonyPostfix]
		public static void Postfix(bool __state)
		{
			EquipmentModule.OverrideMinorActionForAttack = __state;
		}

		[HarmonyFinalizer]
		public static void Finalizer(bool __state)
		{
			EquipmentModule.OverrideMinorActionForAttack = __state;
		}
	}
	[HarmonyPatch(typeof(Player), "InMinorAction")]
	public static class Patch_Player_InMinorAction
	{
		[HarmonyPrefix]
		public static bool Prefix(ref bool __result)
		{
			if (EquipmentModule.OverrideMinorActionForAttack)
			{
				__result = false;
				return false;
			}
			return true;
		}
	}
	[HarmonyPatch(typeof(Player), "Update")]
	public static class Patch_Player_Update
	{
		[HarmonyPostfix]
		public static void Postfix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer) && EquipmentModule.UnsheatheTimer > 0f)
			{
				EquipmentModule.UnsheatheTimer -= Time.deltaTime;
			}
		}
	}
}
