using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace Warrior_Glory;

public static class OffhandAttack
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Input = true;
		public const bool Validation = true;
		public const bool Instant = true;
		public const bool Animated = true;
		public const bool Trigger = true;
		public const bool Block = true;
		public const bool Queue = true;
	}

	private sealed class OffhandState
	{
		public Attack CurrentAttack;
		public Attack PreviousAttack;
		public ItemDrop.ItemData Weapon;
		public string PrefabName;
		public float StartTime;
		public float TimeSinceLastAttack = 999f;
		public bool AnimatedActive;
		public float OffhandReloadBlockedUntil;
		public ItemDrop.ItemData OffhandReloadWeapon;
		public bool ExternalProfilePinned;
		public string ExternalProfilePrefabName;
		public bool PendingMainToOffhand;
		public float PendingMainToOffhandExpireTime;
		public string PendingMainToOffhandPrefabName;
		public bool QueuedAttack;
		public float QueuedAttackExpireTime;
		public string QueuedPrefabName;
		public bool TriggerCounterReady;
		public int ExpectedAttackTriggers = 1;
		public int ConsumedAttackTriggers;
	}

	[HarmonyPatch(typeof(ZInput), "ResetKBMButtons")]
	private static class ZInput_ResetKBMButtons_OffhandAttack_Patch
	{
		private static void Postfix(ZInput __instance)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner())
			{
				_zinputInstance = __instance;
				RegisterZInputButton(__instance, "DO_OffhandAttackPrimary", GetPrimaryShortcut(), "<Keyboard>/x");
				RegisterZInputButton(__instance, "DO_OffhandAttackSecondary", GetSecondaryShortcut(), "<Mouse>/backButton");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Player_Update_MainToOffhandBridge_Patch
	{
		private static void Prefix(Player __instance)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner())
			{
				UpdateOffhandReloadOwnership(__instance);
				CaptureConfiguredOffhandInput(__instance);
			}
		}

		private static void Postfix(Player __instance)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner())
			{
				TryReleaseMainToOffhand(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Player), "SetControls")]
	private static class Player_SetControls_OffhandAttack_Patch
	{
		private static void Prefix(Player __instance, ref bool attack, ref bool attackHold, ref bool secondaryAttack, ref bool secondaryAttackHold, ref bool block, ref bool blockHold)
		{
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner() || __instance == null || Player.m_localPlayer != __instance || GetState(__instance) == null)
			{
				return;
			}
			ItemDrop.ItemData leftItem = __instance.LeftItem;
			string prefabName = GetPrefabName(leftItem);
			LogEquippedOffhand(__instance, prefabName);
			if (IsWhitelisted(prefabName) && !IsUiBlockingInput() && _configuredInputBuffered)
			{
				if (Time.unscaledTime > _configuredInputExpireTime)
				{
					_configuredInputBuffered = false;
					_configuredInputExpireTime = 0f;
					_bufferedInputShortcut = KeyboardShortcut.Empty;
					_bufferedInputPrefabName = "";
				}
				else if (!string.Equals(_bufferedInputPrefabName, prefabName, StringComparison.OrdinalIgnoreCase))
				{
					LogInput("Buffered offhand input discarded after offhand item changed | bufferedItem=" + _bufferedInputPrefabName + " | currentItem=" + prefabName);
					_configuredInputBuffered = false;
					_configuredInputExpireTime = 0f;
					_bufferedInputShortcut = KeyboardShortcut.Empty;
					_bufferedInputPrefabName = "";
				}
				else
				{
					_configuredInputBuffered = false;
					_configuredInputExpireTime = 0f;
					KeyboardShortcut bufferedInputShortcut = _bufferedInputShortcut;
					LogInput("Buffered offhand input consumed | key=" + bufferedInputShortcut.ToString() + " | item=" + prefabName);
					_bufferedInputShortcut = KeyboardShortcut.Empty;
					_bufferedInputPrefabName = "";
					TryStartOffhand(__instance, leftItem, prefabName);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UpdateWeaponLoading", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(float)
	})]
	private static class Player_UpdateWeaponLoading_OffhandReload_Patch
	{
		private static bool Prefix(Player __instance, ref ItemDrop.ItemData weapon)
		{
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner())
			{
				return true;
			}
			ClearReloadWeaponRedirect();
			if (__instance == null || Player.m_localPlayer != __instance)
			{
				return true;
			}
			if (!TryGetActiveOffhandReloadWeapon(__instance, out var offhandWeapon))
			{
				return true;
			}
			OffhandState state = GetState(__instance);
			if (state != null)
			{
				if (__instance.InAttack())
				{
					state.OffhandReloadBlockedUntil = Time.time + 0.5f;
					return false;
				}
				if (Time.time < state.OffhandReloadBlockedUntil)
				{
					return false;
				}
			}
			weapon = offhandWeapon;
			if (state != null)
			{
				state.OffhandReloadWeapon = offhandWeapon;
			}
			_redirectReloadWeaponLookup = true;
			_redirectedReloadWeapon = offhandWeapon;
			return true;
		}

		private static Exception Finalizer(Exception __exception)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner())
			{
				ClearReloadWeaponRedirect();
			}
			return __exception;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "UnequipItem", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(bool)
	})]
	private static class Humanoid_UnequipItem_PreserveOffhandLoaded_Patch
	{
		private static void Prefix(Humanoid __instance, ItemDrop.ItemData item, out ItemDrop.ItemData __state)
		{
			__state = null;
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && __instance is Player player && !(Player.m_localPlayer != player) && item != null && item == player.RightItem && TryGetActiveOffhandReloadWeapon(player, out var offhandWeapon) && player.IsWeaponLoaded())
			{
				__state = offhandWeapon;
			}
		}

		private static void Postfix(Humanoid __instance, ItemDrop.ItemData __state)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && __state != null && __instance is Player player && !(Player.m_localPlayer != player) && player.LeftItem == __state && TryGetActiveOffhandReloadWeapon(player, out var offhandWeapon) && offhandWeapon == __state)
			{
				player.SetWeaponLoaded(__state);
				LogBlock("Offhand loaded state preserved after main-hand unequip: " + GetPrefabName(__state));
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetCurrentWeapon")]
	private static class Humanoid_GetCurrentWeapon_OffhandReload_Patch
	{
		[HarmonyPostfix]
		private static void Warrior_Glory_RedirectReloadWeapon(Humanoid __instance, ref ItemDrop.ItemData __result)
		{
			EnsureSharedSystemInitialized();
			if (_redirectReloadWeaponLookup && _redirectedReloadWeapon != null && __instance != null && __instance == Player.m_localPlayer && IsSystemOwner())
			{
				__result = _redirectedReloadWeapon;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "GetCurrentBlocker")]
	private static class Humanoid_GetCurrentBlocker_OffhandAttack_Patch
	{
		private static void Postfix(Humanoid __instance, ref ItemDrop.ItemData __result)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && !(__instance == null) && UsesMainHandBlock(GetPrefabName(__instance.LeftItem)))
			{
				ItemDrop.ItemData rightItem = __instance.RightItem;
				if (rightItem != null)
				{
					__result = rightItem;
				}
				else if (__instance.m_unarmedWeapon != null)
				{
					__result = __instance.m_unarmedWeapon.m_itemData;
				}
				else
				{
					__result = null;
				}
			}
		}
	}

	private struct TooltipPatchState
	{
		public bool Intercepted;
		public ItemDrop.ItemData.ItemType OriginalType;
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
	{
		typeof(ItemDrop.ItemData),
		typeof(int),
		typeof(bool),
		typeof(float),
		typeof(int),
		typeof(bool)
	})]
	private static class ItemData_GetTooltip_OffhandWeapon_Patch
	{
		private static void Prefix(ItemDrop.ItemData item, ref TooltipPatchState __state)
		{
			__state = default;
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && item != null && item.m_shared != null && ShouldShowWeaponTooltip(GetPrefabName(item)))
			{
				__state.Intercepted = true;
				__state.OriginalType = item.m_shared.m_itemType;
				item.m_shared.m_itemType = ItemDrop.ItemData.ItemType.OneHandedWeapon;
			}
		}

		private static void Postfix(ItemDrop.ItemData item, TooltipPatchState __state)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && __state.Intercepted && item != null && item.m_shared != null)
			{
				item.m_shared.m_itemType = __state.OriginalType;
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "SetupAnimationState")]
	private static class Humanoid_SetupAnimationState_OffhandVisual_Patch
	{
		private static void Postfix(Humanoid __instance)
		{
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner() || __instance == null)
			{
				return;
			}
			ItemDrop.ItemData leftItem = __instance.LeftItem;
			ItemDrop.ItemData rightItem = __instance.RightItem;
			string prefabName = GetPrefabName(leftItem);
			if (!IsWhitelisted(prefabName))
			{
				return;
			}
			EnsureRefs();
			if (_setAnimationStateMethod == null)
			{
				LogBlock("SetupAnimationState visual patch failed: SetAnimationState method not found.");
				return;
			}
			ItemDrop.ItemData.AnimationState animationState = ItemDrop.ItemData.AnimationState.Unarmed;
			if (rightItem != null && rightItem.m_shared != null)
			{
				animationState = rightItem.m_shared.m_animationState;
				LogBlock("AnimationState redirected from offhand shield-item to right hand: " + prefabName + " -> " + animationState);
			}
			else
			{
				LogBlock("AnimationState redirected from offhand shield-item to fallback Unarmed: " + prefabName);
			}
			_setAnimationStateMethod.Invoke(__instance, new object[1] { animationState });
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack", new Type[]
	{
		typeof(Character),
		typeof(bool)
	})]
	private static class Humanoid_StartAttack_OffhandBlock_Patch
	{
		private static bool Prefix(Humanoid __instance, ref bool __result, out bool __state)
		{
			__state = false;
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner())
			{
				return true;
			}
			if (__instance == null)
			{
				return true;
			}
			if (IsAnimatedOffhandActive(__instance) && (!(__instance is Player player) || !TryReleaseOffhandForMainAttack(player)))
			{
				__result = false;
				LogBlock("Main hand StartAttack blocked while animated offhand is active.");
				return false;
			}
			if (__instance is Player player2 && Player.m_localPlayer == player2)
			{
				OffhandState state = GetState(player2);
				if (state != null && state.ExternalProfilePinned)
				{
					CancelPinnedExternalProfile(player2);
					__result = false;
					LogBlock("Main hand StartAttack consumed after pinned offhand profile cancel.");
					return false;
				}
				if (TryGetActiveOffhandReloadWeapon(player2, out var _))
				{
					CancelVanillaReloadAction(player2);
					__state = true;
				}
			}
			return true;
		}

		private static void Postfix(Humanoid __instance, bool __result, bool __state)
		{
			EnsureSharedSystemInitialized();
			if (IsSystemOwner() && __state && __result && __instance is Player player && !(Player.m_localPlayer != player))
			{
				OffhandState state = GetState(player);
				if (state != null)
				{
					state.OffhandReloadBlockedUntil = Time.time + 0.5f;
					LogBlock("Offhand reload interrupted by successful main-hand attack | resumeDelayAfterAttack=" + 0.5f.ToString("0.###"));
				}
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "CustomFixedUpdate")]
	private static class Humanoid_CustomFixedUpdate_OffhandUpdate_Patch
	{
		[HarmonyPostfix]
		private static void Warrior_Glory_UpdateLocalOffhand(Humanoid __instance, float fixedDeltaTime)
		{
			EnsureSharedSystemInitialized();
			if (__instance is Player player && player != null && player == Player.m_localPlayer && IsSystemOwner())
			{
				UpdateOffhandAttack(player, fixedDeltaTime);
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "OnAttackTrigger")]
	private static class Humanoid_OnAttackTrigger_OffhandAttack_Patch
	{
		private static bool Prefix(Humanoid __instance)
		{
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner())
			{
				return true;
			}
			if (__instance == null)
			{
				return true;
			}
			OffhandState state = GetState(__instance);
			if (state == null || !state.AnimatedActive || state.CurrentAttack == null)
			{
				return true;
			}
			InitializeTriggerCounterIfNeeded(__instance, state);
			if (state.ConsumedAttackTriggers >= state.ExpectedAttackTriggers)
			{
				LogTrigger("Duplicate/extra OnAttackTrigger ignored: " + state.PrefabName + " consumed=" + state.ConsumedAttackTriggers + "/" + state.ExpectedAttackTriggers);
				return false;
			}
			state.ConsumedAttackTriggers++;
			LogTrigger("OnAttackTrigger routed to offhand attack: " + state.PrefabName + " consumed=" + state.ConsumedAttackTriggers + "/" + state.ExpectedAttackTriggers);
			state.CurrentAttack.OnAttackTrigger();
			return false;
		}
	}

	[HarmonyPatch(typeof(Humanoid), "OnWeaponTrailStart")]
	private static class Humanoid_OnWeaponTrailStart_OffhandAttack_Patch
	{
		private static bool Prefix(Humanoid __instance)
		{
			EnsureSharedSystemInitialized();
			if (!IsSystemOwner())
			{
				return true;
			}
			if (__instance == null)
			{
				return true;
			}
			OffhandState state = GetState(__instance);
			if (state == null || !state.AnimatedActive || state.CurrentAttack == null)
			{
				return true;
			}
			LogTrigger("OnWeaponTrailStart routed to offhand attack: " + state.PrefabName);
			state.CurrentAttack.OnTrailStart();
			return false;
		}
	}

	private const string LocalSystemId = "Warrior_Glory";
	private const string SystemPrefix = "WG";
	private const string LogPrefix = "[WG:OffhandAttack]";
	private const string SharedOwnerKey = "DO_OffhandAttack_Owner";
	private const string SharedMainHandRegistryKey = "DO_OffhandAttack_MainHandBlockPrefabs";
	private const string SharedOffHandRegistryKey = "DO_OffhandAttack_OffHandBlockPrefabs";
	private const string SharedInputConfigRegistryKey = "DO_OffhandAttack_InputConfigs";
	private const string SharedPrimaryShortcutKey = "DO_OffhandAttack_PrimaryShortcut";
	private const string SharedSecondaryShortcutKey = "DO_OffhandAttack_SecondaryShortcut";
	private const string SharedConfigSyncGuardKey = "DO_OffhandAttack_ConfigSyncInProgress";
	private const string SharedOwnerInputRefreshApiKey = "DO_OffhandAttack_OwnerInputRefresh";
	private const string PrimaryInputActionName = "DO_OffhandAttackPrimary";
	private const string SecondaryInputActionName = "DO_OffhandAttackSecondary";
	private static ConfigEntry<KeyboardShortcut> s_offhandAttackPrimaryKey;
	private static ConfigEntry<KeyboardShortcut> s_offhandAttackSecondaryKey;
	private static bool _sharedSystemInitialized;
	private static bool _localDefinitionsRegistered;
	private static bool _localInputConfigsRegistered;
	private static readonly HashSet<string> LocalMainHandBlockPrefabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"OffhandThrowingKnifeBronze_DO", "OffhandThrowingKnifeFlint_DO", "OffhandThrowingKnifeSilver_DO", "OffhandThrowingShurikenBlackmetal_DO", "OffhandThrowingShurikenFlametal_DO", "OffhandThrowingShurikenIron_DO", "OffhandThrowingJavelinBlackmetal_DO", "OffhandThrowingJavelinBloodgold_DO", "OffhandThrowingJavelinFlametal_DO", "OffhandThrowingJavelinIron_DO",
		"OffhandThrowingJavelinSilver_DO", "OffhandThrowingJavelinWood_DO"
	};
	private static readonly HashSet<string> LocalOffHandBlockPrefabs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
	private const float MaxAnimatedLifetime = 4f;
	private const float QueuedAttackLifetime = 0.35f;
	private const float MainToOffhandQueueLifetime = 0.75f;
	private const float OffhandReloadResumeDelay = 0.5f;
	private const float ConfiguredInputBufferLifetime = 0.25f;
	private static string _lastEquipmentSignature = "";
	private static string _lastBlockSourceSignature = "";
	private static bool _configuredInputBuffered;
	private static float _configuredInputExpireTime;
	private static KeyboardShortcut _bufferedInputShortcut = KeyboardShortcut.Empty;
	private static string _bufferedInputPrefabName = "";
	private static float _nextFailLogTime;
	private static float _nextEquipLogTime;
	private static bool _refsReady;
	private static AccessTools.FieldRef<Character, Rigidbody> _bodyRef;
	private static AccessTools.FieldRef<Character, ZSyncAnimation> _zanimRef;
	private static AccessTools.FieldRef<Character, CharacterAnimEvent> _animEventRef;
	private static AccessTools.FieldRef<Humanoid, VisEquipment> _visEquipmentRef;
	private static AccessTools.FieldRef<Humanoid, Attack> _currentAttackRef;
	private static AccessTools.FieldRef<Humanoid, bool> _currentAttackIsSecondaryRef;
	private static MethodInfo _setAnimationStateMethod;
	private static MethodInfo _zinputAddButtonMethod;
	private static MethodInfo _cancelReloadActionMethod;
	[ThreadStatic]
	private static bool _redirectReloadWeaponLookup;
	[ThreadStatic]
	private static ItemDrop.ItemData _redirectedReloadWeapon;
	private static ZInput _zinputInstance;
	private static readonly Dictionary<Humanoid, OffhandState> States = new Dictionary<Humanoid, OffhandState>();
	public static void BindConfig(ConfigFile config)
	{
		if (config == null)
		{
			Log("BindConfig skipped: ConfigFile is null.");
			return;
		}
		s_offhandAttackPrimaryKey = config.Bind("General", "Offhand Attack Primary Key", new KeyboardShortcut(KeyCode.Mouse1, KeyCode.LeftAlt), "Primary key used to perform an offhand attack.");
		s_offhandAttackSecondaryKey = config.Bind("General", "Offhand Attack Secondary Key", new KeyboardShortcut(KeyCode.Mouse3), "Secondary key used to perform an offhand attack. Set to None to disable.");
		s_offhandAttackPrimaryKey.SettingChanged -= OnOffhandInputConfigChanged;
		s_offhandAttackPrimaryKey.SettingChanged += OnOffhandInputConfigChanged;
		s_offhandAttackSecondaryKey.SettingChanged -= OnOffhandInputConfigChanged;
		s_offhandAttackSecondaryKey.SettingChanged += OnOffhandInputConfigChanged;
		EnsureSharedSystemInitialized();
		RegisterLocalInputConfigsIntoSharedRegistry();
		if (IsSystemOwner())
		{
			PublishOwnerInputConfigAsSharedValue();
			AppDomain.CurrentDomain.SetData("DO_OffhandAttack_OwnerInputRefresh", new Action(RefreshZInputBindings));
			PlayerAnimationSystem.ResolveExternalAnimationProfile = GetAnimatedOffhandPrefabName;
		}
		else
		{
			SynchronizeLocalInputConfigFromSharedValue();
		}
	}

	public static void Initialize()
	{
		EnsureSharedSystemInitialized();
	}

	private static HashSet<string> GetSharedMainHandBlockPrefabs()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_MainHandBlockPrefabs") is HashSet<string> result)
		{
			return result;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		AppDomain.CurrentDomain.SetData("DO_OffhandAttack_MainHandBlockPrefabs", hashSet);
		return hashSet;
	}

	private static HashSet<string> GetSharedOffHandBlockPrefabs()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_OffHandBlockPrefabs") is HashSet<string> result)
		{
			return result;
		}
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		AppDomain.CurrentDomain.SetData("DO_OffhandAttack_OffHandBlockPrefabs", hashSet);
		return hashSet;
	}

	private static Dictionary<string, ConfigEntry<KeyboardShortcut>> GetSharedInputConfigRegistry()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_InputConfigs") is Dictionary<string, ConfigEntry<KeyboardShortcut>> result)
		{
			return result;
		}
		Dictionary<string, ConfigEntry<KeyboardShortcut>> dictionary = new Dictionary<string, ConfigEntry<KeyboardShortcut>>(StringComparer.Ordinal);
		AppDomain.CurrentDomain.SetData("DO_OffhandAttack_InputConfigs", dictionary);
		return dictionary;
	}

	private static void RegisterLocalDefinitionsIntoSharedRegistry()
	{
		if (_localDefinitionsRegistered)
		{
			return;
		}
		_localDefinitionsRegistered = true;
		HashSet<string> sharedMainHandBlockPrefabs = GetSharedMainHandBlockPrefabs();
		HashSet<string> sharedOffHandBlockPrefabs = GetSharedOffHandBlockPrefabs();
		foreach (string localMainHandBlockPrefab in LocalMainHandBlockPrefabs)
		{
			if (!string.IsNullOrWhiteSpace(localMainHandBlockPrefab))
			{
				sharedMainHandBlockPrefabs.Add(localMainHandBlockPrefab);
			}
		}
		foreach (string localOffHandBlockPrefab in LocalOffHandBlockPrefabs)
		{
			if (!string.IsNullOrWhiteSpace(localOffHandBlockPrefab))
			{
				sharedOffHandBlockPrefabs.Add(localOffHandBlockPrefab);
			}
		}
		Log("Registered local OffhandAttack defs into shared registry | localSystem=Warrior_Glory | localMainHand=" + LocalMainHandBlockPrefabs.Count + " | localOffHand=" + LocalOffHandBlockPrefabs.Count + " | sharedMainHand=" + sharedMainHandBlockPrefabs.Count + " | sharedOffHand=" + sharedOffHandBlockPrefabs.Count);
	}

	private static void TryClaimSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_Owner") is string text && !string.IsNullOrWhiteSpace(text))
		{
			Log("OffhandAttack owner already exists: " + text + ". Local system is follower: Warrior_Glory");
			return;
		}
		AppDomain.CurrentDomain.SetData("DO_OffhandAttack_Owner", "Warrior_Glory");
		Log("OffhandAttack owner claimed by: Warrior_Glory");
	}

	private static bool IsSystemOwner()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_Owner") is string text)
		{
			return text == "Warrior_Glory";
		}
		return false;
	}

	private static void EnsureSharedSystemInitialized()
	{
		if (!_sharedSystemInitialized)
		{
			_sharedSystemInitialized = true;
			RegisterLocalDefinitionsIntoSharedRegistry();
			TryClaimSystemOwner();
			Log("OffhandAttack shared system initialized | localSystem=Warrior_Glory | role=" + (IsSystemOwner() ? "OWNER" : "FOLLOWER"));
		}
		else
		{
			RegisterLocalDefinitionsIntoSharedRegistry();
		}
	}

	private static string GetPrimaryConfigRegistryKey()
	{
		return "Warrior_Glory|Primary";
	}

	private static string GetSecondaryConfigRegistryKey()
	{
		return "Warrior_Glory|Secondary";
	}

	private static void RegisterLocalInputConfigsIntoSharedRegistry()
	{
		if (!_localInputConfigsRegistered && s_offhandAttackPrimaryKey != null && s_offhandAttackSecondaryKey != null)
		{
			Dictionary<string, ConfigEntry<KeyboardShortcut>> sharedInputConfigRegistry = GetSharedInputConfigRegistry();
			sharedInputConfigRegistry[GetPrimaryConfigRegistryKey()] = s_offhandAttackPrimaryKey;
			sharedInputConfigRegistry[GetSecondaryConfigRegistryKey()] = s_offhandAttackSecondaryKey;
			_localInputConfigsRegistered = true;
			LogInput("Registered local input config entries in shared registry | localSystem=Warrior_Glory | entries=" + sharedInputConfigRegistry.Count);
		}
	}

	private static bool IsConfigSyncInProgress()
	{
		object data = AppDomain.CurrentDomain.GetData("DO_OffhandAttack_ConfigSyncInProgress");
		bool flag = default;
		int num;
		if (data is bool)
		{
			flag = (bool)data;
			num = 1;
		}
		else
		{
			num = 0;
		}
		return (byte)((uint)num & (flag ? 1u : 0u)) != 0;
	}

	private static void SetConfigSyncInProgress(bool value)
	{
		AppDomain.CurrentDomain.SetData("DO_OffhandAttack_ConfigSyncInProgress", value);
	}

	private static bool TryGetSharedShortcut(string key, out KeyboardShortcut shortcut)
	{
		if (AppDomain.CurrentDomain.GetData(key) is KeyboardShortcut keyboardShortcut)
		{
			shortcut = keyboardShortcut;
			return true;
		}
		shortcut = KeyboardShortcut.Empty;
		return false;
	}

	private static void SetSharedShortcut(string key, KeyboardShortcut shortcut)
	{
		AppDomain.CurrentDomain.SetData(key, shortcut);
	}

	private static void PublishOwnerInputConfigAsSharedValue()
	{
		if (IsSystemOwner())
		{
			KeyboardShortcut primary = ((s_offhandAttackPrimaryKey != null) ? s_offhandAttackPrimaryKey.Value : new KeyboardShortcut(KeyCode.Mouse1, KeyCode.LeftAlt));
			KeyboardShortcut secondary = ((s_offhandAttackSecondaryKey != null) ? s_offhandAttackSecondaryKey.Value : new KeyboardShortcut(KeyCode.Mouse3));
			SynchronizeAllRegisteredInputConfigs(primary, secondary);
		}
	}

	private static void SynchronizeLocalInputConfigFromSharedValue()
	{
		if (s_offhandAttackPrimaryKey == null || s_offhandAttackSecondaryKey == null)
		{
			return;
		}
		bool flag = TryGetSharedShortcut("DO_OffhandAttack_PrimaryShortcut", out var shortcut);
		bool flag2 = TryGetSharedShortcut("DO_OffhandAttack_SecondaryShortcut", out var shortcut2);
		if ((!flag && !flag2) || IsConfigSyncInProgress())
		{
			return;
		}
		SetConfigSyncInProgress(value: true);
		try
		{
			if (flag && !s_offhandAttackPrimaryKey.Value.Equals(shortcut))
			{
				s_offhandAttackPrimaryKey.Value = shortcut;
			}
			if (flag2 && !s_offhandAttackSecondaryKey.Value.Equals(shortcut2))
			{
				s_offhandAttackSecondaryKey.Value = shortcut2;
			}
		}
		finally
		{
			SetConfigSyncInProgress(value: false);
		}
	}

	private static void SynchronizeAllRegisteredInputConfigs(KeyboardShortcut primary, KeyboardShortcut secondary)
	{
		SetSharedShortcut("DO_OffhandAttack_PrimaryShortcut", primary);
		SetSharedShortcut("DO_OffhandAttack_SecondaryShortcut", secondary);
		Dictionary<string, ConfigEntry<KeyboardShortcut>> sharedInputConfigRegistry = GetSharedInputConfigRegistry();
		if (IsConfigSyncInProgress())
		{
			return;
		}
		SetConfigSyncInProgress(value: true);
		try
		{
			foreach (KeyValuePair<string, ConfigEntry<KeyboardShortcut>> item in sharedInputConfigRegistry)
			{
				ConfigEntry<KeyboardShortcut> value = item.Value;
				if (value != null)
				{
					KeyboardShortcut keyboardShortcut = (item.Key.EndsWith("|Primary", StringComparison.Ordinal) ? primary : secondary);
					if (!value.Value.Equals(keyboardShortcut))
					{
						value.Value = keyboardShortcut;
					}
				}
			}
		}
		finally
		{
			SetConfigSyncInProgress(value: false);
		}
	}

	private static void SynchronizeChangedInputConfig(ConfigEntry<KeyboardShortcut> changedEntry)
	{
		if (changedEntry != null && !IsConfigSyncInProgress())
		{
			KeyboardShortcut primary = GetPrimaryShortcut();
			KeyboardShortcut secondary = GetSecondaryShortcut();
			if (changedEntry == s_offhandAttackPrimaryKey)
			{
				primary = changedEntry.Value;
			}
			else if (changedEntry == s_offhandAttackSecondaryKey)
			{
				secondary = changedEntry.Value;
			}
			SynchronizeAllRegisteredInputConfigs(primary, secondary);
			InvokeOwnerInputRefresh();
		}
	}

	private static void InvokeOwnerInputRefresh()
	{
		if (AppDomain.CurrentDomain.GetData("DO_OffhandAttack_OwnerInputRefresh") is Action action)
		{
			try
			{
				action();
			}
			catch (Exception ex)
			{
				LogInput("Owner input refresh failed: " + ex.Message);
			}
		}
	}

	private static void EnsureRefs()
	{
		if (!_refsReady)
		{
			_refsReady = true;
			_bodyRef = AccessTools.FieldRefAccess<Character, Rigidbody>("m_body");
			_zanimRef = AccessTools.FieldRefAccess<Character, ZSyncAnimation>("m_zanim");
			_animEventRef = AccessTools.FieldRefAccess<Character, CharacterAnimEvent>("m_animEvent");
			_visEquipmentRef = AccessTools.FieldRefAccess<Humanoid, VisEquipment>("m_visEquipment");
			_currentAttackRef = AccessTools.FieldRefAccess<Humanoid, Attack>("m_currentAttack");
			_currentAttackIsSecondaryRef = AccessTools.FieldRefAccess<Humanoid, bool>("m_currentAttackIsSecondary");
			_setAnimationStateMethod = AccessTools.Method(typeof(Humanoid), "SetAnimationState");
			_cancelReloadActionMethod = AccessTools.Method(typeof(Player), "CancelReloadAction");
			_zinputAddButtonMethod = AccessTools.Method(typeof(ZInput), "AddButton", new Type[7]
			{
				typeof(string),
				typeof(string),
				typeof(bool),
				typeof(bool),
				typeof(bool),
				typeof(float),
				typeof(float)
			});
			Log("Reflection refs initialized.");
		}
	}

	private static OffhandState GetState(Humanoid humanoid)
	{
		if (humanoid == null)
		{
			return null;
		}
		if (!States.TryGetValue(humanoid, out var value))
		{
			value = new OffhandState();
			States[humanoid] = value;
		}
		return value;
	}

	private static void Log(string message)
	{
	}

	private static void LogInput(string message)
	{
	}

	private static void LogValidation(string message)
	{
	}

	private static void LogInstant(string message)
	{
	}

	private static void LogAnimated(string message)
	{
	}

	private static void LogTrigger(string message)
	{
	}

	private static void LogBlock(string message)
	{
	}

	private static void LogQueue(string message)
	{
	}

	private static void LogFailThrottled(string reason)
	{
	}

	private static void OnOffhandInputConfigChanged(object sender, EventArgs eventArgs)
	{
		if (!IsConfigSyncInProgress())
		{
			SynchronizeChangedInputConfig(sender as ConfigEntry<KeyboardShortcut>);
		}
	}

	private static KeyboardShortcut GetPrimaryShortcut()
	{
		if (TryGetSharedShortcut("DO_OffhandAttack_PrimaryShortcut", out var shortcut))
		{
			return shortcut;
		}
		if (s_offhandAttackPrimaryKey == null)
		{
			return new KeyboardShortcut(KeyCode.Mouse1, KeyCode.LeftAlt);
		}
		return s_offhandAttackPrimaryKey.Value;
	}

	private static KeyboardShortcut GetSecondaryShortcut()
	{
		if (TryGetSharedShortcut("DO_OffhandAttack_SecondaryShortcut", out var shortcut))
		{
			return shortcut;
		}
		if (s_offhandAttackSecondaryKey == null)
		{
			return new KeyboardShortcut(KeyCode.Mouse3);
		}
		return s_offhandAttackSecondaryKey.Value;
	}

	private static bool AreShortcutModifiersHeld(KeyboardShortcut shortcut)
	{
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			if (!ZInput.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}

	private static string GetZInputPath(KeyboardShortcut shortcut, string fallbackPath)
	{
		KeyCode mainKey = shortcut.MainKey;
		switch (mainKey)
		{
		case KeyCode.None:
			return "";
		case KeyCode.Mouse0:
			return "<Mouse>/leftButton";
		case KeyCode.Mouse1:
			return "<Mouse>/rightButton";
		case KeyCode.Mouse2:
			return "<Mouse>/middleButton";
		case KeyCode.Mouse3:
			return "<Mouse>/backButton";
		case KeyCode.Mouse4:
			return "<Mouse>/forwardButton";
		case KeyCode.Space:
			return "<Keyboard>/space";
		case KeyCode.Return:
		case KeyCode.KeypadEnter:
			return "<Keyboard>/enter";
		case KeyCode.Escape:
			return "<Keyboard>/escape";
		case KeyCode.Tab:
			return "<Keyboard>/tab";
		case KeyCode.Backspace:
			return "<Keyboard>/backspace";
		case KeyCode.Delete:
			return "<Keyboard>/delete";
		case KeyCode.Insert:
			return "<Keyboard>/insert";
		case KeyCode.Home:
			return "<Keyboard>/home";
		case KeyCode.End:
			return "<Keyboard>/end";
		case KeyCode.PageUp:
			return "<Keyboard>/pageUp";
		case KeyCode.PageDown:
			return "<Keyboard>/pageDown";
		case KeyCode.UpArrow:
			return "<Keyboard>/upArrow";
		case KeyCode.DownArrow:
			return "<Keyboard>/downArrow";
		case KeyCode.LeftArrow:
			return "<Keyboard>/leftArrow";
		case KeyCode.RightArrow:
			return "<Keyboard>/rightArrow";
		case KeyCode.LeftShift:
			return "<Keyboard>/leftShift";
		case KeyCode.RightShift:
			return "<Keyboard>/rightShift";
		case KeyCode.LeftControl:
			return "<Keyboard>/leftCtrl";
		case KeyCode.RightControl:
			return "<Keyboard>/rightCtrl";
		case KeyCode.LeftAlt:
			return "<Keyboard>/leftAlt";
		case KeyCode.RightAlt:
			return "<Keyboard>/rightAlt";
		case KeyCode.Alpha0:
			return "<Keyboard>/0";
		case KeyCode.Alpha1:
			return "<Keyboard>/1";
		case KeyCode.Alpha2:
			return "<Keyboard>/2";
		case KeyCode.Alpha3:
			return "<Keyboard>/3";
		case KeyCode.Alpha4:
			return "<Keyboard>/4";
		case KeyCode.Alpha5:
			return "<Keyboard>/5";
		case KeyCode.Alpha6:
			return "<Keyboard>/6";
		case KeyCode.Alpha7:
			return "<Keyboard>/7";
		case KeyCode.Alpha8:
			return "<Keyboard>/8";
		case KeyCode.Alpha9:
			return "<Keyboard>/9";
		default:
		{
			string text = mainKey.ToString();
			if (text.Length == 1)
			{
				return "<Keyboard>/" + text.ToLowerInvariant();
			}
			if (mainKey >= KeyCode.F1 && mainKey <= KeyCode.F15)
			{
				return "<Keyboard>/" + text.ToLowerInvariant();
			}
			if (!string.IsNullOrEmpty(fallbackPath))
			{
				return fallbackPath;
			}
			return "";
		}
		}
	}

	private static void RefreshZInputButton(ZInput zinput, string actionName, KeyboardShortcut shortcut, string fallbackPath)
	{
		if (zinput == null)
		{
			return;
		}
		ZInput.ButtonDef buttonDef = zinput.GetButtonDef(actionName);
		if (buttonDef == null)
		{
			RegisterZInputButton(zinput, actionName, shortcut, fallbackPath);
			return;
		}
		string zInputPath = GetZInputPath(shortcut, fallbackPath);
		KeyboardShortcut keyboardShortcut;
		if (string.IsNullOrEmpty(zInputPath))
		{
			object obj = AccessTools.Property(typeof(ZInput.ButtonDef), "ButtonAction")?.GetValue(buttonDef);
			if (obj != null)
			{
				AccessTools.Method(obj.GetType(), "Disable")?.Invoke(obj, null);
			}
			buttonDef.ResetState();
			keyboardShortcut = shortcut;
			LogInput("ZInput action disabled live | action=" + actionName + " | key=" + keyboardShortcut.ToString());
			return;
		}
		buttonDef.Rebind(zInputPath);
		buttonDef.ResetState();
		string[] array = new string[6] { "ZInput action rebound live | action=", actionName, " | key=", null, null, null };
		keyboardShortcut = shortcut;
		array[3] = keyboardShortcut.ToString();
		array[4] = " | path=";
		array[5] = zInputPath;
		LogInput(string.Concat(array));
	}

	private static void RefreshZInputBindings()
	{
		EnsureSharedSystemInitialized();
		if (IsSystemOwner())
		{
			if (_zinputInstance == null)
			{
				LogInput("Live ZInput refresh postponed: ZInput instance is not ready.");
				return;
			}
			_configuredInputBuffered = false;
			_configuredInputExpireTime = 0f;
			_bufferedInputShortcut = KeyboardShortcut.Empty;
			_bufferedInputPrefabName = "";
			RefreshZInputButton(_zinputInstance, "DO_OffhandAttackPrimary", GetPrimaryShortcut(), "<Keyboard>/x");
			RefreshZInputButton(_zinputInstance, "DO_OffhandAttackSecondary", GetSecondaryShortcut(), "<Mouse>/backButton");
		}
	}

	private static void RegisterZInputButton(ZInput zinput, string actionName, KeyboardShortcut shortcut, string fallbackPath)
	{
		if (zinput == null || string.IsNullOrEmpty(actionName) || zinput.GetButtonDef(actionName) != null)
		{
			return;
		}
		EnsureRefs();
		if (_zinputAddButtonMethod == null)
		{
			LogInput("ZInput registration failed | action=" + actionName + " | reason=AddButton method not found");
			return;
		}
		string zInputPath = GetZInputPath(shortcut, fallbackPath);
		KeyboardShortcut keyboardShortcut;
		if (string.IsNullOrEmpty(zInputPath))
		{
			keyboardShortcut = shortcut;
			LogInput("ZInput action disabled | action=" + actionName + " | key=" + keyboardShortcut.ToString());
			return;
		}
		_zinputAddButtonMethod.Invoke(zinput, new object[7] { actionName, zInputPath, false, false, false, 0f, 0f });
		string[] array = new string[6] { "ZInput action registered | action=", actionName, " | key=", null, null, null };
		keyboardShortcut = shortcut;
		array[3] = keyboardShortcut.ToString();
		array[4] = " | path=";
		array[5] = zInputPath;
		LogInput(string.Concat(array));
	}

	private static void CaptureConfiguredOffhandInput(Player player)
	{
		if (player == null || Player.m_localPlayer != player)
		{
			return;
		}
		string prefabName = GetPrefabName(player.LeftItem);
		if (IsWhitelisted(prefabName) && !IsUiBlockingInput())
		{
			KeyboardShortcut primaryShortcut = GetPrimaryShortcut();
			KeyboardShortcut secondaryShortcut = GetSecondaryShortcut();
			bool flag = ZInput.GetButtonDown("DO_OffhandAttackPrimary") && AreShortcutModifiersHeld(primaryShortcut);
			bool flag2 = ZInput.GetButtonDown("DO_OffhandAttackSecondary") && AreShortcutModifiersHeld(secondaryShortcut);
			if ((flag || flag2) && !_configuredInputBuffered)
			{
				KeyboardShortcut keyboardShortcut = (flag ? primaryShortcut : secondaryShortcut);
				_configuredInputBuffered = true;
				_configuredInputExpireTime = Time.unscaledTime + 0.25f;
				_bufferedInputShortcut = keyboardShortcut;
				_bufferedInputPrefabName = prefabName;
				string[] array = new string[6]
				{
					"Configured offhand input captured | action=",
					flag ? "DO_OffhandAttackPrimary" : "DO_OffhandAttackSecondary",
					" | key=",
					null,
					null,
					null
				};
				KeyboardShortcut keyboardShortcut2 = keyboardShortcut;
				array[3] = keyboardShortcut2.ToString();
				array[4] = " | item=";
				array[5] = prefabName;
				LogInput(string.Concat(array));
			}
		}
	}

	private static void InitializeTriggerCounterIfNeeded(Humanoid humanoid, OffhandState state)
	{
		if (state != null && !state.TriggerCounterReady)
		{
			state.TriggerCounterReady = true;
			state.ExpectedAttackTriggers = 1;
			if (humanoid is Player player)
			{
				state.ExpectedAttackTriggers = Mathf.Max(1, PlayerAnimationSystem.GetExpectedAttackTriggerCount(player));
			}
			state.ConsumedAttackTriggers = 0;
			LogTrigger("Trigger counter initialized: " + state.PrefabName + " expected=" + state.ExpectedAttackTriggers);
		}
	}

	private static bool RequiresReload(ItemDrop.ItemData item)
	{
		if (item?.m_shared?.m_attack != null)
		{
			return item.m_shared.m_attack.m_requiresReload;
		}
		return false;
	}

	private static bool TryGetSupportedOffhandReloadWeapon(Player player, out ItemDrop.ItemData offhandWeapon)
	{
		offhandWeapon = null;
		if (player == null)
		{
			return false;
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		if (!IsWhitelisted(GetPrefabName(leftItem)))
		{
			return false;
		}
		if (!RequiresReload(leftItem))
		{
			return false;
		}
		offhandWeapon = leftItem;
		return true;
	}

	private static bool TryGetActiveOffhandReloadWeapon(Player player, out ItemDrop.ItemData offhandWeapon)
	{
		offhandWeapon = null;
		if (!TryGetSupportedOffhandReloadWeapon(player, out var offhandWeapon2))
		{
			return false;
		}
		if (RequiresReload(player.RightItem))
		{
			return false;
		}
		offhandWeapon = offhandWeapon2;
		return true;
	}

	private static void CancelVanillaReloadAction(Player player)
	{
		if (!(player == null))
		{
			EnsureRefs();
			if (_cancelReloadActionMethod == null)
			{
				LogFailThrottled("CancelReloadAction method was not found.");
			}
			else
			{
				_cancelReloadActionMethod.Invoke(player, null);
			}
		}
	}

	private static void UpdateOffhandReloadOwnership(Player player)
	{
		if (player == null)
		{
			return;
		}
		OffhandState state = GetState(player);
		if (state == null || state.OffhandReloadWeapon == null)
		{
			return;
		}
		if (player.LeftItem == state.OffhandReloadWeapon)
		{
			if (player.IsWeaponLoaded())
			{
				state.OffhandReloadWeapon = null;
			}
			return;
		}
		string prefabName = GetPrefabName(state.OffhandReloadWeapon);
		string prefabName2 = GetPrefabName(player.LeftItem);
		CancelVanillaReloadAction(player);
		ClearReloadWeaponRedirect();
		state.OffhandReloadWeapon = null;
		state.OffhandReloadBlockedUntil = 0f;
		LogBlock("Offhand reload cancelled after offhand item change | previous=" + prefabName + " | current=" + prefabName2);
	}

	private static void ClearReloadWeaponRedirect()
	{
		_redirectReloadWeaponLookup = false;
		_redirectedReloadWeapon = null;
	}

	private static void TryStartOffhand(Player player, ItemDrop.ItemData leftItem, string prefabName)
	{
		if (player == null)
		{
			LogFailThrottled("player is null");
			return;
		}
		if (leftItem == null)
		{
			LogFailThrottled("leftItem is null");
			return;
		}
		Attack attack = leftItem.m_shared?.m_attack;
		if (attack == null)
		{
			LogFailThrottled(prefabName + " has no m_shared.m_attack");
		}
		else if (attack.m_requiresReload && RequiresReload(player.RightItem))
		{
			LogFailThrottled("offhand reload attack blocked because the main-hand weapon also requires reload: " + prefabName);
		}
		else if (string.IsNullOrEmpty(attack.m_attackAnimation))
		{
			TryInstantOffhand(player, leftItem, attack, prefabName);
		}
		else
		{
			TryAnimatedOffhand(player, leftItem, attack, prefabName);
		}
	}

	private static void TryInstantOffhand(Player player, ItemDrop.ItemData leftItem, Attack sourceAttack, string prefabName)
	{
		if (!ValidateInstant(player))
		{
			return;
		}
		EnsureRefs();
		Rigidbody rigidbody = _bodyRef(player);
		VisEquipment visEquipment = _visEquipmentRef(player);
		if (rigidbody == null)
		{
			LogFailThrottled("instant failed: body is null");
			return;
		}
		if (visEquipment == null)
		{
			LogFailThrottled("instant failed: visEquipment is null");
			return;
		}
		Attack attack = sourceAttack.Clone();
		if (ConsumeInstantResources(player, attack, leftItem))
		{
			LogInstant("Instant offhand attack started: " + prefabName);
			attack.StartWithoutAnimation(player, rigidbody, visEquipment, leftItem);
			attack.Stop();
			LogInstant("Instant offhand attack completed: " + prefabName);
		}
	}

	private static void TryAnimatedOffhand(Player player, ItemDrop.ItemData leftItem, Attack sourceAttack, string prefabName)
	{
		EnsureRefs();
		OffhandState state = GetState(player);
		if (state != null && state.AnimatedActive && state.CurrentAttack != null)
		{
			HandleAnimatedInputDuringActiveAttack(player, leftItem, sourceAttack, prefabName, state);
			return;
		}
		if (player.InAttack())
		{
			QueueMainToOffhand(state, prefabName);
			return;
		}
		ClearPendingMainToOffhand(state);
		if (ValidateAnimated(player, allowOwnOffhandAttack: false))
		{
			StartAnimatedOffhand(player, leftItem, sourceAttack, prefabName, state, fromChainOrQueue: false);
		}
	}

	private static void HandleAnimatedInputDuringActiveAttack(Player player, ItemDrop.ItemData leftItem, Attack sourceAttack, string prefabName, OffhandState state)
	{
		if (state != null && state.AnimatedActive && state.CurrentAttack != null && ValidateAnimated(player, allowOwnOffhandAttack: true))
		{
			if (CanChainOffhand(player))
			{
				LogQueue("Chain window is open. Starting chained offhand attack immediately: " + prefabName);
				StartChainedAnimatedOffhand(player, leftItem, sourceAttack, prefabName, state);
			}
			else
			{
				QueueOffhandAttack(state, prefabName);
			}
		}
	}

	private static void QueueMainToOffhand(OffhandState state, string prefabName)
	{
		if (state != null)
		{
			state.PendingMainToOffhand = true;
			state.PendingMainToOffhandExpireTime = Time.time + 0.75f;
			state.PendingMainToOffhandPrefabName = prefabName;
			LogQueue("Main-to-offhand input queued: " + prefabName + " | lifetime=" + 0.75f.ToString("0.##") + "s");
		}
	}

	private static void ClearPendingMainToOffhand(OffhandState state)
	{
		if (state != null)
		{
			state.PendingMainToOffhand = false;
			state.PendingMainToOffhandExpireTime = 0f;
			state.PendingMainToOffhandPrefabName = "";
		}
	}

	private static bool IsMainAttackExiting(Player player)
	{
		if (player == null)
		{
			return false;
		}
		Animator componentInChildren = player.GetComponentInChildren<Animator>();
		if (componentInChildren == null || componentInChildren.layerCount <= 0)
		{
			return false;
		}
		if (!componentInChildren.IsInTransition(0))
		{
			return false;
		}
		AnimatorStateInfo currentAnimatorStateInfo = componentInChildren.GetCurrentAnimatorStateInfo(0);
		AnimatorStateInfo nextAnimatorStateInfo = componentInChildren.GetNextAnimatorStateInfo(0);
		int num = Animator.StringToHash("attack");
		if (currentAnimatorStateInfo.tagHash == num)
		{
			return nextAnimatorStateInfo.tagHash != num;
		}
		return false;
	}

	private static void TryReleaseMainToOffhand(Player player)
	{
		if (player == null || Player.m_localPlayer != player)
		{
			return;
		}
		OffhandState state = GetState(player);
		if (state == null || !state.PendingMainToOffhand || state.AnimatedActive)
		{
			return;
		}
		if (Time.time > state.PendingMainToOffhandExpireTime)
		{
			LogQueue("Main-to-offhand input expired: " + state.PendingMainToOffhandPrefabName);
			ClearPendingMainToOffhand(state);
			return;
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		string prefabName = GetPrefabName(leftItem);
		if (!IsWhitelisted(prefabName))
		{
			LogQueue("Main-to-offhand input cancelled: current left item is not whitelisted.");
			ClearPendingMainToOffhand(state);
			return;
		}
		if (!string.Equals(prefabName, state.PendingMainToOffhandPrefabName, StringComparison.OrdinalIgnoreCase))
		{
			LogQueue("Main-to-offhand input cancelled: left item changed. Queued=" + state.PendingMainToOffhandPrefabName + ", Current=" + prefabName);
			ClearPendingMainToOffhand(state);
			return;
		}
		Attack attack = leftItem?.m_shared?.m_attack;
		if (attack == null || string.IsNullOrEmpty(attack.m_attackAnimation))
		{
			LogQueue("Main-to-offhand input cancelled: animated attack is missing.");
			ClearPendingMainToOffhand(state);
		}
		else
		{
			if (!IsMainAttackExiting(player))
			{
				return;
			}
			if (player.IsDead() || !player.CanMove() || player.InDodge() || player.InMinorAction() || player.IsStaggering() || player.IsKnockedBack())
			{
				ClearPendingMainToOffhand(state);
				return;
			}
			EnsureRefs();
			Attack attack2 = _currentAttackRef(player);
			ClearPendingMainToOffhand(state);
			if (!StartAnimatedOffhand(player, leftItem, attack, prefabName, state, fromChainOrQueue: false))
			{
				LogQueue("Main-to-offhand transition start failed: " + prefabName);
				return;
			}
			if (attack2 != null && attack2 != state.CurrentAttack && !attack2.IsDone())
			{
				attack2.Stop();
			}
			LogQueue("Main-to-offhand input released inside Animator exit transition: " + prefabName);
		}
	}

	private static void QueueOffhandAttack(OffhandState state, string prefabName)
	{
		if (state != null)
		{
			state.QueuedAttack = true;
			state.QueuedAttackExpireTime = Time.time + 0.35f;
			state.QueuedPrefabName = prefabName;
			LogQueue("Input queued: " + prefabName + " | lifetime=" + 0.35f.ToString("0.##") + "s");
		}
	}

	private static void UpdateOffhandAttack(Player player, float dt)
	{
		OffhandState state = GetState(player);
		if (state == null)
		{
			return;
		}
		state.TimeSinceLastAttack += dt;
		if (state.QueuedAttack && Time.time > state.QueuedAttackExpireTime)
		{
			LogQueue("Queued input expired: " + state.QueuedPrefabName);
			ClearQueuedAttack(state);
		}
		if (!state.AnimatedActive || state.CurrentAttack == null)
		{
			return;
		}
		if (Time.time - state.StartTime > 4f)
		{
			LogAnimated("Animated offhand timeout. Stopping: " + state.PrefabName);
			StopAnimatedOffhand(player, state);
		}
		else if (state.QueuedAttack && CanChainOffhand(player))
		{
			TryConsumeQueuedOffhandAttack(player, state, "chain-window");
		}
		else
		{
			if (!state.CurrentAttack.IsDone())
			{
				return;
			}
			if (state.QueuedAttack)
			{
				TryConsumeQueuedOffhandAttack(player, state, "attack-done");
			}
			else if (!player.InAttack())
			{
				Animator componentInChildren = player.GetComponentInChildren<Animator>();
				if (!(componentInChildren != null) || !componentInChildren.IsInTransition(0))
				{
					LogAnimated("Animated offhand attack done after animator exit: " + state.PrefabName);
					FinishAnimatedOffhand(player, state, keepPreviousAttack: true);
				}
			}
		}
	}

	private static void TryConsumeQueuedOffhandAttack(Player player, OffhandState state, string reason)
	{
		if (player == null || state == null || !state.QueuedAttack)
		{
			return;
		}
		ItemDrop.ItemData leftItem = player.LeftItem;
		string prefabName = GetPrefabName(leftItem);
		if (!IsWhitelisted(prefabName))
		{
			LogQueue("Queued input cancelled: current left item is not whitelisted. Current=" + prefabName);
			ClearQueuedAttack(state);
			return;
		}
		if (!string.Equals(prefabName, state.QueuedPrefabName, StringComparison.OrdinalIgnoreCase))
		{
			LogQueue("Queued input cancelled: left item changed. Queued=" + state.QueuedPrefabName + ", Current=" + prefabName);
			ClearQueuedAttack(state);
			return;
		}
		Attack attack = leftItem?.m_shared?.m_attack;
		if (attack == null)
		{
			LogQueue("Queued input cancelled: source attack missing.");
			ClearQueuedAttack(state);
		}
		else if (string.IsNullOrEmpty(attack.m_attackAnimation))
		{
			LogQueue("Queued input cancelled: queued item became instant/no animation.");
			ClearQueuedAttack(state);
		}
		else if (!ValidateAnimated(player, allowOwnOffhandAttack: true))
		{
			ClearQueuedAttack(state);
		}
		else
		{
			LogQueue("Queued input consumed by " + reason + ": " + prefabName);
			ClearQueuedAttack(state);
			StartChainedAnimatedOffhand(player, leftItem, attack, prefabName, state);
		}
	}

	private static void StartChainedAnimatedOffhand(Player player, ItemDrop.ItemData leftItem, Attack sourceAttack, string prefabName, OffhandState state)
	{
		if (player == null || state == null || state.CurrentAttack == null)
		{
			return;
		}
		Attack attack = (state.PreviousAttack = state.CurrentAttack);
		Attack attack2 = sourceAttack.Clone();
		Rigidbody body = _bodyRef(player);
		ZSyncAnimation zanim = _zanimRef(player);
		CharacterAnimEvent animEvent = _animEventRef(player);
		VisEquipment visEquipment = _visEquipmentRef(player);
		if (!attack2.Start(player, body, zanim, animEvent, visEquipment, leftItem, state.PreviousAttack, 0f, 0f))
		{
			LogFailThrottled("Chained Attack.Start returned false for " + prefabName + ". Keeping current offhand attack alive.");
			return;
		}
		if (_currentAttackRef(player) == attack)
		{
			_currentAttackRef(player) = null;
			_currentAttackIsSecondaryRef(player) = false;
		}
		attack.Stop();
		_currentAttackRef(player) = attack2;
		_currentAttackIsSecondaryRef(player) = false;
		ClearQueuedAttack(state);
		state.CurrentAttack = attack2;
		state.Weapon = leftItem;
		state.PrefabName = prefabName;
		state.StartTime = Time.time;
		state.TimeSinceLastAttack = 0f;
		state.AnimatedActive = true;
		state.TriggerCounterReady = false;
		state.ExpectedAttackTriggers = 1;
		state.ConsumedAttackTriggers = 0;
		LogAnimated("Animated chained offhand attack started safely: " + prefabName + " anim=" + sourceAttack.m_attackAnimation);
	}

	private static bool StartAnimatedOffhand(Player player, ItemDrop.ItemData leftItem, Attack sourceAttack, string prefabName, OffhandState state, bool fromChainOrQueue)
	{
		if (player == null)
		{
			LogFailThrottled("animated failed: player is null");
			return false;
		}
		if (leftItem == null)
		{
			LogFailThrottled("animated failed: leftItem is null");
			return false;
		}
		if (state == null)
		{
			state = GetState(player);
		}
		Rigidbody rigidbody = _bodyRef(player);
		ZSyncAnimation zSyncAnimation = _zanimRef(player);
		CharacterAnimEvent characterAnimEvent = _animEventRef(player);
		VisEquipment visEquipment = _visEquipmentRef(player);
		if (rigidbody == null)
		{
			LogFailThrottled("animated failed: body is null");
			return false;
		}
		if (zSyncAnimation == null)
		{
			LogFailThrottled("animated failed: zanim is null");
			return false;
		}
		if (characterAnimEvent == null)
		{
			LogFailThrottled("animated failed: animEvent is null");
			return false;
		}
		if (visEquipment == null)
		{
			LogFailThrottled("animated failed: visEquipment is null");
			return false;
		}
		Attack attack = sourceAttack.Clone();
		if (attack.m_requiresReload && (!player.IsWeaponLoaded() || player.InMinorAction()))
		{
			LogFailThrottled("animated reload attack rejected because the offhand weapon is not ready: " + prefabName);
			return false;
		}
		float timeSinceLastAttack = (fromChainOrQueue ? 0f : state.TimeSinceLastAttack);
		bool externalProfilePinned = state.ExternalProfilePinned;
		string externalProfilePrefabName = state.ExternalProfilePrefabName;
		state.ExternalProfilePinned = true;
		state.ExternalProfilePrefabName = prefabName;
		PlayerAnimationSystem.ForceRefreshPlayer(player);
		if (!attack.Start(player, rigidbody, zSyncAnimation, characterAnimEvent, visEquipment, leftItem, state.PreviousAttack, timeSinceLastAttack, 0f))
		{
			state.ExternalProfilePinned = externalProfilePinned;
			state.ExternalProfilePrefabName = externalProfilePrefabName;
			PlayerAnimationSystem.ForceRefreshPlayer(player);
			LogFailThrottled("Attack.Start returned false for " + prefabName);
			return false;
		}
		_currentAttackRef(player) = attack;
		_currentAttackIsSecondaryRef(player) = false;
		ClearQueuedAttack(state);
		ClearPendingMainToOffhand(state);
		state.CurrentAttack = attack;
		state.Weapon = leftItem;
		state.PrefabName = prefabName;
		state.StartTime = Time.time;
		state.TimeSinceLastAttack = 0f;
		state.AnimatedActive = true;
		state.TriggerCounterReady = false;
		state.ExpectedAttackTriggers = 1;
		state.ConsumedAttackTriggers = 0;
		LogAnimated((fromChainOrQueue ? "Animated chained offhand attack started: " : "Animated offhand attack started: ") + prefabName + " anim=" + sourceAttack.m_attackAnimation);
		return true;
	}

	private static bool TryReleaseOffhandForMainAttack(Player player)
	{
		if (player == null || Player.m_localPlayer != player)
		{
			return false;
		}
		OffhandState state = GetState(player);
		if (state == null || !state.AnimatedActive || state.CurrentAttack == null)
		{
			return false;
		}
		if (!state.TriggerCounterReady || state.ConsumedAttackTriggers < state.ExpectedAttackTriggers)
		{
			return false;
		}
		if (!AttackCancelSystem.IsFreeRecoveryOpen(player))
		{
			return false;
		}
		if (!ValidateAnimated(player, allowOwnOffhandAttack: true))
		{
			return false;
		}
		string prefabName = state.PrefabName;
		StopAnimatedOffhand(player, state);
		PlayerAnimationSystem.ForceRefreshPlayer(player);
		LogAnimated("Offhand recovery released for main-hand attack via Free: " + prefabName);
		return true;
	}

	private static void StopAnimatedOffhand(Humanoid humanoid, OffhandState state)
	{
		if (state?.CurrentAttack != null)
		{
			state.CurrentAttack.Stop();
		}
		FinishAnimatedOffhand(humanoid, state, keepPreviousAttack: true);
	}

	private static void FinishAnimatedOffhand(Humanoid humanoid, OffhandState state, bool keepPreviousAttack)
	{
		if (state != null)
		{
			EnsureRefs();
			if (humanoid != null && state.CurrentAttack != null && _currentAttackRef(humanoid) == state.CurrentAttack)
			{
				_currentAttackRef(humanoid) = null;
				_currentAttackIsSecondaryRef(humanoid) = false;
			}
			if (keepPreviousAttack)
			{
				state.PreviousAttack = state.CurrentAttack;
			}
			state.CurrentAttack = null;
			state.Weapon = null;
			state.PrefabName = "";
			state.ExternalProfilePinned = false;
			state.ExternalProfilePrefabName = "";
			state.AnimatedActive = false;
			state.StartTime = 0f;
			state.TimeSinceLastAttack = 0f;
			state.TriggerCounterReady = false;
			state.ExpectedAttackTriggers = 1;
			state.ConsumedAttackTriggers = 0;
			ClearQueuedAttack(state);
		}
	}

	private static void ClearQueuedAttack(OffhandState state)
	{
		if (state != null)
		{
			state.QueuedAttack = false;
			state.QueuedAttackExpireTime = 0f;
			state.QueuedPrefabName = "";
		}
	}

	private static bool CanChainOffhand(Player player)
	{
		if (player == null)
		{
			return false;
		}
		EnsureRefs();
		CharacterAnimEvent characterAnimEvent = _animEventRef(player);
		if (characterAnimEvent != null)
		{
			return characterAnimEvent.CanChain();
		}
		return false;
	}

	private static bool ValidateInstant(Player player)
	{
		if (player.IsDead())
		{
			LogFailThrottled("instant: player is dead");
			return false;
		}
		if (player.InDodge())
		{
			LogFailThrottled("instant: player is dodging");
			return false;
		}
		if (player.InMinorAction())
		{
			LogFailThrottled("instant: player in minor action");
			return false;
		}
		if (player.IsStaggering())
		{
			LogFailThrottled("instant: player is staggering");
			return false;
		}
		if (player.IsKnockedBack())
		{
			LogFailThrottled("instant: player is knocked back");
			return false;
		}
		return true;
	}

	private static bool ValidateAnimated(Player player, bool allowOwnOffhandAttack)
	{
		if (player.IsDead())
		{
			LogFailThrottled("animated: player is dead");
			return false;
		}
		if (!player.CanMove())
		{
			LogFailThrottled("animated: player cannot move");
			return false;
		}
		if (player.InAttack() && (!allowOwnOffhandAttack || !IsAnimatedOffhandActive(player)))
		{
			LogFailThrottled("animated: player already in main-hand/foreign attack");
			return false;
		}
		if (player.InDodge())
		{
			LogFailThrottled("animated: player is dodging");
			return false;
		}
		if (player.InMinorAction())
		{
			LogFailThrottled("animated: player in minor action");
			return false;
		}
		if (player.IsStaggering())
		{
			LogFailThrottled("animated: player is staggering");
			return false;
		}
		if (player.IsKnockedBack())
		{
			LogFailThrottled("animated: player is knocked back");
			return false;
		}
		return true;
	}

	private static bool ConsumeInstantResources(Player player, Attack attack, ItemDrop.ItemData weapon)
	{
		float staminaUse = attack.m_attackStamina;
		player.GetSEMan()?.ModifyAttackStaminaUsage(staminaUse, ref staminaUse);
		if (staminaUse > 0f && !player.HaveStamina(staminaUse + 0.1f))
		{
			Hud.instance?.StaminaBarEmptyFlash();
			LogFailThrottled("instant: not enough stamina. Need=" + staminaUse.ToString("0.##"));
			return false;
		}
		if (attack.m_attackEitr > 0f && !player.HaveEitr(attack.m_attackEitr + 0.1f))
		{
			Hud.instance?.EitrBarEmptyFlash();
			LogFailThrottled("instant: not enough eitr. Need=" + attack.m_attackEitr.ToString("0.##"));
			return false;
		}
		if (attack.m_attackHealth > 0f && !player.HaveHealth(attack.m_attackHealth + 0.1f))
		{
			Hud.instance?.FlashHealthBar();
			LogFailThrottled("instant: not enough health. Need=" + attack.m_attackHealth.ToString("0.##"));
			return false;
		}
		if (staminaUse > 0f)
		{
			player.UseStamina(staminaUse);
		}
		if (attack.m_attackEitr > 0f)
		{
			player.UseEitr(attack.m_attackEitr);
		}
		if (attack.m_attackHealth > 0f)
		{
			player.UseHealth(Mathf.Min(player.GetHealth() - 1f, attack.m_attackHealth));
		}
		return true;
	}

	public static bool IsAnimatedOffhandActive(Humanoid humanoid)
	{
		EnsureSharedSystemInitialized();
		if (!IsSystemOwner())
		{
			return false;
		}
		OffhandState state = GetState(humanoid);
		if (state != null && state.AnimatedActive)
		{
			return state.CurrentAttack != null;
		}
		return false;
	}

	public static string GetAnimatedOffhandPrefabName(Player player)
	{
		EnsureSharedSystemInitialized();
		if (!IsSystemOwner())
		{
			return "";
		}
		if (player == null)
		{
			return "";
		}
		OffhandState state = GetState(player);
		if (state == null)
		{
			return "";
		}
		if (state.AnimatedActive && !string.IsNullOrEmpty(state.PrefabName))
		{
			return state.PrefabName;
		}
		string prefabName = GetPrefabName(player.LeftItem);
		if (state.ExternalProfilePinned && !string.IsNullOrEmpty(state.ExternalProfilePrefabName) && string.Equals(prefabName, state.ExternalProfilePrefabName, StringComparison.OrdinalIgnoreCase) && IsWhitelisted(prefabName))
		{
			return state.ExternalProfilePrefabName;
		}
		state.ExternalProfilePinned = false;
		state.ExternalProfilePrefabName = "";
		return "";
	}

	private static void CancelPinnedExternalProfile(Player player)
	{
		OffhandState state = GetState(player);
		if (state != null && state.ExternalProfilePinned)
		{
			state.ExternalProfilePinned = false;
			state.ExternalProfilePrefabName = "";
			PlayerAnimationSystem.ForceRefreshPlayer(player);
			LogBlock("Pinned offhand animation profile cancelled before main-hand StartAttack.");
		}
	}

	private static bool IsWhitelisted(string prefabName)
	{
		EnsureSharedSystemInitialized();
		if (string.IsNullOrEmpty(prefabName))
		{
			return false;
		}
		if (!GetSharedMainHandBlockPrefabs().Contains(prefabName))
		{
			return GetSharedOffHandBlockPrefabs().Contains(prefabName);
		}
		return true;
	}

	private static bool UsesMainHandBlock(string prefabName)
	{
		EnsureSharedSystemInitialized();
		if (!string.IsNullOrEmpty(prefabName))
		{
			return GetSharedMainHandBlockPrefabs().Contains(prefabName);
		}
		return false;
	}

	private static bool UsesOffHandBlock(string prefabName)
	{
		EnsureSharedSystemInitialized();
		if (!string.IsNullOrEmpty(prefabName))
		{
			return GetSharedOffHandBlockPrefabs().Contains(prefabName);
		}
		return false;
	}

	private static bool ShouldShowWeaponTooltip(string prefabName)
	{
		return IsWhitelisted(prefabName);
	}

	private static void LogResolvedBlockSource(Player player)
	{
		if (player == null || Player.m_localPlayer != player)
		{
			return;
		}
		string prefabName = GetPrefabName(player.LeftItem);
		if (!IsWhitelisted(prefabName))
		{
			_lastBlockSourceSignature = "";
			return;
		}
		string text;
		string text2;
		if (UsesMainHandBlock(prefabName))
		{
			ItemDrop.ItemData rightItem = player.RightItem;
			if (rightItem != null)
			{
				text = "MainHand";
				text2 = GetPrefabName(rightItem);
			}
			else if (player.m_unarmedWeapon != null)
			{
				text = "MainHandFallbackToUnarmed";
				text2 = GetPrefabName(player.m_unarmedWeapon.m_itemData);
				if (string.IsNullOrEmpty(text2))
				{
					text2 = "Unarmed";
				}
			}
			else
			{
				text = "MainHandFallbackToUnarmedMissing";
				text2 = "None";
			}
		}
		else
		{
			text = "OffHand";
			text2 = prefabName;
		}
		string text3 = prefabName + "|" + text + "|" + text2;
		if (!string.Equals(text3, _lastBlockSourceSignature, StringComparison.OrdinalIgnoreCase))
		{
			_lastBlockSourceSignature = text3;
			LogBlock("Block source configured | attackingOffhand=" + prefabName + " | mode=" + text + " | blocker=" + text2);
		}
	}

	private static bool IsUiBlockingInput()
	{
		if (!InventoryGui.IsVisible() && !Menu.IsVisible() && !TextInput.IsVisible() && !Minimap.IsOpen() && !StoreGui.IsVisible() && !Hud.IsPieceSelectionVisible() && !Hud.InRadial())
		{
			return Console.IsVisible();
		}
		return true;
	}

	private static string GetPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return "";
		}
		if (item.m_dropPrefab != null)
		{
			return CleanPrefabName(item.m_dropPrefab.name);
		}
		return CleanPrefabName(item.m_shared?.m_name ?? "");
	}

	private static string CleanPrefabName(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return "";
		}
		int num = raw.IndexOfAny(new char[2] { '(', ' ' });
		if (num < 0)
		{
			return raw;
		}
		return raw.Substring(0, num);
	}

	private static void LogEquippedOffhand(Player player, string leftPrefabName)
	{
	}
}
