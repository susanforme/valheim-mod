using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

public static class EarlyTriggerEffectSystem
{
	public enum TriggerSource
	{
		Main,
		Secondary,
		Shared
	}

	private sealed class EarlyTriggerEffectDef
	{
		public readonly string[] PrefabNames;
		public readonly TriggerSource Source;
		public readonly float AdvanceSeconds;
		public EarlyTriggerEffectDef(TriggerSource source, float advanceSeconds, params string[] prefabNames)
		{
			PrefabNames = prefabNames ?? Array.Empty<string>();
			Source = source;
			AdvanceSeconds = Mathf.Max(0f, advanceSeconds);
		}

		public bool Matches(string prefabName)
		{
			for (int i = 0; i < PrefabNames.Length; i++)
			{
				if (string.Equals(PrefabNames[i], prefabName, StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}
	}

	private sealed class AttackRuntimeState
	{
		public Attack Attack;
		public AnimationClip Clip;
		public TriggerSource AttackSource;
		public float LastNormalizedTime;
		public bool HasNormalizedTime;
		public int ActualTriggerCount;
		public readonly HashSet<int> FiredMain = new HashSet<int>();
		public readonly HashSet<int> FiredSecondary = new HashSet<int>();
		public readonly HashSet<int> FiredShared = new HashSet<int>();
	}

	private sealed class SuppressionState
	{
		public bool RestoreAttackTrigger;
		public bool RestoreSharedTrigger;
		public EffectList OriginalAttackTrigger;
		public EffectList OriginalSharedTrigger;
		public Attack Attack;
		public ItemDrop.ItemData Weapon;
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack", new Type[]
	{
		typeof(Character),
		typeof(bool)
	})]
	private static class Humanoid_StartAttack_EarlyTrigger_Patch
	{
		private static void Postfix(Humanoid __instance, bool secondaryAttack, bool __result)
		{
			if (!__result)
			{
				return;
			}
			Player player = __instance as Player;
			if (player == null || player != Player.m_localPlayer)
			{
				return;
			}
			EnsureReflection();
			if (s_currentAttackRef != null)
			{
				Attack attack = s_currentAttackRef(player);
				if (attack != null)
				{
					s_attackSources[attack] = (secondaryAttack ? TriggerSource.Secondary : TriggerSource.Main);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "FixedUpdate")]
	private static class Player_FixedUpdate_EarlyTrigger_Patch
	{
		private static void Postfix(Player __instance)
		{
			try
			{
				UpdatePlayer(__instance);
			}
			catch (Exception arg)
			{
				LogWarning($"Exception during update: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
	private static class Attack_OnAttackTrigger_EarlyTrigger_Patch
	{
		private static void Prefix(Attack __instance, out SuppressionState __state)
		{
			__state = null;
			try
			{
				__state = PrepareSuppression(__instance);
			}
			catch (Exception arg)
			{
				LogWarning($"Suppression prefix failed: {arg}");
			}
		}

		private static Exception Finalizer(Exception __exception, SuppressionState __state)
		{
			try
			{
				RestoreSuppression(__state);
			}
			catch (Exception arg)
			{
				LogWarning($"Suppression restore failed: {arg}");
			}
			return __exception;
		}
	}

	private const bool DebugLogging = false;
	private const string LogPrefix = "[WG:EarlyTriggerEffect]";
	private static readonly EarlyTriggerEffectDef[] Definitions = new EarlyTriggerEffectDef[4]
	{
		new EarlyTriggerEffectDef(TriggerSource.Shared, 0.18f, "ScytheHeavyBronze_DO", "ScytheHeavyIron_DO", "ScytheHeavyBlackmetal_DO", "ScytheHeavyFlametal_DO"),
		new EarlyTriggerEffectDef(TriggerSource.Shared, 0.1f, "KatanaHeavyBronze_DO", "KatanaHeavySilver_DO", "KatanaHeavyBlackmetal_DO", "KatanaHeavyPetal_DO", "KatanaHeavyFlametal_DO"),
		new EarlyTriggerEffectDef(TriggerSource.Main, 0.55f, "ClawDualBoneDO", "ClawDualIronDO", "ClawDualSilverDO", "ClawDualBlackmetalDO", "ClawDualFlametalDO"),
		new EarlyTriggerEffectDef(TriggerSource.Main, 0.4f, "ClubHeavyBoneDO", "ClubHeavyIronDO", "ClubHeavySilverDO", "ClubHeavyWukongDO", "ClubHeavyFlametalDO")
	};
	private static readonly Dictionary<int, AttackRuntimeState> s_playerStates = new Dictionary<int, AttackRuntimeState>();
	private static readonly Dictionary<Attack, TriggerSource> s_attackSources = new Dictionary<Attack, TriggerSource>();
	private static readonly Dictionary<AnimationClip, AnimationEvent[]> s_triggerEventCache = new Dictionary<AnimationClip, AnimationEvent[]>();
	private static bool s_reflectionInitialized;
	private static AccessTools.FieldRef<Humanoid, Attack> s_currentAttackRef;
	private static AccessTools.FieldRef<Attack, ItemDrop.ItemData> s_weaponRef;
	private static MethodInfo s_getAttackOriginMethod;
	private static MethodInfo s_getMeleeAttackDirMethod;
	private static MethodInfo s_getProjectileSpawnPointMethod;
	private static void EnsureReflection()
	{
		if (s_reflectionInitialized)
		{
			return;
		}
		s_reflectionInitialized = true;
		try
		{
			s_currentAttackRef = AccessTools.FieldRefAccess<Humanoid, Attack>("m_currentAttack");
		}
		catch (Exception arg)
		{
			LogWarning($"Failed to access Humanoid.m_currentAttack: {arg}");
		}
		try
		{
			s_weaponRef = AccessTools.FieldRefAccess<Attack, ItemDrop.ItemData>("m_weapon");
		}
		catch (Exception arg2)
		{
			LogWarning($"Failed to access Attack.m_weapon: {arg2}");
		}
		try
		{
			s_getAttackOriginMethod = AccessTools.Method(typeof(Attack), "GetAttackOrigin");
		}
		catch (Exception arg3)
		{
			LogWarning($"Failed to find Attack.GetAttackOrigin: {arg3}");
		}
		try
		{
			s_getMeleeAttackDirMethod = AccessTools.Method(typeof(Attack), "GetMeleeAttackDir");
		}
		catch (Exception arg4)
		{
			LogWarning($"Failed to find Attack.GetMeleeAttackDir: {arg4}");
		}
		try
		{
			s_getProjectileSpawnPointMethod = AccessTools.Method(typeof(Attack), "GetProjectileSpawnPoint");
		}
		catch (Exception arg5)
		{
			LogWarning($"Failed to find Attack.GetProjectileSpawnPoint: {arg5}");
		}
	}

	private static void UpdatePlayer(Player player)
	{
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		EnsureReflection();
		if (s_currentAttackRef == null)
		{
			return;
		}
		Attack attack = s_currentAttackRef(player);
		if (attack == null || attack.IsDone())
		{
			ClearPlayerState(player);
			return;
		}
		ItemDrop.ItemData attackWeapon = GetAttackWeapon(attack);
		if (attackWeapon?.m_dropPrefab == null)
		{
			ClearPlayerState(player);
			return;
		}
		string prefabName = CleanPrefabName(attackWeapon.m_dropPrefab.name);
		if (!HasAnyDefinition(prefabName))
		{
			ClearPlayerState(player);
		}
		else
		{
			if (!PlayerAnimationSystem.TryGetCurrentAttackAnimation(player, out var clip, out var normalizedTime, out var speed) || clip == null || clip.length <= 0f)
			{
				return;
			}
			AnimationEvent[] triggerEvents = GetTriggerEvents(clip);
			if (triggerEvents == null || triggerEvents.Length == 0)
			{
				return;
			}
			if (speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed))
			{
				speed = 1f;
			}
			normalizedTime = Mathf.Clamp01(normalizedTime);
			AttackRuntimeState orCreateRuntimeState = GetOrCreateRuntimeState(player, attack, clip, normalizedTime, prefabName);
			if (orCreateRuntimeState == null)
			{
				return;
			}
			float currentClipTime = normalizedTime * clip.length;
			for (int i = 0; i < triggerEvents.Length; i++)
			{
				if (i >= orCreateRuntimeState.ActualTriggerCount)
				{
					AnimationEvent animationEvent = triggerEvents[i];
					if (animationEvent != null)
					{
						ProcessSource(player, attack, attackWeapon, prefabName, orCreateRuntimeState, animationEvent, i, currentClipTime, speed, orCreateRuntimeState.AttackSource);
						ProcessSource(player, attack, attackWeapon, prefabName, orCreateRuntimeState, animationEvent, i, currentClipTime, speed, TriggerSource.Shared);
					}
				}
			}
			orCreateRuntimeState.LastNormalizedTime = normalizedTime;
			orCreateRuntimeState.HasNormalizedTime = true;
		}
	}

	private static void ProcessSource(Player player, Attack attack, ItemDrop.ItemData weapon, string prefabName, AttackRuntimeState state, AnimationEvent animationEvent, int eventIndex, float currentClipTime, float speed, TriggerSource source)
	{
		EarlyTriggerEffectDef earlyTriggerEffectDef = FindDefinition(prefabName, source);
		if (earlyTriggerEffectDef == null)
		{
			return;
		}
		HashSet<int> firedSet = GetFiredSet(state, source);
		if (firedSet != null && !firedSet.Contains(eventIndex))
		{
			float num = earlyTriggerEffectDef.AdvanceSeconds * speed;
			float num2 = Mathf.Max(0f, animationEvent.time - num);
			if (!(currentClipTime + 0.0001f < num2) && SpawnEarlyTriggerEffect(player, attack, weapon, source))
			{
				firedSet.Add(eventIndex);
			}
		}
	}

	private static AttackRuntimeState GetOrCreateRuntimeState(Player player, Attack attack, AnimationClip clip, float normalizedTime, string prefabName)
	{
		int instanceID = player.GetInstanceID();
		if (!s_playerStates.TryGetValue(instanceID, out var value) || value == null)
		{
			return CreateRuntimeState(instanceID, attack, clip, normalizedTime, prefabName, "initial");
		}
		if (value.Clip != clip)
		{
			return CreateRuntimeState(instanceID, attack, clip, normalizedTime, prefabName, "clip changed");
		}
		if (value.HasNormalizedTime && normalizedTime + 0.05f < value.LastNormalizedTime)
		{
			return CreateRuntimeState(instanceID, attack, clip, normalizedTime, prefabName, "same clip restarted");
		}
		if (value.Attack != attack)
		{
			TriggerSource attackSource = ResolveAttackSource(attack, GetAttackWeapon(attack));
			value.Attack = attack;
			value.AttackSource = attackSource;
		}
		return value;
	}

	private static AttackRuntimeState CreateRuntimeState(int playerId, Attack attack, AnimationClip clip, float normalizedTime, string prefabName, string reason)
	{
		TriggerSource attackSource = ResolveAttackSource(attack, GetAttackWeapon(attack));
		AttackRuntimeState attackRuntimeState = new AttackRuntimeState
		{
			Attack = attack,
			Clip = clip,
			AttackSource = attackSource,
			ActualTriggerCount = 0,
			LastNormalizedTime = normalizedTime,
			HasNormalizedTime = true
		};
		s_playerStates[playerId] = attackRuntimeState;
		return attackRuntimeState;
	}

	private static void ClearPlayerState(Player player)
	{
		if (!(player == null))
		{
			int instanceID = player.GetInstanceID();
			s_playerStates.Remove(instanceID);
		}
	}

	private static AnimationEvent[] GetTriggerEvents(AnimationClip clip)
	{
		if (clip == null)
		{
			return Array.Empty<AnimationEvent>();
		}
		if (s_triggerEventCache.TryGetValue(clip, out var value))
		{
			return value;
		}
		AnimationEvent[] events = clip.events;
		if (events == null || events.Length == 0)
		{
			AnimationEvent[] array = Array.Empty<AnimationEvent>();
			s_triggerEventCache[clip] = array;
			return array;
		}
		List<AnimationEvent> list = new List<AnimationEvent>();
		foreach (AnimationEvent animationEvent in events)
		{
			if (animationEvent != null && (animationEvent.functionName == "Hit" || animationEvent.functionName == "OnAttackTrigger"))
			{
				list.Add(animationEvent);
			}
		}
		list.Sort((AnimationEvent a, AnimationEvent b) => a.time.CompareTo(b.time));
		AnimationEvent[] array2 = list.ToArray();
		s_triggerEventCache[clip] = array2;
		return array2;
	}

	private static bool HasAnyDefinition(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return false;
		}
		for (int i = 0; i < Definitions.Length; i++)
		{
			EarlyTriggerEffectDef earlyTriggerEffectDef = Definitions[i];
			if (earlyTriggerEffectDef != null && earlyTriggerEffectDef.Matches(prefabName))
			{
				return true;
			}
		}
		return false;
	}

	private static EarlyTriggerEffectDef FindDefinition(string prefabName, TriggerSource source)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return null;
		}
		for (int i = 0; i < Definitions.Length; i++)
		{
			EarlyTriggerEffectDef earlyTriggerEffectDef = Definitions[i];
			if (earlyTriggerEffectDef != null && earlyTriggerEffectDef.Source == source && earlyTriggerEffectDef.Matches(prefabName))
			{
				return earlyTriggerEffectDef;
			}
		}
		return null;
	}

	private static HashSet<int> GetFiredSet(AttackRuntimeState state, TriggerSource source)
	{
		if (state == null)
		{
			return null;
		}
		return source switch
		{
			TriggerSource.Main => state.FiredMain,
			TriggerSource.Secondary => state.FiredSecondary,
			TriggerSource.Shared => state.FiredShared,
			_ => null,
		};
	}

	private static TriggerSource ResolveAttackSource(Attack attack, ItemDrop.ItemData weapon)
	{
		if (attack == null)
		{
			return TriggerSource.Main;
		}
		if (s_attackSources.TryGetValue(attack, out var value))
		{
			return value;
		}
		if (weapon?.m_shared != null)
		{
			try
			{
				string attackAnimation = attack.m_attackAnimation;
				string text = weapon.m_shared.m_secondaryAttack?.m_attackAnimation;
				string text2 = weapon.m_shared.m_attack?.m_attackAnimation;
				if (!string.IsNullOrEmpty(text) && attackAnimation == text && attackAnimation != text2)
				{
					return TriggerSource.Secondary;
				}
			}
			catch
			{
			}
		}
		return TriggerSource.Main;
	}

	private static bool SpawnEarlyTriggerEffect(Player player, Attack attack, ItemDrop.ItemData weapon, TriggerSource source)
	{
		if (player == null || attack == null || weapon?.m_shared == null)
		{
			return false;
		}
		EffectList triggerEffect;
		switch (source)
		{
		case TriggerSource.Main:
		case TriggerSource.Secondary:
			triggerEffect = attack.m_triggerEffect;
			break;
		case TriggerSource.Shared:
			triggerEffect = weapon.m_shared.m_triggerEffect;
			break;
		default:
			return false;
		}
		if (triggerEffect == null)
		{
			return false;
		}
		try
		{
			GetTriggerTransform(player, attack, out var position, out var rotation, out var parent);
			triggerEffect.Create(position, rotation, parent, 1f, -1, player.GetZDOID());
			return true;
		}
		catch (Exception arg)
		{
			LogWarning($"Failed to spawn early trigger effect: {arg}");
			return false;
		}
	}

	private static void GetTriggerTransform(Player player, Attack attack, out Vector3 position, out Quaternion rotation, out Transform parent)
	{
		position = player.transform.position;
		rotation = player.transform.rotation;
		parent = null;
		switch (attack.m_attackType.ToString())
		{
		case "Projectile":
		{
			if (TryGetProjectileSpawnPoint(attack, out var spawnPoint, out var aimDir))
			{
				position = spawnPoint;
				if (aimDir.sqrMagnitude > 0.0001f)
				{
					rotation = Quaternion.LookRotation(aimDir);
				}
				break;
			}
			Transform attackOrigin3 = GetAttackOrigin(attack);
			if (attackOrigin3 != null)
			{
				position = attackOrigin3.position;
				parent = attackOrigin3;
			}
			break;
		}
		case "Horizontal":
		case "Vertical":
		{
			if (TryGetMeleeAttackDir(attack, out var originJoint, out var attackDir))
			{
				if (originJoint != null)
				{
					position = originJoint.position;
					parent = originJoint;
				}
				if (attackDir.sqrMagnitude > 0.0001f)
				{
					rotation = Quaternion.LookRotation(attackDir, Vector3.up);
				}
			}
			else
			{
				Transform attackOrigin2 = GetAttackOrigin(attack);
				if (attackOrigin2 != null)
				{
					position = attackOrigin2.position;
					parent = attackOrigin2;
				}
			}
			break;
		}
		case "Area":
		{
			Transform attackOrigin4 = GetAttackOrigin(attack);
			Transform transform = player.transform;
			if (attackOrigin4 != null)
			{
				parent = attackOrigin4;
				position = attackOrigin4.position + Vector3.up * attack.m_attackHeight + transform.forward * attack.m_attackRange + transform.right * attack.m_attackOffset;
			}
			rotation = transform.rotation;
			break;
		}
		default:
		{
			Transform attackOrigin = GetAttackOrigin(attack);
			if (attackOrigin != null)
			{
				position = attackOrigin.position;
				parent = attackOrigin;
			}
			rotation = player.transform.rotation;
			break;
		}
		}
	}

	private static Transform GetAttackOrigin(Attack attack)
	{
		if (attack == null || s_getAttackOriginMethod == null)
		{
			return null;
		}
		try
		{
			return s_getAttackOriginMethod.Invoke(attack, null) as Transform;
		}
		catch (Exception ex)
		{
			LogWarning("GetAttackOrigin invocation failed: " + ex.Message);
			return null;
		}
	}

	private static bool TryGetMeleeAttackDir(Attack attack, out Transform originJoint, out Vector3 attackDir)
	{
		originJoint = null;
		attackDir = Vector3.forward;
		if (attack == null || s_getMeleeAttackDirMethod == null)
		{
			return false;
		}
		try
		{
			object[] array = new object[2]
			{
				null,
				Vector3.forward
			};
			s_getMeleeAttackDirMethod.Invoke(attack, array);
			originJoint = array[0] as Transform;
			if (array[1] is Vector3 vector)
			{
				attackDir = vector;
			}
			return true;
		}
		catch (Exception ex)
		{
			LogWarning("GetMeleeAttackDir invocation failed: " + ex.Message);
			return false;
		}
	}

	private static bool TryGetProjectileSpawnPoint(Attack attack, out Vector3 spawnPoint, out Vector3 aimDir)
	{
		spawnPoint = Vector3.zero;
		aimDir = Vector3.forward;
		if (attack == null || s_getProjectileSpawnPointMethod == null)
		{
			return false;
		}
		try
		{
			object[] array = new object[2]
			{
				Vector3.zero,
				Vector3.forward
			};
			s_getProjectileSpawnPointMethod.Invoke(attack, array);
			if (array[0] is Vector3 vector)
			{
				spawnPoint = vector;
			}
			if (array[1] is Vector3 vector2)
			{
				aimDir = vector2;
			}
			return true;
		}
		catch (Exception ex)
		{
			LogWarning("GetProjectileSpawnPoint invocation failed: " + ex.Message);
			return false;
		}
	}

	private static SuppressionState PrepareSuppression(Attack attack)
	{
		if (attack == null)
		{
			return null;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return null;
		}
		int instanceID = localPlayer.GetInstanceID();
		if (!s_playerStates.TryGetValue(instanceID, out var value) || value == null)
		{
			return null;
		}
		EnsureReflection();
		if (s_currentAttackRef == null)
		{
			return null;
		}
		if (s_currentAttackRef(localPlayer) != attack)
		{
			return null;
		}
		value.Attack = attack;
		int actualTriggerCount = value.ActualTriggerCount;
		SuppressionState suppressionState = new SuppressionState
		{
			Attack = attack,
			Weapon = GetAttackWeapon(attack)
		};
		if (value.AttackSource == TriggerSource.Main && value.FiredMain.Contains(actualTriggerCount))
		{
			suppressionState.OriginalAttackTrigger = attack.m_triggerEffect;
			attack.m_triggerEffect = new EffectList();
			suppressionState.RestoreAttackTrigger = true;
		}
		if (value.AttackSource == TriggerSource.Secondary && value.FiredSecondary.Contains(actualTriggerCount))
		{
			suppressionState.OriginalAttackTrigger = attack.m_triggerEffect;
			attack.m_triggerEffect = new EffectList();
			suppressionState.RestoreAttackTrigger = true;
		}
		if (value.FiredShared.Contains(actualTriggerCount) && suppressionState.Weapon?.m_shared != null)
		{
			suppressionState.OriginalSharedTrigger = suppressionState.Weapon.m_shared.m_triggerEffect;
			suppressionState.Weapon.m_shared.m_triggerEffect = new EffectList();
			suppressionState.RestoreSharedTrigger = true;
		}
		value.ActualTriggerCount++;
		return suppressionState;
	}

	private static void RestoreSuppression(SuppressionState state)
	{
		if (state != null)
		{
			if (state.RestoreAttackTrigger && state.Attack != null)
			{
				state.Attack.m_triggerEffect = state.OriginalAttackTrigger;
			}
			if (state.RestoreSharedTrigger && state.Weapon?.m_shared != null)
			{
				state.Weapon.m_shared.m_triggerEffect = state.OriginalSharedTrigger;
			}
		}
	}

	private static ItemDrop.ItemData GetAttackWeapon(Attack attack)
	{
		if (attack == null)
		{
			return null;
		}
		EnsureReflection();
		if (s_weaponRef == null)
		{
			return null;
		}
		try
		{
			return s_weaponRef(attack);
		}
		catch (Exception ex)
		{
			LogWarning("Failed to read Attack.m_weapon: " + ex.Message);
			return null;
		}
	}

	private static string CleanPrefabName(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return "";
		}
		return prefabName.Replace("(Clone)", "").Trim();
	}

	private static void Log(string message)
	{
	}

	private static void LogWarning(string message)
	{
	}
}
