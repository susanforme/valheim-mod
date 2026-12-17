using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using ValheimCommon.Performance;

namespace Hunter_Legacy;

public static class PlayerAnimationSystem
{
	private sealed class RotateTowardsLookDef
	{
		public bool Enabled;
		public float StartNormalizedTime;
		public float EndNormalizedTime = 0.95f;
		public float RotationSpeed = 720f;
	}

	private sealed class HorizontalRootMotionDef
	{
		public bool Enabled;
		public float StartNormalizedTime;
		public float EndNormalizedTime = 1f;
		public float Distance;
		public bool UseLookDirection = true;
		public float LastNormalizedTime = -1f;
	}

	private sealed class VerticalRootMotionDef
	{
		public bool Enabled;
		public float StartNormalizedTime;
		public float PeakStartNormalizedTime = 0.5f;
		public float PeakEndNormalizedTime = 0.5f;
		public float EndNormalizedTime = 1f;
		public float Height;
		public float LastHeight = float.NaN;
	}

	private sealed class MovementOverrideDef
	{
		public string VanillaClipName;
		public string CustomClipName;
		public AnimationClip CustomClip;
		public float Speed = 1f;
	}

	private sealed class StateOverrideDef
	{
		public string VanillaClipName;
		public string CustomClipName;
		public AnimationClip CustomClip;
		public float Speed = 1f;
	}

	private sealed class ClipOverrideDef
	{
		public string VanillaClipName;
		public string CustomClipName;
		public AnimationClip CustomClip;
		public float Speed = 1f;
		public float DamageMultiplier = 1f;
		public float AnimationRotationOffsetX;
		public float AnimationRotationOffsetZ;
		public RotateTowardsLookDef RotateTowardsLook = new RotateTowardsLookDef();
		public HorizontalRootMotionDef HorizontalRootMotion = new HorizontalRootMotionDef();
		public VerticalRootMotionDef VerticalRootMotion = new VerticalRootMotionDef();
		public ClipOverrideDef SetDamageMultiplier(float damageMultiplier)
		{
			DamageMultiplier = Mathf.Max(0f, damageMultiplier);
			return this;
		}

		public ClipOverrideDef SetRotateTowardsLook(float startNormalizedTime = 0f, float endNormalizedTime = 0.95f, float rotationSpeed = 720f)
		{
			RotateTowardsLook.Enabled = true;
			RotateTowardsLook.StartNormalizedTime = Mathf.Clamp01(startNormalizedTime);
			RotateTowardsLook.EndNormalizedTime = Mathf.Clamp01(endNormalizedTime);
			RotateTowardsLook.RotationSpeed = Mathf.Max(0f, rotationSpeed);
			if (RotateTowardsLook.EndNormalizedTime < RotateTowardsLook.StartNormalizedTime)
			{
				float startNormalizedTime2 = RotateTowardsLook.StartNormalizedTime;
				RotateTowardsLook.StartNormalizedTime = RotateTowardsLook.EndNormalizedTime;
				RotateTowardsLook.EndNormalizedTime = startNormalizedTime2;
			}
			return this;
		}

		public ClipOverrideDef SetHorizontalRootMotion(float distance, float startNormalizedTime, float endNormalizedTime, bool useLookDirection = true)
		{
			HorizontalRootMotion.Enabled = true;
			HorizontalRootMotion.Distance = distance;
			HorizontalRootMotion.StartNormalizedTime = Mathf.Clamp01(startNormalizedTime);
			HorizontalRootMotion.EndNormalizedTime = Mathf.Clamp01(endNormalizedTime);
			HorizontalRootMotion.UseLookDirection = useLookDirection;
			HorizontalRootMotion.LastNormalizedTime = -1f;
			if (HorizontalRootMotion.EndNormalizedTime < HorizontalRootMotion.StartNormalizedTime)
			{
				float startNormalizedTime2 = HorizontalRootMotion.StartNormalizedTime;
				HorizontalRootMotion.StartNormalizedTime = HorizontalRootMotion.EndNormalizedTime;
				HorizontalRootMotion.EndNormalizedTime = startNormalizedTime2;
			}
			return this;
		}

		public ClipOverrideDef SetVerticalRootMotion(float height, float startNormalizedTime, float peakStartNormalizedTime, float peakEndNormalizedTime, float endNormalizedTime)
		{
			VerticalRootMotion.Enabled = true;
			VerticalRootMotion.StartNormalizedTime = Mathf.Clamp01(startNormalizedTime);
			VerticalRootMotion.PeakStartNormalizedTime = Mathf.Clamp01(peakStartNormalizedTime);
			VerticalRootMotion.PeakEndNormalizedTime = Mathf.Clamp01(peakEndNormalizedTime);
			VerticalRootMotion.EndNormalizedTime = Mathf.Clamp01(endNormalizedTime);
			VerticalRootMotion.Height = Mathf.Max(0f, height);
			VerticalRootMotion.LastHeight = float.NaN;
			if (VerticalRootMotion.PeakStartNormalizedTime < VerticalRootMotion.StartNormalizedTime)
			{
				VerticalRootMotion.PeakStartNormalizedTime = VerticalRootMotion.StartNormalizedTime;
			}
			if (VerticalRootMotion.PeakEndNormalizedTime < VerticalRootMotion.PeakStartNormalizedTime)
			{
				VerticalRootMotion.PeakEndNormalizedTime = VerticalRootMotion.PeakStartNormalizedTime;
			}
			if (VerticalRootMotion.EndNormalizedTime < VerticalRootMotion.PeakEndNormalizedTime)
			{
				VerticalRootMotion.EndNormalizedTime = VerticalRootMotion.PeakEndNormalizedTime;
			}
			return this;
		}

		public ClipOverrideDef SetAnimationRotationOffset(float x = 0f, float z = 0f)
		{
			AnimationRotationOffsetX = x;
			AnimationRotationOffsetZ = z;
			return this;
		}

		public void ResetRuntimeState()
		{
			HorizontalRootMotion.LastNormalizedTime = -1f;
			VerticalRootMotion.LastHeight = float.NaN;
		}
	}

	private sealed class WeaponAnimationProfile
	{
		public string WeaponPrefabName;
		public string[] WeaponPrefabNames = Array.Empty<string>();
		public readonly List<ClipOverrideDef> Overrides = new List<ClipOverrideDef>();
		public readonly List<MovementOverrideDef> MovementOverrides = new List<MovementOverrideDef>();
		public readonly List<StateOverrideDef> StateOverrides = new List<StateOverrideDef>();
	}

	private sealed class PlayerAnimatorState
	{
		public Animator Animator;
		public RuntimeAnimatorController UpstreamController;
		public AnimatorOverrideController OverrideController;
		public string CurrentResolvedProfilePrefab = "";
		public string CurrentProfileKey = "";
		public string CurrentBaseProfilePrefab = "";
		public string CurrentExternalProfilePrefab = "";
		public string CurrentOffhandStateProfilePrefab = "";
		public WeaponAnimationProfile CurrentEffectiveProfile;
		public ClipOverrideDef CurrentActiveDef;
		public ClipOverrideDef PreviousActiveDef;
		public float CurrentActiveNormalizedTime;
		public StateOverrideDef CurrentActiveStateDef;
		public MovementOverrideDef CurrentActiveMovementDef;
		public bool OwnsAnimatorSpeed;
		public float SpeedBeforeCustom = 1f;
		public float CurrentOwnedSpeed = 1f;
		public int LastAnimationRotationOffsetFrame = -1;
		public RuntimeAnimatorController LastObservedController;
		public bool HasObservedController;
		public Attack LastLoggedPrematureRestartAttack;
	}

	private static class DualWieldCompatibility
	{
		private const string HarmonyId = "Dreanegade.PlayerAnimationSystem.DualWieldCompatibility";
		private const string DualWieldTypeName = "DualWield.DualWield";
		private const string ControllersFieldName = "CustomRuntimeControllers";
		private static bool s_patchAttempted;
		private static bool s_patched;
		private static FieldInfo s_controllersField;
		public static void EnsurePatched()
		{
			if (!IsSystemOwner() || s_patched)
			{
				return;
			}
			Type type = Type.GetType("DualWield.DualWield", throwOnError: false);
			if (type == null)
			{
				Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
				for (int i = 0; i < assemblies.Length; i++)
				{
					type = assemblies[i].GetType("DualWield.DualWield", throwOnError: false);
					if (type != null)
					{
						break;
					}
				}
			}
			if (type == null)
			{
				if (!s_patchAttempted)
				{
					Log("DualWield compatibility not installed yet: DualWield type not found.");
				}
				s_patchAttempted = true;
				return;
			}
			MethodInfo methodInfo = AccessTools.Method(type, "FastReplaceRAC", new Type[2]
			{
				typeof(Player),
				typeof(RuntimeAnimatorController)
			});
			MethodInfo methodInfo2 = AccessTools.Method(typeof(DualWieldCompatibility), "BeforeDualWieldFastReplaceRAC");
			s_controllersField = AccessTools.Field(type, "CustomRuntimeControllers");
			if (methodInfo == null || methodInfo2 == null || s_controllersField == null)
			{
				LogWarning("DualWield compatibility not installed: FastReplaceRAC or CustomRuntimeControllers not found.");
				s_patchAttempted = true;
				return;
			}
			try
			{
				new Harmony("Dreanegade.PlayerAnimationSystem.DualWieldCompatibility").Patch(methodInfo, new HarmonyMethod(methodInfo2));
				s_patched = true;
				s_patchAttempted = true;
				Log("DualWield compatibility installed on FastReplaceRAC.");
			}
			catch (Exception arg)
			{
				s_patchAttempted = true;
				LogWarning($"DualWield compatibility patch failed: {arg}");
			}
		}

		private static bool BeforeDualWieldFastReplaceRAC(Player player, RuntimeAnimatorController replace)
		{
			if (!IsSystemOwner() || player == null || replace == null)
			{
				return true;
			}
			RuntimeAnimatorController dualWieldOriginalController = GetDualWieldOriginalController();
			if (dualWieldOriginalController == null || (object)replace != dualWieldOriginalController)
			{
				return true;
			}
			SyncSharedProfilesIntoLocalRegistry();
			string text = ResolveProfilePrefabName(player);
			if (string.IsNullOrEmpty(text) || !s_profiles.ContainsKey(text))
			{
				return true;
			}
			return false;
		}

		private static RuntimeAnimatorController GetDualWieldOriginalController()
		{
			if (s_controllersField == null)
			{
				return null;
			}
			try
			{
				if (!(s_controllersField.GetValue(null) is IDictionary<string, RuntimeAnimatorController> dictionary))
				{
					return null;
				}
				RuntimeAnimatorController value;
				return dictionary.TryGetValue("Original", out value) ? value : null;
			}
			catch (Exception)
			{
				return null;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack", new Type[]
	{
		typeof(Character),
		typeof(bool)
	})]
	private static class Humanoid_StartAttack_PlayerAnimationSystem_ChainGuard_Patch
	{
		private static bool Prefix(Humanoid __instance, bool secondaryAttack, ref bool __result)
		{
			if (!IsSystemOwner())
			{
				return true;
			}
			Player player = __instance as Player;
			if (player == null)
			{
				return true;
			}
			if (!ShouldBlockPrematureAttackRestart(player, secondaryAttack))
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Player), "Start")]
	private static class Player_Start_DualWieldCompatibility_Patch
	{
		private static void Postfix()
		{
			if (IsSystemOwner())
			{
				DualWieldCompatibility.EnsurePatched();
			}
		}
	}

	[HarmonyPatch(typeof(ZSyncAnimation), "Awake")]
	private static class ZSyncAnimation_Awake_PAS_Network_Patch
	{
		private static void Postfix(ZSyncAnimation __instance)
		{
			if (!IsSystemOwner() || __instance == null)
			{
				return;
			}
			Player player = __instance.GetComponentInParent<Player>();
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (player == null || component == null)
			{
				return;
			}
			component.Register("DO_PAS_OffhandTrigger_v1", (long sender, string profile, string trigger) =>
			{
				if (!string.IsNullOrEmpty(trigger))
				{
					if (player != Player.m_localPlayer && !string.IsNullOrEmpty(profile))
					{
						SyncSharedProfilesIntoLocalRegistry();
						string key = CleanPrefabName(profile);
						if (s_profiles.ContainsKey(key))
						{
							s_networkTriggerProfiles[player.GetInstanceID()] = new KeyValuePair<string, float>(key, Time.time + 1.5f);
							UpdatePlayer(player);
						}
					}
					Animator componentInChildren = __instance.GetComponentInChildren<Animator>();
					if (componentInChildren != null)
					{
						componentInChildren.SetTrigger(trigger);
					}
				}
			});
		}
	}

	[HarmonyPatch(typeof(ZSyncAnimation), "SetTrigger")]
	private static class ZSyncAnimation_SetTrigger_PAS_Network_Patch
	{
		private static bool Prefix(ZSyncAnimation __instance, string name)
		{
			if (!IsSystemOwner() || __instance == null || string.IsNullOrEmpty(name))
			{
				return true;
			}
			Player componentInParent = __instance.GetComponentInParent<Player>();
			if (componentInParent == null || componentInParent != Player.m_localPlayer)
			{
				return true;
			}
			SyncSharedProfilesIntoLocalRegistry();
			string externalProfileFromProviders = GetExternalProfileFromProviders(componentInParent);
			if (string.IsNullOrEmpty(externalProfileFromProviders))
			{
				return true;
			}
			ZNetView component = __instance.GetComponent<ZNetView>();
			if (component == null || !component.IsValid() || !component.IsOwner())
			{
				return true;
			}
			component.InvokeRPC(ZNetView.Everybody, "DO_PAS_OffhandTrigger_v1", externalProfileFromProviders, name);
			return false;
		}
	}

	[HarmonyPatch(typeof(ZSyncAnimation), "RPC_SetTrigger")]
	private static class ZSyncAnimation_RPC_SetTrigger_PAS_Patch
	{
		private static void Prefix(ZSyncAnimation __instance)
		{
			if (IsSystemOwner() && !(__instance == null))
			{
				Player componentInParent = __instance.GetComponentInParent<Player>();
				if (componentInParent != null && componentInParent != Player.m_localPlayer)
				{
					UpdatePlayer(componentInParent);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "FixedUpdate")]
	private static class Player_FixedUpdate_PlayerAnimationSystem_Patch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_UpdatePlayerAnimation(Player __instance)
		{
			UpdatePlayer(__instance);
		}
	}

	[HarmonyPatch(typeof(Character), "FreezeFrame")]
	private static class Character_FreezeFrame_PlayerAnimationSystem_Patch
	{
		private static void Prefix(Character __instance, ref float duration)
		{
			if (!IsSystemOwner())
			{
				return;
			}
			try
			{
				Player player = __instance as Player;
				if (player == null || !IsUsingActiveCustomClip(player) || Mathf.Abs(duration - 0.15f) > 0.01f)
				{
					return;
				}
				float currentAnimationSpeedForPlayer = GetCurrentAnimationSpeedForPlayer(player);
				if (!(currentAnimationSpeedForPlayer <= 1.001f))
				{
					float num = duration / currentAnimationSpeedForPlayer;
					if (num < 0.03f)
					{
						num = 0.03f;
					}
					duration = num;
				}
			}
			catch (Exception arg)
			{
				LogWarning($"Exception in FreezeFrame patch: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(CharacterAnimEvent), "OnAnimatorIK")]
	private static class CharacterAnimEvent_OnAnimatorIK_PlayerAnimationSystem_Patch
	{
		[HarmonyPrefix]
		private static void Hunter_Legacy_OnAnimatorIKAnimation(CharacterAnimEvent __instance)
		{
			if (!IsSystemOwner())
			{
				return;
			}
			try
			{
				if (__instance == null)
				{
					return;
				}
				Player componentInParent = CharacterVisuals.ResolveEventPlayer(__instance);
				if (!(componentInParent == null))
				{
					PlayerAnimatorState stateForPlayer = GetStateForPlayer(componentInParent);
					if (stateForPlayer != null && !(stateForPlayer.Animator == null))
					{
						ApplyAnimationRotationOffset(componentInParent, stateForPlayer);
					}
				}
			}
			catch (Exception arg)
			{
				LogWarning($"Exception in OnAnimatorIK rotation offset patch: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(CharacterAnimEvent), "UpdateFreezeFrame")]
	private static class CharacterAnimEvent_UpdateFreezeFrame_PlayerAnimationSystem_Patch
	{
		[HarmonyPostfix]
		private static void Hunter_Legacy_UpdateFreezeFrameAnimation(CharacterAnimEvent __instance, float dt)
		{
			if (!IsSystemOwner())
			{
				return;
			}
			try
			{
				if (__instance == null)
				{
					return;
				}
				Player componentInParent = CharacterVisuals.ResolveEventPlayer(__instance);
				if (!(componentInParent == null))
				{
					PlayerAnimatorState stateForPlayer = GetStateForPlayer(componentInParent);
					if (stateForPlayer != null && !(stateForPlayer.Animator == null))
					{
						UpdateActiveCustomClipState(componentInParent, stateForPlayer);
						UpdateAnimationSpeed(componentInParent, stateForPlayer);
					}
				}
			}
			catch (Exception arg)
			{
				LogWarning($"Exception in UpdateFreezeFrame patch: {arg}");
			}
		}
	}

	[HarmonyPatch(typeof(SEMan), "ModifyAttack")]
	private static class SEMan_ModifyAttack_PlayerAnimationSystem_DamagePatch
	{
		private static void Postfix(SEMan __instance, Skills.SkillType skill, ref HitData hitData)
		{
			if (!IsSystemOwner())
			{
				return;
			}
			try
			{
				if (hitData == null)
				{
					return;
				}
				Player player = hitData.GetAttacker() as Player;
				if (player == null || player != Player.m_localPlayer)
				{
					return;
				}
				PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
				if (stateForPlayer == null || stateForPlayer.Animator == null)
				{
					return;
				}
				UpdateActiveCustomClipState(player, stateForPlayer);
				ClipOverrideDef currentActiveDef = stateForPlayer.CurrentActiveDef;
				if (currentActiveDef != null)
				{
					float num = Mathf.Max(0f, currentActiveDef.DamageMultiplier);
					if (!(Mathf.Abs(num - 1f) < 0.001f))
					{
						hitData.m_damage.Modify(num);
						hitData.m_pushForce *= num;
					}
				}
			}
			catch (Exception arg)
			{
				LogWarning($"Exception in ModifyAttack damage patch: {arg}");
			}
		}
	}

	private static Func<Player, string> s_localExternalAnimationProfile;
	private const bool DebugLogging = false;
	private const bool RuntimeEventLogging = false;
	private const string LocalSystemId = "Hunter_Legacy";
	private const string SystemPrefix = "HL";
	private const string LogPrefix = "[HL:PlayerAnimationSystem]";
	private const string OverrideControllerName = "HL_PlayerAnimationSystem_OverrideController";
	private const string SharedOwnerKey = "DO_PlayerAnimationSystem_Owner";
	private const string NetworkOffhandProfileKey = "DO_PAS_OffhandProfile_v1";
	private const string NetworkOffhandTriggerRpc = "DO_PAS_OffhandTrigger_v1";
	private const float NetworkTriggerProfileHoldSeconds = 1.5f;
	private static readonly Dictionary<int, KeyValuePair<string, float>> s_networkTriggerProfiles = new Dictionary<int, KeyValuePair<string, float>>();
	private const string SharedProfileRegistryKey = "DO_PlayerAnimationSystem_Profiles";
	private const string SharedExternalProviderRegistryKey = "DO_PlayerAnimationSystem_ExternalProviders";
	private const string SharedForceRefreshApiKey = "DO_PlayerAnimationSystem_ForceRefresh";
	private const string SharedExpectedTriggerCountApiKey = "DO_PlayerAnimationSystem_ExpectedTriggerCount";
	private const string SharedCurrentAttackAnimationApiKey = "DO_PlayerAnimationSystem_CurrentAttackAnimation";
	private const string AttackChain_1 = "DualAxes Attack 1";
	private const string AttackChain_2 = "DualAxes Attack 2 2";
	private const string AttackChain_3 = "DualAxes Attack 3 2";
	private const string AttackChain_4 = "DualAxes Attack 4";
	private const string AttackSecondary = "Sword-Attack-R4";
	private const string CrossbowFire = "Fire Crossbow";
	private const string CrossbowReload = "Reload Crossbow";
	private const string CrossbowReloadDone = "Reload done";
	private const string Idle = "IdleTweaked";
	private const string Walk = "Walk New";
	private const string Jog = "Jog New";
	private const string JogFast = "Jog New Fast";
	private const string Run = "Run New";
	private const string Jump = "JumpTweaked";
	private const string JumpLoop = "Jump Loop";
	private const string Block = "fight idle";
	private const string OneHandedWalk = "Walk New Sword Right";
	private const string OneHandedJog = "Jog New Sword Right";
	private const string OneHandedJogFast = "Jog New Sword Right Fast";
	private const string OneHandedRun = "Run New Sword Right";
	private const string BlockOneHanded = "Block Idle";
	private const string BowFire = "Bow Aim Recoil";
	private const string BowAimIdle = "Bow Aim Idle 01";
	private const string BowAimWalkForward = "Bow Aim Walk Forward";
	private const string BowAimWalkLeft = "Bow Aim Walk Left";
	private const string BowAimWalkRight = "Bow Aim Walk Right";
	private const string BowAimWalkBack = "Bow Aim Walk Back";
	private const float HitFreezeDefault = 0.15f;
	private const float HitFreezeEpsilon = 0.01f;
	private const float HitFreezeMin = 0.03f;
	private static readonly Dictionary<string, WeaponAnimationProfile> s_profiles = new Dictionary<string, WeaponAnimationProfile>();
	private static readonly Dictionary<int, PlayerAnimatorState> s_playerStates = new Dictionary<int, PlayerAnimatorState>();
	private static readonly HashSet<string> s_importedSharedProfileIds = new HashSet<string>();
	private static bool s_initialized;
	private static int s_localProfileRegistrationIndex;
	private static AccessTools.FieldRef<Character, Rigidbody> s_bodyRef;
	private static AccessTools.FieldRef<Humanoid, Attack> s_currentAttackRef;
	private static bool s_reflectionInitialized;
	private const bool ControllerDiagnosticLogs = false;
	public static Func<Player, string> ResolveExternalAnimationProfile
	{
		get
		{
			return s_localExternalAnimationProfile;
		}
		set
		{
			s_localExternalAnimationProfile = value;
			RegisterExternalProfileProvider(value);
		}
	}

	private static Dictionary<string, Dictionary<string, object>> GetSharedProfileRegistry()
	{
		if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_Profiles") is Dictionary<string, Dictionary<string, object>> result)
		{
			return result;
		}
		Dictionary<string, Dictionary<string, object>> dictionary = new Dictionary<string, Dictionary<string, object>>();
		AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_Profiles", dictionary);
		return dictionary;
	}

	private static List<Func<Player, string>> GetSharedExternalProviderRegistry()
	{
		if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_ExternalProviders") is List<Func<Player, string>> result)
		{
			return result;
		}
		List<Func<Player, string>> list = new List<Func<Player, string>>();
		AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_ExternalProviders", list);
		return list;
	}

	private static void RegisterExternalProfileProvider(Func<Player, string> provider)
	{
		if (provider != null)
		{
			List<Func<Player, string>> sharedExternalProviderRegistry = GetSharedExternalProviderRegistry();
			if (!sharedExternalProviderRegistry.Contains(provider))
			{
				sharedExternalProviderRegistry.Add(provider);
			}
		}
	}

	private static void TryClaimSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_Owner") is string text && !string.IsNullOrWhiteSpace(text))
		{
			Log("PlayerAnimationSystem owner already exists: " + text + ". Local system is follower: Hunter_Legacy");
			return;
		}
		AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_Owner", "Hunter_Legacy");
		Log("PlayerAnimationSystem owner claimed by: Hunter_Legacy");
	}

	private static bool IsSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_Owner") is string text)
		{
			return text == "Hunter_Legacy";
		}
		return false;
	}

	private static void RegisterOwnerApi()
	{
		if (IsSystemOwner())
		{
			AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_ForceRefresh", new Action<Player>(ForceRefreshPlayer));
			AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_ExpectedTriggerCount", new Func<Player, int>(GetExpectedAttackTriggerCount));
			AppDomain.CurrentDomain.SetData("DO_PlayerAnimationSystem_CurrentAttackAnimation", new Func<Player, Dictionary<string, object>>(GetCurrentAttackAnimationInfoOwner));
		}
	}

	private static void InitializeSharedSystemInfrastructure()
	{
		RegisterExternalProfileProvider(s_localExternalAnimationProfile);
		TryClaimSystemOwner();
		if (IsSystemOwner())
		{
			RegisterOwnerApi();
			Log("Shared PlayerAnimationSystem runtime active. Owner=Hunter_Legacy");
		}
		else
		{
			object data = AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_Owner");
			Log(string.Format("Shared PlayerAnimationSystem follower active. Local={0}, Owner={1}", "Hunter_Legacy", data));
		}
	}

	private static Dictionary<string, object> CreateSharedProfileSnapshot(WeaponAnimationProfile profile, List<string> prefabNames)
	{
		Dictionary<string, object> dictionary = new Dictionary<string, object>
		{
			["weaponPrefabName"] = profile.WeaponPrefabName ?? "",
			["weaponPrefabNames"] = prefabNames.ToArray()
		};
		List<Dictionary<string, object>> list = new List<Dictionary<string, object>>();
		foreach (ClipOverrideDef @override in profile.Overrides)
		{
			if (@override != null)
			{
				list.Add(new Dictionary<string, object>
				{
					["vanillaClipName"] = @override.VanillaClipName ?? "",
					["customClipName"] = @override.CustomClipName ?? "",
					["customClip"] = @override.CustomClip,
					["speed"] = @override.Speed,
					["damageMultiplier"] = @override.DamageMultiplier,
					["rotationOffsetX"] = @override.AnimationRotationOffsetX,
					["rotationOffsetZ"] = @override.AnimationRotationOffsetZ,
					["rotateEnabled"] = @override.RotateTowardsLook.Enabled,
					["rotateStart"] = @override.RotateTowardsLook.StartNormalizedTime,
					["rotateEnd"] = @override.RotateTowardsLook.EndNormalizedTime,
					["rotateSpeed"] = @override.RotateTowardsLook.RotationSpeed,
					["horizontalEnabled"] = @override.HorizontalRootMotion.Enabled,
					["horizontalStart"] = @override.HorizontalRootMotion.StartNormalizedTime,
					["horizontalEnd"] = @override.HorizontalRootMotion.EndNormalizedTime,
					["horizontalDistance"] = @override.HorizontalRootMotion.Distance,
					["horizontalUseLook"] = @override.HorizontalRootMotion.UseLookDirection,
					["verticalEnabled"] = @override.VerticalRootMotion.Enabled,
					["verticalStart"] = @override.VerticalRootMotion.StartNormalizedTime,
					["verticalPeakStart"] = @override.VerticalRootMotion.PeakStartNormalizedTime,
					["verticalPeakEnd"] = @override.VerticalRootMotion.PeakEndNormalizedTime,
					["verticalEnd"] = @override.VerticalRootMotion.EndNormalizedTime,
					["verticalHeight"] = @override.VerticalRootMotion.Height
				});
			}
		}
		List<Dictionary<string, object>> list2 = new List<Dictionary<string, object>>();
		foreach (MovementOverrideDef movementOverride in profile.MovementOverrides)
		{
			if (movementOverride != null)
			{
				list2.Add(new Dictionary<string, object>
				{
					["vanillaClipName"] = movementOverride.VanillaClipName ?? "",
					["customClipName"] = movementOverride.CustomClipName ?? "",
					["customClip"] = movementOverride.CustomClip,
					["speed"] = movementOverride.Speed
				});
			}
		}
		List<Dictionary<string, object>> list3 = new List<Dictionary<string, object>>();
		foreach (StateOverrideDef stateOverride in profile.StateOverrides)
		{
			if (stateOverride != null)
			{
				list3.Add(new Dictionary<string, object>
				{
					["vanillaClipName"] = stateOverride.VanillaClipName ?? "",
					["customClipName"] = stateOverride.CustomClipName ?? "",
					["customClip"] = stateOverride.CustomClip,
					["speed"] = stateOverride.Speed
				});
			}
		}
		dictionary["attackOverrides"] = list;
		dictionary["movementOverrides"] = list2;
		dictionary["stateOverrides"] = list3;
		return dictionary;
	}

	private static T GetSharedValue<T>(Dictionary<string, object> data, string key, T fallback = default(T))
	{
		if (data != null && data.TryGetValue(key, out var value) && value is T)
		{
			return (T)value;
		}
		return fallback;
	}

	private static void RegisterProfileIntoSharedRegistry(WeaponAnimationProfile profile, List<string> prefabNames)
	{
		if (profile != null && prefabNames != null && prefabNames.Count != 0)
		{
			int num = ++s_localProfileRegistrationIndex;
			string text = "Hunter_Legacy::" + num;
			GetSharedProfileRegistry()[text] = CreateSharedProfileSnapshot(profile, prefabNames);
			if (IsSystemOwner())
			{
				s_importedSharedProfileIds.Add(text);
			}
			Log("Published animation profile to shared registry: " + text);
		}
	}

	private static readonly DictionaryChanges ProfileChanges = new();

	private static void SyncSharedProfilesIntoLocalRegistry()
	{
		if (!IsSystemOwner())
		{
			return;
		}
		ImportPendingProfiles();
	}

	private static void ImportPendingProfiles()
	{
		var registry = GetSharedProfileRegistry();
		if (ProfileChanges.Unchanged(registry)) return;
		foreach (var item in registry)
		{
			if (!s_importedSharedProfileIds.Contains(item.Key))
			{
				ImportSharedProfile(item.Key, item.Value);
				s_importedSharedProfileIds.Add(item.Key);
			}
		}
		ProfileChanges.Scanned(registry);
	}

	private static void ImportSharedProfile(string sharedProfileId, Dictionary<string, object> snapshot)
	{
		if (snapshot == null)
		{
			return;
		}
		string[] sharedValue = GetSharedValue(snapshot, "weaponPrefabNames", Array.Empty<string>());
		if (sharedValue == null || sharedValue.Length == 0)
		{
			LogWarning("Shared profile '" + sharedProfileId + "' has no prefab names.");
			return;
		}
		WeaponAnimationProfile weaponAnimationProfile = new WeaponAnimationProfile
		{
			WeaponPrefabName = GetSharedValue(snapshot, "weaponPrefabName", ""),
			WeaponPrefabNames = sharedValue
		};
		List<Dictionary<string, object>> sharedValue2 = GetSharedValue<List<Dictionary<string, object>>>(snapshot, "attackOverrides");
		if (sharedValue2 != null)
		{
			foreach (Dictionary<string, object> item in sharedValue2)
			{
				ClipOverrideDef clipOverrideDef = new ClipOverrideDef
				{
					VanillaClipName = GetSharedValue(item, "vanillaClipName", ""),
					CustomClipName = GetSharedValue(item, "customClipName", ""),
					CustomClip = GetSharedValue<AnimationClip>(item, "customClip"),
					Speed = GetSharedValue(item, "speed", 1f),
					DamageMultiplier = GetSharedValue(item, "damageMultiplier", 1f),
					AnimationRotationOffsetX = GetSharedValue(item, "rotationOffsetX", 0f),
					AnimationRotationOffsetZ = GetSharedValue(item, "rotationOffsetZ", 0f)
				};
				clipOverrideDef.RotateTowardsLook.Enabled = GetSharedValue(item, "rotateEnabled", fallback: false);
				clipOverrideDef.RotateTowardsLook.StartNormalizedTime = GetSharedValue(item, "rotateStart", 0f);
				clipOverrideDef.RotateTowardsLook.EndNormalizedTime = GetSharedValue(item, "rotateEnd", 0.95f);
				clipOverrideDef.RotateTowardsLook.RotationSpeed = GetSharedValue(item, "rotateSpeed", 720f);
				clipOverrideDef.HorizontalRootMotion.Enabled = GetSharedValue(item, "horizontalEnabled", fallback: false);
				clipOverrideDef.HorizontalRootMotion.StartNormalizedTime = GetSharedValue(item, "horizontalStart", 0f);
				clipOverrideDef.HorizontalRootMotion.EndNormalizedTime = GetSharedValue(item, "horizontalEnd", 1f);
				clipOverrideDef.HorizontalRootMotion.Distance = GetSharedValue(item, "horizontalDistance", 0f);
				clipOverrideDef.HorizontalRootMotion.UseLookDirection = GetSharedValue(item, "horizontalUseLook", fallback: true);
				clipOverrideDef.HorizontalRootMotion.LastNormalizedTime = -1f;
				clipOverrideDef.VerticalRootMotion.Enabled = GetSharedValue(item, "verticalEnabled", fallback: false);
				clipOverrideDef.VerticalRootMotion.StartNormalizedTime = GetSharedValue(item, "verticalStart", 0f);
				clipOverrideDef.VerticalRootMotion.PeakStartNormalizedTime = GetSharedValue(item, "verticalPeakStart", 0.5f);
				clipOverrideDef.VerticalRootMotion.PeakEndNormalizedTime = GetSharedValue(item, "verticalPeakEnd", 0.5f);
				clipOverrideDef.VerticalRootMotion.EndNormalizedTime = GetSharedValue(item, "verticalEnd", 1f);
				clipOverrideDef.VerticalRootMotion.Height = GetSharedValue(item, "verticalHeight", 0f);
				clipOverrideDef.VerticalRootMotion.LastHeight = float.NaN;
				weaponAnimationProfile.Overrides.Add(clipOverrideDef);
			}
		}
		List<Dictionary<string, object>> sharedValue3 = GetSharedValue<List<Dictionary<string, object>>>(snapshot, "movementOverrides");
		if (sharedValue3 != null)
		{
			foreach (Dictionary<string, object> item2 in sharedValue3)
			{
				weaponAnimationProfile.MovementOverrides.Add(new MovementOverrideDef
				{
					VanillaClipName = GetSharedValue(item2, "vanillaClipName", ""),
					CustomClipName = GetSharedValue(item2, "customClipName", ""),
					CustomClip = GetSharedValue<AnimationClip>(item2, "customClip"),
					Speed = GetSharedValue(item2, "speed", 1f)
				});
			}
		}
		List<Dictionary<string, object>> sharedValue4 = GetSharedValue<List<Dictionary<string, object>>>(snapshot, "stateOverrides");
		if (sharedValue4 != null)
		{
			foreach (Dictionary<string, object> item3 in sharedValue4)
			{
				weaponAnimationProfile.StateOverrides.Add(new StateOverrideDef
				{
					VanillaClipName = GetSharedValue(item3, "vanillaClipName", ""),
					CustomClipName = GetSharedValue(item3, "customClipName", ""),
					CustomClip = GetSharedValue<AnimationClip>(item3, "customClip"),
					Speed = GetSharedValue(item3, "speed", 1f)
				});
			}
		}
		for (int i = 0; i < sharedValue.Length; i++)
		{
			string text = CleanPrefabName(sharedValue[i]);
			if (!string.IsNullOrEmpty(text))
			{
				if (s_profiles.ContainsKey(text))
				{
					LogWarning("Shared profile '" + sharedProfileId + "' tried to register duplicate prefab '" + text + "'. Existing definition kept.");
				}
				else
				{
					s_profiles[text] = weaponAnimationProfile;
				}
			}
		}
		if (string.IsNullOrEmpty(weaponAnimationProfile.WeaponPrefabName))
		{
			weaponAnimationProfile.WeaponPrefabName = CleanPrefabName(sharedValue[0]);
		}
		Log("Imported shared animation profile '" + sharedProfileId + "'." + $" Prefabs={sharedValue.Length}," + $" Attack={weaponAnimationProfile.Overrides.Count}," + $" Movement={weaponAnimationProfile.MovementOverrides.Count}," + $" State={weaponAnimationProfile.StateOverrides.Count}.");
	}

	public static void Initialize(AssetBundle bundle)
	{
		if (s_initialized)
		{
			Log("Initialize skipped: already initialized.");
			return;
		}
		if (bundle == null)
		{
			LogWarning("Initialize failed: AssetBundle is null.");
			return;
		}
		EnsureReflection();
		s_initialized = true;
		InitializeSharedSystemInfrastructure();
		if (IsSystemOwner())
		{
			DualWieldCompatibility.EnsurePatched();
		}
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabName = "BowEvoCoreAshlandsLightning_DO",
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_light_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block_DO", 0.75f)
			},
			Overrides =
			{
				NewOverride("DualAxes Attack 1", "bow_light_evo_chain_01_DO", 1.05f).SetRotateTowardsLook(0f, 1f),
				NewOverride("DualAxes Attack 2 2", "bow_light_evo_chain_02_DO", 0.95f).SetRotateTowardsLook(0f, 1f),
				NewOverride("DualAxes Attack 3 2", "bow_light_evo_chain_02_DO", 0.95f).SetRotateTowardsLook(0f, 1f),
				NewOverride("DualAxes Attack 4", "bow_light_evo_chain_02_DO", 0.95f).SetRotateTowardsLook(0f, 1f),
				NewOverride("Sword-Attack-R4", "bow_light_secondary_DO", 1.1f).SetRotateTowardsLook(0f, 1f).SetHorizontalRootMotion(-5f, 0.111f, 0.683f).SetVerticalRootMotion(1.5f, 0.129f, 0.29f, 0.548f, 0.645f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[1] { "BowEvoCoreAshlandsNature_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_universal_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block_DO", 0.75f),
				NewMovementOverride("Bow Aim Idle 01", "bow_medium_aim_idle_DO"),
				NewMovementOverride("Bow Aim Walk Forward", "bow_medium_aim_walk_forward_DO"),
				NewMovementOverride("Bow Aim Walk Left", "bow_medium_aim_walk_left_DO"),
				NewMovementOverride("Bow Aim Walk Right", "bow_medium_aim_walk_right_DO"),
				NewMovementOverride("Bow Aim Walk Back", "bow_medium_aim_walk_back_DO")
			},
			Overrides =
			{
				NewOverride("Bow Aim Recoil", "bow_medium_aim_recoil_DO"),
				NewOverride("Sword-Attack-R4", "bow_universal_secondary_both_DO", 1.1f).SetRotateTowardsLook(0f, 1f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[1] { "BowEvoCoreAshlandsBlood_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_universal_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block_DO", 0.75f)
			},
			Overrides =
			{
				NewOverride("Bow Aim Recoil", "bow_heavy_aim_recoil_DO", 1.3f),
				NewOverride("Sword-Attack-R4", "bow_heavy_secondary_DO").SetRotateTowardsLook(0f, 1f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[3] { "BowForestSentinel_DO", "BowFrostpeakHarrier_DO", "BowNocturneArrow_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_light_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block_DO", 0.75f)
			},
			Overrides =
			{
				NewOverride("DualAxes Attack 1", "bow_light_chain_01_DO", 1.3f).SetRotateTowardsLook(0f, 1f),
				NewOverride("DualAxes Attack 2 2", "bow_light_chain_02_DO", 1.2f).SetRotateTowardsLook(0f, 1f),
				NewOverride("DualAxes Attack 3 2", "bow_light_chain_03_DO").SetRotateTowardsLook(0f, 1f),
				NewOverride("Sword-Attack-R4", "bow_light_secondary_DO", 1.1f).SetRotateTowardsLook(0f, 1f).SetHorizontalRootMotion(-8f, 0.111f, 0.683f).SetVerticalRootMotion(1.5f, 0.129f, 0.29f, 0.548f, 0.645f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[3] { "BowEvoCoreBlackforest_DO", "BowEvoCoreSwamp_DO", "BowEvoCoreMountain_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_universal_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block", 0.75f),
				NewMovementOverride("Bow Aim Idle 01", "bow_medium_aim_idle_DO"),
				NewMovementOverride("Bow Aim Walk Forward", "bow_medium_aim_walk_forward_DO"),
				NewMovementOverride("Bow Aim Walk Left", "bow_medium_aim_walk_left_DO"),
				NewMovementOverride("Bow Aim Walk Right", "bow_medium_aim_walk_right_DO"),
				NewMovementOverride("Bow Aim Walk Back", "bow_medium_aim_walk_back_DO")
			},
			Overrides =
			{
				NewOverride("Bow Aim Recoil", "bow_medium_aim_recoil_DO"),
				NewOverride("Sword-Attack-R4", "bow_universal_secondary_foot_DO", 1.2f).SetRotateTowardsLook(0f, 1f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[2] { "BowEvoCorePlains_DO", "BowEvoCoreMistlands_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_universal_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO", 0.9f),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO", 1.5f),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("Bow Aim Idle 01", "bow_medium_aim_idle_DO"),
				NewMovementOverride("Bow Aim Walk Forward", "bow_medium_aim_walk_forward_DO"),
				NewMovementOverride("Bow Aim Walk Left", "bow_medium_aim_walk_left_DO"),
				NewMovementOverride("Bow Aim Walk Right", "bow_medium_aim_walk_right_DO"),
				NewMovementOverride("Bow Aim Walk Back", "bow_medium_aim_walk_back_DO")
			},
			Overrides =
			{
				NewOverride("Bow Aim Recoil", "bow_medium_aim_recoil_DO"),
				NewOverride("Sword-Attack-R4", "bow_universal_secondary_both_DO", 1.1f).SetRotateTowardsLook(0f, 1f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[3] { "BowGoldenStrider_DO", "BowSapphireFalcon_DO", "BowAshenExile_DO" },
			MovementOverrides =
			{
				NewMovementOverride("IdleTweaked", "bow_universal_idle_DO"),
				NewMovementOverride("Walk New", "bow_universal_walk_DO", 1.3f),
				NewMovementOverride("Jog New", "bow_universal_jogging_DO"),
				NewMovementOverride("Jog New Fast", "bow_universal_jogging_DO"),
				NewMovementOverride("Run New", "bow_universal_run_DO", 0.93f),
				NewMovementOverride("JumpTweaked", "bow_universal_jump_DO"),
				NewMovementOverride("Jump Loop", "bow_universal_jump_loop_DO"),
				NewMovementOverride("fight idle", "bow_universal_block_DO", 0.75f)
			},
			Overrides =
			{
				NewOverride("Bow Aim Recoil", "bow_heavy_aim_recoil_DO", 1.2f),
				NewOverride("Sword-Attack-R4", "bow_heavy_secondary_DO").SetRotateTowardsLook(0f, 1f)
			}
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[16]
			{
				"CrossbowEvoCoreAshlandsBlood_DO", "CrossbowEvoCoreBlackforest_DO", "CrossbowEvoCoreMistlands_DO", "CrossbowEvoCoreMountain_DO", "CrossbowEvoCorePlains_DO", "CrossbowEvoCoreSwamp_DO", "CrossbowEvoCoreAshlandsLightning_DO", "CrossbowEvoCoreAshlandsNature_DO", "CrossbowDemonHunter_DO", "CrossbowEvoRenegadeAshlandsFrost_DO",
				"CrossbowEvoRenegadeAshlandsSpirit_DO", "CrossbowEvoRenegadeBlackforest_DO", "CrossbowEvoRenegadeMistlands_DO", "CrossbowEvoRenegadeMountain_DO", "CrossbowEvoRenegadePlains_DO", "CrossbowEvoRenegadeSwamp_DO"
			},
			Overrides = { NewOverride("Sword-Attack-R4", "crossbow_heavy_secondary_DO").SetRotateTowardsLook(0f, 1f) }
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[3] { "OffhandCrossbowBronze_DO", "OffhandCrossbowSilver_DO", "OffhandCrossbowRepeating_DO" },
			StateOverrides = { NewStateOverride("Reload done", "offhand_crossbow_reload_done_DO") },
			Overrides = { NewOverride("Fire Crossbow", "offhand_crossbow_DO").SetRotateTowardsLook() }
		});
		RegisterProfile(bundle, new WeaponAnimationProfile
		{
			WeaponPrefabNames = new string[1] { "OffhandCrossbowDualshot_DO" },
			StateOverrides = { NewStateOverride("Reload done", "offhand_crossbow_reload_done_DO") },
			Overrides = { NewOverride("Fire Crossbow", "offhand_crossbow_double_DO").SetRotateTowardsLook() }
		});
		Log("Initialization complete.");
	}

	private static void EnsureReflection()
	{
		if (s_reflectionInitialized)
		{
			return;
		}
		s_reflectionInitialized = true;
		try
		{
			s_bodyRef = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");
			s_currentAttackRef = AccessTools.FieldRefAccess<Humanoid, Attack>("m_currentAttack");
		}
		catch (Exception arg)
		{
			LogWarning($"Failed to initialize reflection refs: {arg}");
		}
	}

	private static ClipOverrideDef NewOverride(string vanillaClipName, string customClipName, float speed = 1f)
	{
		return new ClipOverrideDef
		{
			VanillaClipName = vanillaClipName,
			CustomClipName = customClipName,
			Speed = Mathf.Max(0.01f, speed),
			DamageMultiplier = 1f
		};
	}

	private static MovementOverrideDef NewMovementOverride(string vanillaClipName, string customClipName, float speed = 1f)
	{
		return new MovementOverrideDef
		{
			VanillaClipName = vanillaClipName,
			CustomClipName = customClipName,
			Speed = Mathf.Max(0.01f, speed)
		};
	}

	private static StateOverrideDef NewStateOverride(string vanillaClipName, string customClipName, float speed = 1f)
	{
		return new StateOverrideDef
		{
			VanillaClipName = vanillaClipName,
			CustomClipName = customClipName,
			Speed = Mathf.Max(0.01f, speed)
		};
	}

	private static void RegisterProfile(AssetBundle bundle, WeaponAnimationProfile profile)
	{
		if (profile == null)
		{
			LogWarning("Tried to register null profile.");
			return;
		}
		List<string> list = new List<string>();
		if (!string.IsNullOrWhiteSpace(profile.WeaponPrefabName))
		{
			list.Add(CleanPrefabName(profile.WeaponPrefabName));
		}
		if (profile.WeaponPrefabNames != null)
		{
			for (int i = 0; i < profile.WeaponPrefabNames.Length; i++)
			{
				string text = profile.WeaponPrefabNames[i];
				if (!string.IsNullOrWhiteSpace(text))
				{
					text = CleanPrefabName(text);
					if (!list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
		}
		if (list.Count == 0)
		{
			LogWarning("Tried to register profile without weapon prefab names.");
			return;
		}
		profile.WeaponPrefabName = list[0];
		string text2 = string.Join(", ", list);
		foreach (ClipOverrideDef @override in profile.Overrides)
		{
			if (@override == null || string.IsNullOrWhiteSpace(@override.VanillaClipName) || string.IsNullOrWhiteSpace(@override.CustomClipName))
			{
				LogWarning("Invalid override definition in profile '" + text2 + "'.");
				continue;
			}
			@override.CustomClip = bundle.LoadAsset<AnimationClip>(@override.CustomClipName);
			if (@override.CustomClip == null)
			{
				LogWarning("Failed to load AnimationClip '" + @override.CustomClipName + "' for profile '" + text2 + "'.");
				continue;
			}
			Log("Loaded clip '" + @override.CustomClipName + "' for profile '" + text2 + "' | " + @override.VanillaClipName + " -> " + @override.CustomClip.name + $" | speed={@override.Speed:0.###}" + $" | damage={@override.DamageMultiplier:0.###}" + $" | rotate={@override.RotateTowardsLook.Enabled}" + $" | horizontalRootMotion={@override.HorizontalRootMotion.Enabled}" + $" | verticalRootMotion={@override.VerticalRootMotion.Enabled}");
		}
		foreach (MovementOverrideDef movementOverride in profile.MovementOverrides)
		{
			if (movementOverride == null || string.IsNullOrWhiteSpace(movementOverride.VanillaClipName) || string.IsNullOrWhiteSpace(movementOverride.CustomClipName))
			{
				LogWarning("Invalid movement override definition in profile '" + text2 + "'.");
				continue;
			}
			movementOverride.CustomClip = bundle.LoadAsset<AnimationClip>(movementOverride.CustomClipName);
			if (movementOverride.CustomClip == null)
			{
				LogWarning("Failed to load movement AnimationClip '" + movementOverride.CustomClipName + "' for profile '" + text2 + "'.");
			}
			else
			{
				Log("Loaded movement clip '" + movementOverride.CustomClipName + "' for profile '" + text2 + "' | " + movementOverride.VanillaClipName + " -> " + movementOverride.CustomClip.name + $" | speed={movementOverride.Speed:0.###}");
			}
		}
		foreach (StateOverrideDef stateOverride in profile.StateOverrides)
		{
			if (stateOverride == null || string.IsNullOrWhiteSpace(stateOverride.VanillaClipName) || string.IsNullOrWhiteSpace(stateOverride.CustomClipName))
			{
				LogWarning("Invalid state override definition in profile '" + text2 + "'.");
				continue;
			}
			stateOverride.CustomClip = bundle.LoadAsset<AnimationClip>(stateOverride.CustomClipName);
			if (stateOverride.CustomClip == null)
			{
				LogWarning("Failed to load state AnimationClip '" + stateOverride.CustomClipName + "' for profile '" + text2 + "'.");
			}
			else
			{
				Log("Loaded state clip '" + stateOverride.CustomClipName + "' for profile '" + text2 + "' | " + stateOverride.VanillaClipName + " -> " + stateOverride.CustomClip.name + $" | speed={stateOverride.Speed:0.###}");
			}
		}
		for (int j = 0; j < list.Count; j++)
		{
			s_profiles[list[j]] = profile;
		}
		RegisterProfileIntoSharedRegistry(profile, list);
		Log($"Registered shared profile for {list.Count} weapon prefab(s):" + " " + text2 + "." + $" Attack overrides: {profile.Overrides.Count}." + $" Movement overrides: {profile.MovementOverrides.Count}." + $" State overrides: {profile.StateOverrides.Count}.");
	}

	public static void ForceRefreshPlayer(Player player)
	{
		if (player == null)
		{
			return;
		}
		if (!IsSystemOwner())
		{
			if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_ForceRefresh") is Action<Player> action)
			{
				action(player);
			}
			return;
		}
		UpdatePlayer(player);
		Animator componentInChildren = CharacterVisuals.ResolveAnimator(player);
		if (componentInChildren != null)
		{
			componentInChildren.Update(0f);
		}
	}

	private static string DescribeController(RuntimeAnimatorController controller)
	{
		if (controller == null)
		{
			return "<null>";
		}
		string arg = (string.IsNullOrEmpty(controller.name) ? "<unnamed>" : controller.name);
		string text = $"{arg} | type={controller.GetType().Name} | id={controller.GetInstanceID()}";
		if (controller is AnimatorOverrideController { runtimeAnimatorController: var runtimeAnimatorController })
		{
			if (runtimeAnimatorController == null)
			{
				text += " | base=<null>";
			}
			else
			{
				string arg2 = (string.IsNullOrEmpty(runtimeAnimatorController.name) ? "<unnamed>" : runtimeAnimatorController.name);
				text += $" | base={arg2} | baseType={runtimeAnimatorController.GetType().Name} | baseId={runtimeAnimatorController.GetInstanceID()}";
			}
		}
		return text;
	}

	private static void ObserveControllerChange(Player player, PlayerAnimatorState state, string resolvedProfilePrefab)
	{
	}

	private static void UpdatePlayer(Player player)
	{
		if (!s_initialized || !IsSystemOwner() || player == null)
		{
			return;
		}
		ImportPendingProfiles();
		Animator componentInChildren = CharacterVisuals.ResolveAnimator(player);
		if (componentInChildren == null || componentInChildren.runtimeAnimatorController == null)
		{
			return;
		}
		int instanceID = player.GetInstanceID();
		if (!s_playerStates.TryGetValue(instanceID, out var value))
		{
			value = new PlayerAnimatorState
			{
				Animator = componentInChildren
			};
			s_playerStates[instanceID] = value;
			Log("Created animator state for player '" + SafePlayerName(player) + "'. Current controller: '" + componentInChildren.runtimeAnimatorController.name + "'.");
		}
		if (value.Animator != componentInChildren)
		{
			ReleaseOwnedSpeed(player, value);
			value.Animator = componentInChildren;
			value.UpstreamController = null;
			value.OverrideController = null;
			value.CurrentResolvedProfilePrefab = "";
			value.CurrentProfileKey = "";
			value.CurrentBaseProfilePrefab = "";
			value.CurrentExternalProfilePrefab = "";
			value.CurrentOffhandStateProfilePrefab = "";
			value.CurrentEffectiveProfile = null;
			value.CurrentActiveDef = null;
			value.PreviousActiveDef = null;
			value.CurrentActiveNormalizedTime = 0f;
			value.CurrentActiveStateDef = null;
			value.CurrentActiveMovementDef = null;
			value.LastObservedController = null;
			value.HasObservedController = false;
			Log("Animator changed for player '" + SafePlayerName(player) + "'. Runtime animation ownership reset.");
		}
		if (player == Player.m_localPlayer)
		{
			PublishLocalExternalProfile(player);
		}
		string text = ResolveExternalProfilePrefabName(player);
		string text2 = ResolveBaseProfilePrefabName(player, text);
		string text3 = ResolveOffhandStateProfilePrefabName(player);
		string text4;
		if (string.IsNullOrEmpty(text))
		{
			text4 = ((!string.IsNullOrEmpty(text2)) ? text2 : text3);
		}
		else
		{
			text4 = text;
		}
		ObserveControllerChange(player, value, text4);
		if (string.IsNullOrEmpty(text4))
		{
			if (!string.IsNullOrEmpty(value.CurrentProfileKey) || !string.IsNullOrEmpty(value.CurrentResolvedProfilePrefab))
			{
				ClearProfile(player, value);
			}
			return;
		}
		bool flag = text3 != value.CurrentOffhandStateProfilePrefab;
		bool num = (text2 != value.CurrentBaseProfilePrefab || text != value.CurrentExternalProfilePrefab) | flag;
		bool flag2 = value.OverrideController != null && value.Animator.runtimeAnimatorController == value.OverrideController;
		if (num || !flag2)
		{
			bool externalTransition = (!string.IsNullOrEmpty(text) || !string.IsNullOrEmpty(value.CurrentExternalProfilePrefab)) | flag;
			WeaponAnimationProfile weaponAnimationProfile = BuildEffectiveProfile(text2, text, text3);
			if (weaponAnimationProfile == null)
			{
				return;
			}
			value.CurrentResolvedProfilePrefab = text4;
			value.CurrentBaseProfilePrefab = text2;
			value.CurrentExternalProfilePrefab = text;
			value.CurrentOffhandStateProfilePrefab = text3;
			ApplyProfile(player, value, weaponAnimationProfile, externalTransition);
		}
		if (value.OverrideController == null || value.Animator.runtimeAnimatorController != value.OverrideController)
		{
			ReleaseOwnedSpeed(player, value);
			value.CurrentActiveDef = null;
			value.PreviousActiveDef = null;
			value.CurrentActiveNormalizedTime = 0f;
			value.CurrentActiveStateDef = null;
			value.CurrentActiveMovementDef = null;
			return;
		}
		UpdateActiveCustomClipState(player, value);
		if (player == Player.m_localPlayer)
		{
			UpdateAnimationSpeed(player, value);
		}
		UpdateRotateTowardsLook(player, value);
		UpdateHorizontalRootMotion(player, value);
		UpdateVerticalRootMotion(player, value);
	}

	private static void DebugOffhandAnimator(Player player, Animator animator, string phase)
	{
	}

	private static void ApplyProfile(Player player, PlayerAnimatorState state, WeaponAnimationProfile profile, bool externalTransition)
	{
		if (state == null || state.Animator == null || profile == null)
		{
			return;
		}
		RuntimeAnimatorController runtimeAnimatorController = state.Animator.runtimeAnimatorController;
		if (runtimeAnimatorController == null)
		{
			return;
		}
		ResetProfileRuntimeState(profile);
		ReleaseOwnedSpeed(player, state);
		bool flag = state.OverrideController != null && runtimeAnimatorController == state.OverrideController && state.UpstreamController != null;
		RuntimeAnimatorController runtimeAnimatorController2 = (flag ? state.UpstreamController : runtimeAnimatorController);
		if (runtimeAnimatorController2 == null)
		{
			return;
		}
		AnimatorOverrideController animatorOverrideController;
		if (flag)
		{
			animatorOverrideController = state.OverrideController;
			if (!externalTransition)
			{
				RestoreLayeredControllerToUpstream(animatorOverrideController, runtimeAnimatorController2);
			}
		}
		else
		{
			animatorOverrideController = new AnimatorOverrideController(runtimeAnimatorController2);
			animatorOverrideController.name = "HL_PlayerAnimationSystem_OverrideController";
		}
		List<KeyValuePair<AnimationClip, AnimationClip>> list = new List<KeyValuePair<AnimationClip, AnimationClip>>();
		if (flag & externalTransition)
		{
			AnimatorOverrideController animatorOverrideController2 = new AnimatorOverrideController(runtimeAnimatorController2);
			animatorOverrideController2.GetOverrides(list);
			UnityEngine.Object.Destroy(animatorOverrideController2);
		}
		else
		{
			animatorOverrideController.GetOverrides(list);
		}
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			AnimationClip key = list[i].Key;
			if (key == null)
			{
				continue;
			}
			ClipOverrideDef clipOverrideDef = FindOverride(profile, key.name);
			if (clipOverrideDef != null && clipOverrideDef.CustomClip != null)
			{
				list[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, clipOverrideDef.CustomClip);
				num++;
				continue;
			}
			MovementOverrideDef movementOverrideDef = FindMovementOverride(profile, key.name);
			if (movementOverrideDef != null && movementOverrideDef.CustomClip != null)
			{
				list[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, movementOverrideDef.CustomClip);
				num++;
				continue;
			}
			StateOverrideDef stateOverrideDef = FindStateOverride(profile, key.name);
			if (stateOverrideDef != null && stateOverrideDef.CustomClip != null)
			{
				list[i] = new KeyValuePair<AnimationClip, AnimationClip>(key, stateOverrideDef.CustomClip);
				num++;
			}
		}
		if (externalTransition)
		{
			DebugOffhandAnimator(player, state.Animator, "BEFORE ApplyOverrides");
		}
		animatorOverrideController.ApplyOverrides(list);
		if (externalTransition)
		{
			DebugOffhandAnimator(player, state.Animator, "AFTER ApplyOverrides");
		}
		state.UpstreamController = runtimeAnimatorController2;
		state.OverrideController = animatorOverrideController;
		if (!flag)
		{
			state.Animator.runtimeAnimatorController = animatorOverrideController;
		}
		state.CurrentProfileKey = profile.WeaponPrefabName;
		state.CurrentEffectiveProfile = profile;
		state.CurrentActiveDef = null;
		state.PreviousActiveDef = null;
		state.CurrentActiveNormalizedTime = 0f;
		state.CurrentActiveStateDef = null;
		state.CurrentActiveMovementDef = null;
		Log("Applied profile '" + profile.WeaponPrefabName + "' to player '" + SafePlayerName(player) + "'." + $" Overrides applied: {num}." + " Upstream controller: '" + runtimeAnimatorController2.name + "'." + $" Reused installed layer: {flag}.");
	}

	private static void ClearProfile(Player player, PlayerAnimatorState state)
	{
		if (state != null && !(state.Animator == null))
		{
			ReleaseOwnedSpeed(player, state);
			if (player == Player.m_localPlayer)
			{
				ForceDisableWeaponTrail(player);
			}
			ResetProfileRuntimeState(state.CurrentEffectiveProfile);
			bool flag = false;
			if (state.OverrideController != null && state.Animator.runtimeAnimatorController == state.OverrideController && state.UpstreamController != null)
			{
				RestoreLayeredControllerToUpstream(state.OverrideController, state.UpstreamController);
				flag = true;
			}
			else
			{
				state.UpstreamController = null;
				state.OverrideController = null;
			}
			state.CurrentResolvedProfilePrefab = "";
			state.CurrentProfileKey = "";
			state.CurrentBaseProfilePrefab = "";
			state.CurrentExternalProfilePrefab = "";
			state.CurrentOffhandStateProfilePrefab = "";
			state.CurrentEffectiveProfile = null;
			state.CurrentActiveDef = null;
			state.PreviousActiveDef = null;
			state.CurrentActiveNormalizedTime = 0f;
			state.CurrentActiveStateDef = null;
			state.CurrentActiveMovementDef = null;
			Log("Cleared animation profile for player '" + SafePlayerName(player) + "'." + (flag ? " Layered controller retained; upstream mappings restored in-place." : " Foreign controller already active; PAS layer released."));
		}
	}

	private static void RestoreLayeredControllerToUpstream(AnimatorOverrideController layeredController, RuntimeAnimatorController upstreamController)
	{
		if (!(layeredController == null) && !(upstreamController == null))
		{
			AnimatorOverrideController animatorOverrideController = new AnimatorOverrideController(upstreamController);
			List<KeyValuePair<AnimationClip, AnimationClip>> overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
			animatorOverrideController.GetOverrides(overrides);
			layeredController.ApplyOverrides(overrides);
		}
	}

	private static void ResetProfileRuntimeState(WeaponAnimationProfile profile)
	{
		if (profile == null)
		{
			return;
		}
		foreach (ClipOverrideDef @override in profile.Overrides)
		{
			@override?.ResetRuntimeState();
		}
	}

	private static ClipOverrideDef FindOverride(WeaponAnimationProfile profile, string vanillaClipName)
	{
		foreach (ClipOverrideDef @override in profile.Overrides)
		{
			if (@override != null && @override.VanillaClipName == vanillaClipName)
			{
				return @override;
			}
		}
		return null;
	}

	private static MovementOverrideDef FindMovementOverride(WeaponAnimationProfile profile, string vanillaClipName)
	{
		foreach (MovementOverrideDef movementOverride in profile.MovementOverrides)
		{
			if (movementOverride != null && movementOverride.VanillaClipName == vanillaClipName)
			{
				return movementOverride;
			}
		}
		return null;
	}

	private static StateOverrideDef FindStateOverride(WeaponAnimationProfile profile, string vanillaClipName)
	{
		foreach (StateOverrideDef stateOverride in profile.StateOverrides)
		{
			if (stateOverride != null && stateOverride.VanillaClipName == vanillaClipName)
			{
				return stateOverride;
			}
		}
		return null;
	}

	private static void UpdateActiveCustomClipState(Player player, PlayerAnimatorState state)
	{
		if (state == null)
		{
			return;
		}
		state.CurrentActiveDef = null;
		state.CurrentActiveStateDef = null;
		state.CurrentActiveMovementDef = null;
		state.CurrentActiveNormalizedTime = 0f;
		if (player == null || state.Animator == null || string.IsNullOrEmpty(state.CurrentProfileKey))
		{
			HandleActiveDefChanged(player, state);
			return;
		}
		WeaponAnimationProfile currentEffectiveProfile = state.CurrentEffectiveProfile;
		if (currentEffectiveProfile == null)
		{
			HandleActiveDefChanged(player, state);
			return;
		}
		if (player.InAttack())
		{
			if (TryGetActiveCustomDef(state.Animator, currentEffectiveProfile, out var activeDef, out var normalizedTime))
			{
				state.CurrentActiveDef = activeDef;
				state.CurrentActiveNormalizedTime = normalizedTime;
			}
		}
		else if (!TryGetActiveStateDef(state.Animator, currentEffectiveProfile, out state.CurrentActiveStateDef))
		{
			TryGetActiveMovementDef(state.Animator, currentEffectiveProfile, out state.CurrentActiveMovementDef);
		}
		HandleActiveDefChanged(player, state);
	}

	private static void HandleActiveDefChanged(Player player, PlayerAnimatorState state)
	{
		if (state != null && state.PreviousActiveDef != state.CurrentActiveDef)
		{
			state.PreviousActiveDef?.ResetRuntimeState();
			state.CurrentActiveDef?.ResetRuntimeState();
			state.PreviousActiveDef = state.CurrentActiveDef;
		}
	}

	private static bool TryGetActiveCustomDef(Animator animator, WeaponAnimationProfile profile, out ClipOverrideDef activeDef, out float normalizedTime)
	{
		activeDef = null;
		normalizedTime = 0f;
		if (animator == null || profile == null)
		{
			return false;
		}
		for (int i = 0; i < animator.layerCount; i++)
		{
			AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(i);
			if (currentAnimatorClipInfo == null || currentAnimatorClipInfo.Length == 0)
			{
				continue;
			}
			AnimationClip animationClip = null;
			float num = 0f;
			AnimatorClipInfo[] array = currentAnimatorClipInfo;
			for (int j = 0; j < array.Length; j++)
			{
				AnimatorClipInfo animatorClipInfo = array[j];
				if (animatorClipInfo.clip != null && animatorClipInfo.weight > num)
				{
					animationClip = animatorClipInfo.clip;
					num = animatorClipInfo.weight;
				}
			}
			if (animationClip == null || num <= 0.01f)
			{
				continue;
			}
			foreach (ClipOverrideDef @override in profile.Overrides)
			{
				if (!(@override?.CustomClip == null) && animationClip.name == @override.CustomClip.name)
				{
					AnimatorStateInfo currentAnimatorStateInfo = animator.GetCurrentAnimatorStateInfo(i);
					activeDef = @override;
					normalizedTime = Mathf.Repeat(currentAnimatorStateInfo.normalizedTime, 1f);
					return true;
				}
			}
		}
		return false;
	}

	private static bool TryGetActiveMovementDef(Animator animator, WeaponAnimationProfile profile, out MovementOverrideDef activeDef)
	{
		activeDef = null;
		if (animator == null || profile == null)
		{
			return false;
		}
		float num = 0f;
		for (int i = 0; i < animator.layerCount; i++)
		{
			AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(i);
			if (currentAnimatorClipInfo == null || currentAnimatorClipInfo.Length == 0)
			{
				continue;
			}
			AnimatorClipInfo[] array = currentAnimatorClipInfo;
			for (int j = 0; j < array.Length; j++)
			{
				AnimatorClipInfo animatorClipInfo = array[j];
				if (animatorClipInfo.clip == null || animatorClipInfo.weight <= num)
				{
					continue;
				}
				foreach (MovementOverrideDef movementOverride in profile.MovementOverrides)
				{
					if (!(movementOverride?.CustomClip == null) && !(animatorClipInfo.clip.name != movementOverride.CustomClip.name))
					{
						activeDef = movementOverride;
						num = animatorClipInfo.weight;
						break;
					}
				}
			}
		}
		return activeDef != null;
	}

	private static bool TryGetActiveStateDef(Animator animator, WeaponAnimationProfile profile, out StateOverrideDef activeDef)
	{
		activeDef = null;
		if (animator == null || profile == null)
		{
			return false;
		}
		float num = 0f;
		for (int i = 0; i < animator.layerCount; i++)
		{
			AnimatorClipInfo[] currentAnimatorClipInfo = animator.GetCurrentAnimatorClipInfo(i);
			if (currentAnimatorClipInfo == null || currentAnimatorClipInfo.Length == 0)
			{
				continue;
			}
			AnimatorClipInfo[] array = currentAnimatorClipInfo;
			for (int j = 0; j < array.Length; j++)
			{
				AnimatorClipInfo animatorClipInfo = array[j];
				if (animatorClipInfo.clip == null || animatorClipInfo.weight <= num)
				{
					continue;
				}
				foreach (StateOverrideDef stateOverride in profile.StateOverrides)
				{
					if (!(stateOverride?.CustomClip == null) && !(animatorClipInfo.clip.name != stateOverride.CustomClip.name))
					{
						activeDef = stateOverride;
						num = animatorClipInfo.weight;
						break;
					}
				}
			}
		}
		return activeDef != null;
	}

	private static void UpdateAnimationSpeed(Player player, PlayerAnimatorState state)
	{
		if (state != null && !(state.Animator == null))
		{
			if (state.CurrentActiveDef != null)
			{
				ApplyOwnedAnimatorSpeed(player, state, state.CurrentActiveDef.Speed);
			}
			else if (state.CurrentActiveStateDef != null)
			{
				ApplyOwnedAnimatorSpeed(player, state, state.CurrentActiveStateDef.Speed);
			}
			else if (state.CurrentActiveMovementDef != null && !player.InMinorAction())
			{
				ApplyOwnedAnimatorSpeed(player, state, state.CurrentActiveMovementDef.Speed);
			}
			else
			{
				ReleaseOwnedSpeed(player, state);
			}
		}
	}

	private static void ApplyOwnedAnimatorSpeed(Player player, PlayerAnimatorState state, float targetSpeed)
	{
		if (!(player == null) && state != null && !(state.Animator == null))
		{
			targetSpeed = Mathf.Max(0.01f, targetSpeed);
			if (!state.OwnsAnimatorSpeed)
			{
				state.SpeedBeforeCustom = state.Animator.speed;
				state.OwnsAnimatorSpeed = true;
				state.CurrentOwnedSpeed = targetSpeed;
				state.Animator.speed = targetSpeed;
				Log($"Animation speed owned for '{SafePlayerName(player)}': before={state.SpeedBeforeCustom:0.###}, custom={targetSpeed:0.###}");
			}
			else if (Mathf.Abs(state.CurrentOwnedSpeed - targetSpeed) > 0.001f || Mathf.Abs(state.Animator.speed - targetSpeed) > 0.001f)
			{
				state.CurrentOwnedSpeed = targetSpeed;
				state.Animator.speed = targetSpeed;
			}
		}
	}

	private static void ReleaseOwnedSpeed(Player player, PlayerAnimatorState state)
	{
		if (state != null && !(state.Animator == null) && state.OwnsAnimatorSpeed)
		{
			float num = state.SpeedBeforeCustom;
			if (num <= 0f || float.IsNaN(num) || float.IsInfinity(num))
			{
				num = 1f;
			}
			if (player == Player.m_localPlayer)
			{
				state.Animator.speed = num;
			}
			state.CurrentOwnedSpeed = num;
			state.OwnsAnimatorSpeed = false;
			state.SpeedBeforeCustom = 1f;
		}
	}

	private static void UpdateRotateTowardsLook(Player player, PlayerAnimatorState state)
	{
		if (player == null || state == null || state.CurrentActiveDef == null || Player.m_localPlayer != player)
		{
			return;
		}
		RotateTowardsLookDef rotateTowardsLook = state.CurrentActiveDef.RotateTowardsLook;
		if (rotateTowardsLook != null && rotateTowardsLook.Enabled && !(rotateTowardsLook.RotationSpeed <= 0f))
		{
			float currentActiveNormalizedTime = state.CurrentActiveNormalizedTime;
			if (!(currentActiveNormalizedTime < rotateTowardsLook.StartNormalizedTime) && !(currentActiveNormalizedTime > rotateTowardsLook.EndNormalizedTime))
			{
				Quaternion lookYaw = player.GetLookYaw();
				player.transform.rotation = Quaternion.RotateTowards(player.transform.rotation, lookYaw, rotateTowardsLook.RotationSpeed * Time.fixedDeltaTime);
				TrySyncBodyRotation(player);
			}
		}
	}

	private static void UpdateHorizontalRootMotion(Player player, PlayerAnimatorState state)
	{
		if (player == null || state == null || state.CurrentActiveDef == null || Player.m_localPlayer != player)
		{
			return;
		}
		HorizontalRootMotionDef horizontalRootMotion = state.CurrentActiveDef.HorizontalRootMotion;
		if (horizontalRootMotion == null || !horizontalRootMotion.Enabled || Mathf.Abs(horizontalRootMotion.Distance) <= 0.001f)
		{
			return;
		}
		float currentActiveNormalizedTime = state.CurrentActiveNormalizedTime;
		float startNormalizedTime = horizontalRootMotion.StartNormalizedTime;
		float endNormalizedTime = horizontalRootMotion.EndNormalizedTime;
		if (currentActiveNormalizedTime < startNormalizedTime || currentActiveNormalizedTime > endNormalizedTime)
		{
			return;
		}
		float num = Mathf.Max(0.001f, endNormalizedTime - startNormalizedTime);
		float num2 = Mathf.Clamp01((currentActiveNormalizedTime - startNormalizedTime) / num);
		if (horizontalRootMotion.LastNormalizedTime < 0f)
		{
			horizontalRootMotion.LastNormalizedTime = num2;
			return;
		}
		float num3 = num2 - horizontalRootMotion.LastNormalizedTime;
		if (num3 <= 0f)
		{
			horizontalRootMotion.LastNormalizedTime = num2;
			return;
		}
		horizontalRootMotion.LastNormalizedTime = num2;
		Vector3 vector = (horizontalRootMotion.UseLookDirection ? player.GetLookDir() : player.transform.forward);
		vector.y = 0f;
		if (vector.sqrMagnitude < 0.001f)
		{
			vector = player.transform.forward;
			vector.y = 0f;
		}
		vector.Normalize();
		Vector3 vel = vector * (horizontalRootMotion.Distance * num3);
		player.AddRootMotion(vel);
	}

	private static void UpdateVerticalRootMotion(Player player, PlayerAnimatorState state)
	{
		if (player == null || state == null || state.CurrentActiveDef == null || Player.m_localPlayer != player)
		{
			return;
		}
		VerticalRootMotionDef verticalRootMotion = state.CurrentActiveDef.VerticalRootMotion;
		if (verticalRootMotion == null || !verticalRootMotion.Enabled || verticalRootMotion.Height <= 0.001f)
		{
			return;
		}
		float currentActiveNormalizedTime = state.CurrentActiveNormalizedTime;
		if (currentActiveNormalizedTime < verticalRootMotion.StartNormalizedTime || currentActiveNormalizedTime > verticalRootMotion.EndNormalizedTime)
		{
			return;
		}
		float num = EvaluateVerticalRootMotionHeight(verticalRootMotion, currentActiveNormalizedTime);
		if (float.IsNaN(verticalRootMotion.LastHeight))
		{
			verticalRootMotion.LastHeight = num;
			return;
		}
		float num2 = num - verticalRootMotion.LastHeight;
		verticalRootMotion.LastHeight = num;
		if (!(Mathf.Abs(num2) <= 0.001f))
		{
			player.AddRootMotion(Vector3.up * num2);
		}
	}

	private static void ApplyAnimationRotationOffset(Player player, PlayerAnimatorState state)
	{
		if (player == null || state == null || state.Animator == null || state.LastAnimationRotationOffsetFrame == Time.frameCount)
		{
			return;
		}
		UpdateActiveCustomClipState(player, state);
		ClipOverrideDef currentActiveDef = state.CurrentActiveDef;
		if (currentActiveDef != null)
		{
			float animationRotationOffsetX = currentActiveDef.AnimationRotationOffsetX;
			float animationRotationOffsetZ = currentActiveDef.AnimationRotationOffsetZ;
			if (!(Mathf.Abs(animationRotationOffsetX) <= 0.001f) || !(Mathf.Abs(animationRotationOffsetZ) <= 0.001f))
			{
				state.LastAnimationRotationOffsetFrame = Time.frameCount;
				Quaternion quaternion = Quaternion.Euler(animationRotationOffsetX, 0f, animationRotationOffsetZ);
				state.Animator.bodyRotation = state.Animator.bodyRotation * quaternion;
			}
		}
	}

	private static float EvaluateVerticalRootMotionHeight(VerticalRootMotionDef motionDef, float t)
	{
		if (motionDef == null)
		{
			return 0f;
		}
		if (t <= motionDef.StartNormalizedTime || t >= motionDef.EndNormalizedTime)
		{
			return 0f;
		}
		if (t < motionDef.PeakStartNormalizedTime)
		{
			float num = Mathf.Max(0.001f, motionDef.PeakStartNormalizedTime - motionDef.StartNormalizedTime);
			float t2 = Mathf.Clamp01((t - motionDef.StartNormalizedTime) / num);
			return Mathf.Lerp(0f, motionDef.Height, t2);
		}
		if (t <= motionDef.PeakEndNormalizedTime)
		{
			return motionDef.Height;
		}
		float num2 = Mathf.Max(0.001f, motionDef.EndNormalizedTime - motionDef.PeakEndNormalizedTime);
		float t3 = Mathf.Clamp01((t - motionDef.PeakEndNormalizedTime) / num2);
		return Mathf.Lerp(motionDef.Height, 0f, t3);
	}

	private static void ForceDisableWeaponTrail(Player player)
	{
		if (!(player == null))
		{
			VisEquipment component = player.GetComponent<VisEquipment>();
			if (!(component == null))
			{
				component.SetWeaponTrails(enabled: false);
			}
		}
	}

	private static void TrySyncBodyRotation(Player player)
	{
		try
		{
			Rigidbody rigidbody = ((s_bodyRef != null) ? s_bodyRef(player) : null);
			if (rigidbody != null)
			{
				rigidbody.rotation = player.transform.rotation;
				rigidbody.angularVelocity = Vector3.zero;
			}
		}
		catch
		{
		}
	}

	private static ZDO GetPlayerZDO(Player player)
	{
		if (player == null)
		{
			return null;
		}
		ZNetView component = player.GetComponent<ZNetView>();
		if (!(component != null) || !component.IsValid())
		{
			return null;
		}
		return component.GetZDO();
	}

	private static string GetExternalProfileFromProviders(Player player)
	{
		List<Func<Player, string>> sharedExternalProviderRegistry = GetSharedExternalProviderRegistry();
		for (int i = 0; i < sharedExternalProviderRegistry.Count; i++)
		{
			Func<Player, string> func = sharedExternalProviderRegistry[i];
			if (func == null)
			{
				continue;
			}
			try
			{
				string text = CleanPrefabName(func(player));
				if (!string.IsNullOrEmpty(text) && s_profiles.ContainsKey(text))
				{
					return text;
				}
			}
			catch (Exception arg)
			{
				LogWarning($"External animation profile provider failed: {arg}");
			}
		}
		return "";
	}

	private static void PublishLocalExternalProfile(Player player)
	{
		ZNetView zNetView = ((player != null) ? player.GetComponent<ZNetView>() : null);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return;
		}
		ZDO zDO = zNetView.GetZDO();
		if (zDO != null)
		{
			string externalProfileFromProviders = GetExternalProfileFromProviders(player);
			if (!string.Equals(zDO.GetString("DO_PAS_OffhandProfile_v1"), externalProfileFromProviders, StringComparison.Ordinal))
			{
				zDO.Set("DO_PAS_OffhandProfile_v1", externalProfileFromProviders);
			}
		}
	}

	private static string ResolveExternalProfilePrefabName(Player player)
	{
		if (player == null)
		{
			return "";
		}
		if (player == Player.m_localPlayer)
		{
			string externalProfileFromProviders = GetExternalProfileFromProviders(player);
			if (!string.IsNullOrEmpty(externalProfileFromProviders))
			{
				return externalProfileFromProviders;
			}
		}
		else
		{
			int instanceID = player.GetInstanceID();
			if (s_networkTriggerProfiles.TryGetValue(instanceID, out var value))
			{
				if (Time.time <= value.Value && s_profiles.ContainsKey(value.Key))
				{
					return value.Key;
				}
				s_networkTriggerProfiles.Remove(instanceID);
			}
			ZDO playerZDO = GetPlayerZDO(player);
			if (playerZDO != null)
			{
				string text = CleanPrefabName(playerZDO.GetString("DO_PAS_OffhandProfile_v1"));
				if (!string.IsNullOrEmpty(text) && s_profiles.ContainsKey(text) && string.Equals(GetNetworkItemPrefabName(playerZDO.GetInt(ZDOVars.s_leftItem)), text, StringComparison.OrdinalIgnoreCase))
				{
					return text;
				}
			}
		}
		return "";
	}

	private static string ResolveProfilePrefabName(Player player)
	{
		string text = ResolveExternalProfilePrefabName(player);
		if (!string.IsNullOrEmpty(text))
		{
			return text;
		}
		string text2 = ResolveBaseProfilePrefabName(player, "");
		if (!string.IsNullOrEmpty(text2))
		{
			return text2;
		}
		return ResolveOffhandStateProfilePrefabName(player);
	}

	private static string ResolveBaseProfilePrefabName(Player player, string externalPrefab)
	{
		if (player == null)
		{
			return "";
		}
		string currentWeaponPrefabName = GetCurrentWeaponPrefabName(player);
		if (!string.IsNullOrEmpty(currentWeaponPrefabName))
		{
			if (!(currentWeaponPrefabName != externalPrefab) || !s_profiles.ContainsKey(currentWeaponPrefabName))
			{
				return "";
			}
			return currentWeaponPrefabName;
		}
		string equippedOffhandPrefabName = GetEquippedOffhandPrefabName(player);
		if (string.IsNullOrEmpty(equippedOffhandPrefabName) || !(equippedOffhandPrefabName != externalPrefab) || !s_profiles.ContainsKey(equippedOffhandPrefabName))
		{
			return "";
		}
		return equippedOffhandPrefabName;
	}

	private static string ResolveOffhandStateProfilePrefabName(Player player)
	{
		string equippedOffhandPrefabName = GetEquippedOffhandPrefabName(player);
		if (string.IsNullOrEmpty(equippedOffhandPrefabName) || !s_profiles.TryGetValue(equippedOffhandPrefabName, out var value))
		{
			return "";
		}
		foreach (StateOverrideDef stateOverride in value.StateOverrides)
		{
			if (stateOverride?.CustomClip != null)
			{
				return equippedOffhandPrefabName;
			}
		}
		return "";
	}

	private static WeaponAnimationProfile BuildEffectiveProfile(string basePrefab, string externalPrefab, string offhandStatePrefab)
	{
		s_profiles.TryGetValue(basePrefab, out var value);
		s_profiles.TryGetValue(externalPrefab, out var value2);
		s_profiles.TryGetValue(offhandStatePrefab, out var value3);
		if (value2 == null && (value3 == null || value3 == value))
		{
			return value;
		}
		WeaponAnimationProfile weaponAnimationProfile = value2 ?? value ?? value3;
		if (weaponAnimationProfile == null)
		{
			return null;
		}
		WeaponAnimationProfile weaponAnimationProfile2 = new WeaponAnimationProfile
		{
			WeaponPrefabName = weaponAnimationProfile.WeaponPrefabName
		};
		if (value2 != null)
		{
			foreach (ClipOverrideDef @override in value2.Overrides)
			{
				if (@override?.CustomClip != null)
				{
					weaponAnimationProfile2.Overrides.Add(@override);
				}
			}
		}
		if (value != null)
		{
			foreach (ClipOverrideDef override2 in value.Overrides)
			{
				if (override2 != null && FindOverride(weaponAnimationProfile2, override2.VanillaClipName) == null)
				{
					weaponAnimationProfile2.Overrides.Add(override2);
				}
			}
			weaponAnimationProfile2.MovementOverrides.AddRange(value.MovementOverrides);
			weaponAnimationProfile2.StateOverrides.AddRange(value.StateOverrides);
		}
		if (value3 != null && value3 != value)
		{
			foreach (StateOverrideDef stateOverride in value3.StateOverrides)
			{
				if (!(stateOverride?.CustomClip == null) && FindOverride(weaponAnimationProfile2, stateOverride.VanillaClipName) == null && FindMovementOverride(weaponAnimationProfile2, stateOverride.VanillaClipName) == null && FindStateOverride(weaponAnimationProfile2, stateOverride.VanillaClipName) == null)
				{
					weaponAnimationProfile2.StateOverrides.Add(stateOverride);
				}
			}
		}
		return weaponAnimationProfile2;
	}

	private static string GetNetworkItemPrefabName(int hash)
	{
		if (hash == 0 || ObjectDB.instance == null)
		{
			return "";
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
		if (!(itemPrefab != null))
		{
			return "";
		}
		return CleanPrefabName(itemPrefab.name);
	}

	private static bool IsNetworkWeapon(int hash)
	{
		if (hash == 0 || ObjectDB.instance == null)
		{
			return false;
		}
		GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(hash);
		ItemDrop itemDrop = ((itemPrefab != null) ? itemPrefab.GetComponent<ItemDrop>() : null);
		if (itemDrop != null && itemDrop.m_itemData != null)
		{
			return itemDrop.m_itemData.IsWeapon();
		}
		return false;
	}

	private static string GetCurrentWeaponPrefabName(Player player)
	{
		if (player == null)
		{
			return "";
		}
		if (player != Player.m_localPlayer)
		{
			ZDO playerZDO = GetPlayerZDO(player);
			if (playerZDO == null)
			{
				return "";
			}
			int hash = playerZDO.GetInt(ZDOVars.s_leftItem);
			int hash2 = playerZDO.GetInt(ZDOVars.s_rightItem);
			if (IsNetworkWeapon(hash))
			{
				return GetNetworkItemPrefabName(hash);
			}
			if (IsNetworkWeapon(hash2))
			{
				return GetNetworkItemPrefabName(hash2);
			}
			return "";
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		ItemDrop.ItemData rightItem = player.RightItem;
		ItemDrop.ItemData itemData = null;
		if (leftItem != null && leftItem.IsWeapon())
		{
			itemData = leftItem;
		}
		else if (rightItem != null && rightItem.IsWeapon())
		{
			itemData = rightItem;
		}
		if (!(itemData?.m_dropPrefab != null))
		{
			return "";
		}
		return CleanPrefabName(itemData.m_dropPrefab.name);
	}

	private static string GetEquippedOffhandPrefabName(Player player)
	{
		if (player == null)
		{
			return "";
		}
		if (player != Player.m_localPlayer)
		{
			ZDO playerZDO = GetPlayerZDO(player);
			if (playerZDO == null)
			{
				return "";
			}
			return GetNetworkItemPrefabName(playerZDO.GetInt(ZDOVars.s_leftItem));
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		if (!(leftItem?.m_dropPrefab != null))
		{
			return "";
		}
		return CleanPrefabName(leftItem.m_dropPrefab.name);
	}

	private static PlayerAnimatorState GetStateForPlayer(Player player)
	{
		if (player == null)
		{
			return null;
		}
		s_playerStates.TryGetValue(player.GetInstanceID(), out var value);
		return value;
	}

	private static Dictionary<string, object> GetCurrentAttackAnimationInfoOwner(Player player)
	{
		if (player == null)
		{
			return null;
		}
		SyncSharedProfilesIntoLocalRegistry();
		PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
		if (stateForPlayer == null || stateForPlayer.Animator == null)
		{
			return null;
		}
		UpdateActiveCustomClipState(player, stateForPlayer);
		if (stateForPlayer.CurrentActiveDef?.CustomClip == null)
		{
			return null;
		}
		float num = stateForPlayer.CurrentActiveDef.Speed;
		if (num <= 0f || float.IsNaN(num) || float.IsInfinity(num))
		{
			num = 1f;
		}
		return new Dictionary<string, object>
		{
			["clip"] = stateForPlayer.CurrentActiveDef.CustomClip,
			["normalizedTime"] = stateForPlayer.CurrentActiveNormalizedTime,
			["speed"] = num
		};
	}

	public static bool TryGetCurrentAttackAnimation(Player player, out AnimationClip clip, out float normalizedTime, out float speed)
	{
		clip = null;
		normalizedTime = 0f;
		speed = 1f;
		if (player == null)
		{
			return false;
		}
		Dictionary<string, object> dictionary = null;
		if (IsSystemOwner())
		{
			dictionary = GetCurrentAttackAnimationInfoOwner(player);
		}
		else if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_CurrentAttackAnimation") is Func<Player, Dictionary<string, object>> func)
		{
			dictionary = func(player);
		}
		if (dictionary == null)
		{
			return false;
		}
		if (!dictionary.TryGetValue("clip", out var value) || !(value is AnimationClip animationClip) || animationClip == null)
		{
			return false;
		}
		clip = animationClip;
		if (dictionary.TryGetValue("normalizedTime", out var value2) && value2 is float num)
		{
			normalizedTime = num;
		}
		if (dictionary.TryGetValue("speed", out var value3) && value3 is float num2 && num2 > 0f && !float.IsNaN(num2) && !float.IsInfinity(num2))
		{
			speed = num2;
		}
		return true;
	}

	private static float GetCurrentAnimationSpeedForPlayer(Player player)
	{
		PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
		if (stateForPlayer == null || stateForPlayer.CurrentActiveDef == null)
		{
			return 1f;
		}
		float speed = stateForPlayer.CurrentActiveDef.Speed;
		if (speed <= 0f || float.IsNaN(speed) || float.IsInfinity(speed))
		{
			return 1f;
		}
		return speed;
	}

	private static bool IsUsingActiveCustomClip(Player player)
	{
		PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
		if (stateForPlayer != null)
		{
			return stateForPlayer.CurrentActiveDef != null;
		}
		return false;
	}

	public static int GetExpectedAttackTriggerCount(Player player)
	{
		if (player == null)
		{
			return 1;
		}
		if (!IsSystemOwner())
		{
			if (AppDomain.CurrentDomain.GetData("DO_PlayerAnimationSystem_ExpectedTriggerCount") is Func<Player, int> func)
			{
				return Mathf.Max(1, func(player));
			}
			return 1;
		}
		SyncSharedProfilesIntoLocalRegistry();
		PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
		if (stateForPlayer == null || stateForPlayer.Animator == null)
		{
			return 1;
		}
		UpdateActiveCustomClipState(player, stateForPlayer);
		if (stateForPlayer.CurrentActiveDef?.CustomClip == null)
		{
			return 1;
		}
		AnimationEvent[] events = stateForPlayer.CurrentActiveDef.CustomClip.events;
		if (events == null || events.Length == 0)
		{
			return 1;
		}
		int num = 0;
		foreach (AnimationEvent animationEvent in events)
		{
			if (animationEvent != null && (animationEvent.functionName == "Hit" || animationEvent.functionName == "OnAttackTrigger"))
			{
				num++;
			}
		}
		return Mathf.Max(1, num);
	}

	private static string CleanPrefabName(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return "";
		}
		return prefabName.Replace("(Clone)", "").Trim();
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

	private static bool ShouldBlockPrematureAttackRestart(Player player, bool secondaryAttack)
	{
		if (((!IsSystemOwner() || player == null || player != Player.m_localPlayer) | secondaryAttack) || s_currentAttackRef == null)
		{
			return false;
		}
		PlayerAnimatorState stateForPlayer = GetStateForPlayer(player);
		if (stateForPlayer == null || stateForPlayer.Animator == null || stateForPlayer.OverrideController == null || stateForPlayer.Animator.runtimeAnimatorController != stateForPlayer.OverrideController || string.IsNullOrEmpty(stateForPlayer.CurrentProfileKey))
		{
			return false;
		}
		if (string.IsNullOrEmpty(stateForPlayer.CurrentBaseProfilePrefab) && string.IsNullOrEmpty(stateForPlayer.CurrentExternalProfilePrefab))
		{
			return false;
		}
		Attack attack = s_currentAttackRef(player);
		if (attack == null || attack.IsDone())
		{
			stateForPlayer.LastLoggedPrematureRestartAttack = null;
			return false;
		}
		if (player.InAttack())
		{
			stateForPlayer.LastLoggedPrematureRestartAttack = null;
			return false;
		}
		if (attack.CanStartChainAttack())
		{
			stateForPlayer.LastLoggedPrematureRestartAttack = null;
			return false;
		}
		return true;
	}
}
