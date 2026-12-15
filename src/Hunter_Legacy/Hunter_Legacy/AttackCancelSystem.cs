using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Hunter_Legacy;

public static class AttackCancelSystem
{
	private sealed class RecoveryState
	{
		public bool Free;
		public bool CancelRequested;
		public Animator Animator;
		public int SourceStateHash;
		public int SourceClipInstanceId;
	}

	private const string SystemPrefix = "HL";
	private const string GlobalOwnershipKey = "Dreanegade.AttackCancelSystem.Owner";
	private const bool DebugLogging = false;
	private const string LogPrefix = "[HL:AttackCancelSystem]";
	private const string HarmonyId = "HL.AttackCancelSystem";
	private const string MovementStateFullPath = "Base Layer.Movement";
	private const float CancelBlendTime = 0.2f;
	private const float MovementInputThreshold = 0.01f;
	private static readonly int AttackTagHash = Animator.StringToHash("attack");
	private static readonly int MovementStateHash = Animator.StringToHash("Base Layer.Movement");
	private static readonly Dictionary<int, RecoveryState> States = new Dictionary<int, RecoveryState>();
	private static bool s_initialized;
	private static bool s_isOwner;
	private static Harmony s_harmony;
	public static void Initialize()
	{
		if (!s_initialized)
		{
			s_initialized = true;
			object data = AppDomain.CurrentDomain.GetData("Dreanegade.AttackCancelSystem.Owner");
			if (data != null)
			{
				s_isOwner = false;
				Log("Global AttackCancelSystem already owned by '" + data?.ToString() + "'. This copy will remain passive.");
				return;
			}
			AppDomain.CurrentDomain.SetData("Dreanegade.AttackCancelSystem.Owner", "HL");
			s_isOwner = true;
			AppDomain.CurrentDomain.SetData("DO_AttackCancelSystem_IsFreeRecoveryOpen", new Func<Player, bool>(IsFreeRecoveryOpenInternal));
			s_harmony = new Harmony("HL.AttackCancelSystem");
			Patch(AccessTools.Method(typeof(Humanoid), "InAttack"), null, new HarmonyMethod(typeof(AttackCancelSystem), "Humanoid_InAttack_Postfix"));
			Patch(AccessTools.Method(typeof(Player), "SetControls"), new HarmonyMethod(typeof(AttackCancelSystem), "Player_SetControls_Prefix"));
			Patch(AccessTools.Method(typeof(Humanoid), "StartAttack"), null, new HarmonyMethod(typeof(AttackCancelSystem), "Humanoid_StartAttack_Postfix"));
			Patch(AccessTools.Method(typeof(Player), "FixedUpdate"), null, new HarmonyMethod(typeof(AttackCancelSystem), "Player_FixedUpdate_Postfix"));
			Log("Initialized as global owner.");
		}
	}

	public static bool IsFreeRecoveryOpen(Player player)
	{
		if (player == null || Player.m_localPlayer != player)
		{
			return false;
		}
		if (AppDomain.CurrentDomain.GetData("DO_AttackCancelSystem_IsFreeRecoveryOpen") is Func<Player, bool> func)
		{
			return func(player);
		}
		return false;
	}

	private static bool IsFreeRecoveryOpenInternal(Player player)
	{
		if (!s_isOwner || player == null || Player.m_localPlayer != player)
		{
			return false;
		}
		RecoveryState existingState = GetExistingState(player);
		if (existingState != null && existingState.Free)
		{
			return IsRecoveryStillValid(existingState);
		}
		return false;
	}

	private static void Patch(MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null)
	{
		if (original == null)
		{
			LogWarning("Harmony patch target was not found.");
		}
		else
		{
			s_harmony.Patch(original, prefix, postfix);
		}
	}

	internal static void OnFree(AttackCancelReceiver receiver)
	{
		if (!s_isOwner || receiver == null)
		{
			return;
		}
		Player componentInParent = receiver.GetComponentInParent<Player>();
		if (componentInParent == null || Player.m_localPlayer != componentInParent)
		{
			return;
		}
		Animator animator = receiver.GetComponent<Animator>();
		if (animator == null)
		{
			animator = componentInParent.GetComponentInChildren<Animator>();
		}
		if (!(animator == null))
		{
			if (!IsAnimatorPhysicallyInAttack(animator))
			{
				LogWarning("Free ignored for '" + SafePlayerName(componentInParent) + "': Animator is not physically in attack.");
				return;
			}
			AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(0);
			AnimationClip dominantCurrentClip = GetDominantCurrentClip(animator, 0);
			RecoveryState state = GetState(componentInParent);
			state.Free = true;
			state.CancelRequested = false;
			state.Animator = animator;
			state.SourceStateHash = currentAnimatorStateInfo.fullPathHash;
			state.SourceClipInstanceId = ((dominantCurrentClip != null) ? dominantCurrentClip.GetInstanceID() : 0);
			Log("Free opened for '" + SafePlayerName(componentInParent) + "'" + $" | stateHash={state.SourceStateHash}" + " | clip=" + ((dominantCurrentClip != null) ? dominantCurrentClip.name : "NULL"));
		}
	}

	private static void Humanoid_InAttack_Postfix(Humanoid __instance, ref bool __result)
	{
		if (!s_isOwner || !__result)
		{
			return;
		}
		Player player = __instance as Player;
		if (player == null || Player.m_localPlayer != player)
		{
			return;
		}
		RecoveryState existingState = GetExistingState(player);
		if (existingState != null && existingState.Free)
		{
			if (!IsRecoveryStillValid(existingState))
			{
				ClearState(player, existingState, "Free recovery no longer valid");
			}
			else
			{
				__result = false;
			}
		}
	}

	private static void Player_SetControls_Prefix(Player __instance, Vector3 movedir, bool attack, bool attackHold, bool secondaryAttack, bool secondaryAttackHold, bool block, bool blockHold, bool jump, bool crouch, bool run, bool autoRun, bool dodge = false)
	{
		if (!s_isOwner || __instance == null || Player.m_localPlayer != __instance)
		{
			return;
		}
		RecoveryState existingState = GetExistingState(__instance);
		if (existingState != null && existingState.Free && !existingState.CancelRequested)
		{
			if (!IsRecoveryStillValid(existingState))
			{
				ClearState(__instance, existingState, "Free recovery expired before input");
			}
			else if (HasMeaningfulCancelInput(movedir, attack, secondaryAttack, block, blockHold, jump, crouch, run, autoRun, dodge))
			{
				existingState.CancelRequested = true;
				ForceLeaveAttackRecovery(__instance, existingState);
				Log("Free cancel requested for '" + SafePlayerName(__instance) + "'" + $" | move={movedir.sqrMagnitude > 0.0001f}" + $" | attack={attack}" + $" | secondary={secondaryAttack}" + $" | block={block | blockHold}" + $" | jump={jump}" + $" | crouch={crouch}" + $" | run={run}" + $" | autoRun={autoRun}" + $" | dodge={dodge}");
			}
		}
	}

	private static void Humanoid_StartAttack_Postfix(Humanoid __instance, bool __result)
	{
		if (!s_isOwner || !__result)
		{
			return;
		}
		Player player = __instance as Player;
		if (!(player == null) && !(Player.m_localPlayer != player))
		{
			RecoveryState existingState = GetExistingState(player);
			if (existingState != null && existingState.Free && existingState.CancelRequested)
			{
				ClearState(player, existingState, "new attack started");
			}
		}
	}

	private static void Player_FixedUpdate_Postfix(Player __instance)
	{
		if (!s_isOwner || __instance == null)
		{
			return;
		}
		Animator componentInChildren = __instance.GetComponentInChildren<Animator>();
		if (componentInChildren != null && componentInChildren.GetComponent<AttackCancelReceiver>() == null)
		{
			componentInChildren.gameObject.AddComponent<AttackCancelReceiver>();
			if (Player.m_localPlayer == __instance)
			{
				Log("Free receiver attached to Animator for '" + SafePlayerName(__instance) + "'.");
			}
		}
		if (!(Player.m_localPlayer != __instance))
		{
			RecoveryState existingState = GetExistingState(__instance);
			if (existingState != null && existingState.Free && !IsRecoveryStillValid(existingState))
			{
				ClearState(__instance, existingState, "Animator left Free recovery");
			}
		}
	}

	private static bool HasMeaningfulCancelInput(Vector3 movedir, bool attack, bool secondaryAttack, bool block, bool blockHold, bool jump, bool crouch, bool run, bool autoRun, bool dodge)
	{
		if (movedir.sqrMagnitude > 0.0001f)
		{
			return true;
		}
		if (attack | secondaryAttack | block | blockHold | jump | crouch | run | autoRun | dodge)
		{
			return true;
		}
		return false;
	}

	private static void ForceLeaveAttackRecovery(Player player, RecoveryState state)
	{
		if (player == null || state == null || state.Animator == null)
		{
			return;
		}
		Animator animator = state.Animator;
		try
		{
			animator.CrossFadeInFixedTime(MovementStateHash, 0.2f, 0, 0f);
		}
		catch (Exception arg)
		{
			LogWarning("Failed to leave attack recovery for" + $" '{SafePlayerName(player)}': {arg}");
		}
	}

	private static bool IsRecoveryStillValid(RecoveryState state)
	{
		if (state == null || !state.Free || state.Animator == null)
		{
			return false;
		}
		Animator animator = state.Animator;
		if (!animator.isActiveAndEnabled)
		{
			return false;
		}
		if (!IsAnimatorPhysicallyInAttack(animator))
		{
			return false;
		}
		AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(0);
		bool flag = animator.IsInTransition(0);
		if (!state.CancelRequested & flag)
		{
			AnimatorStateInfo nextAnimatorStateInfo = animator.GetNextAnimatorStateInfo(0);
			if (nextAnimatorStateInfo.tagHash == AttackTagHash && state.SourceStateHash != 0 && nextAnimatorStateInfo.fullPathHash != state.SourceStateHash)
			{
				return false;
			}
		}
		if (!state.CancelRequested && !flag && state.SourceStateHash != 0 && currentAnimatorStateInfo.fullPathHash != state.SourceStateHash)
		{
			return false;
		}
		if (!state.CancelRequested && state.SourceClipInstanceId != 0 && !flag)
		{
			AnimationClip dominantCurrentClip = GetDominantCurrentClip(animator, 0);
			if (dominantCurrentClip != null && dominantCurrentClip.GetInstanceID() != state.SourceClipInstanceId)
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsAnimatorPhysicallyInAttack(Animator animator)
	{
		if (animator == null || animator.layerCount <= 0)
		{
			return false;
		}
		if (animator.GetCurrentAnimatorStateInfo(0).tagHash == AttackTagHash)
		{
			return true;
		}
		if (!animator.IsInTransition(0))
		{
			return false;
		}
		return animator.GetNextAnimatorStateInfo(0).tagHash == AttackTagHash;
	}

	private static AnimationClip GetDominantCurrentClip(Animator animator, int layer)
	{
		if (animator == null || layer < 0 || layer >= animator.layerCount)
		{
			return null;
		}
		AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(layer);
		if (currentAnimatorClipInfo == null || currentAnimatorClipInfo.Length == 0)
		{
			return null;
		}
		AnimationClip result = null;
		float num = 0f;
		for (int i = 0; i < currentAnimatorClipInfo.Length; i++)
		{
			AnimatorClipInfo animatorClipInfo = currentAnimatorClipInfo[i];
			if (!(animatorClipInfo.clip == null) && !(animatorClipInfo.weight <= num))
			{
				result = animatorClipInfo.clip;
				num = animatorClipInfo.weight;
			}
		}
		return result;
	}

	private static RecoveryState GetState(Player player)
	{
		int instanceID = player.GetInstanceID();
		if (!States.TryGetValue(instanceID, out var value))
		{
			value = new RecoveryState();
			States[instanceID] = value;
		}
		return value;
	}

	private static RecoveryState GetExistingState(Player player)
	{
		if (player == null)
		{
			return null;
		}
		States.TryGetValue(player.GetInstanceID(), out var value);
		return value;
	}

	private static void ClearState(Player player, RecoveryState state, string reason)
	{
		if (state != null && state.Free)
		{
			state.Free = false;
			state.CancelRequested = false;
			state.Animator = null;
			state.SourceStateHash = 0;
			state.SourceClipInstanceId = 0;
			Log("Free closed for '" + SafePlayerName(player) + "' | reason=" + reason);
		}
	}

	private static string SafePlayerName(Player player)
	{
		if (player == null)
		{
			return "NULL";
		}
		try
		{
			return player.GetPlayerName();
		}
		catch
		{
			return player.name;
		}
	}

	private static void Log(string message)
	{
	}

	private static void LogWarning(string message)
	{
	}
}
