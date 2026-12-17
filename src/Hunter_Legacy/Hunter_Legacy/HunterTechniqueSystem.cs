using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimCommon.Performance;

namespace Hunter_Legacy;

public static class HunterTechniqueSystem
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Init = true;
		public const bool Definitions = true;
		public const bool Controller = true;
		public const bool Sources = true;
		public const bool Hit = true;
		public const bool Progress = true;
		public const bool UI = true;
		public const bool Tooltip = true;
		public const bool Assets = true;
		public const bool Consume = true;
		public const bool OnProc = true;
	}

	private sealed class PhantomArrowProjectileTag
	{
	}

	private sealed class SlotRefs
	{
		public EquipmentHudPreset? AppliedPreset;
		public readonly ProgressText Progress = new();
		public RectTransform Root;
		public Image Icon;
		public GameObject CooldownObject;
		public TMP_Text PrimaryText;
		public TMP_Text TimeText;
	}

	public sealed class HunterTechniqueController : MonoBehaviour
	{
		private sealed class TechniqueState
		{
			public HunterTechniqueType TechniqueType;
			public int CurrentProgress;
			public int MaxProgress;
			public bool IsReady;
			public bool IsActive;
			public int LastTotalModifier;
			public string ActiveSourceNames = string.Empty;
			public string ActiveModifierSourceNames = string.Empty;
		}

		private Player _player;
		private bool _setup;
		private readonly Dictionary<HunterTechniqueType, TechniqueState> _states = new Dictionary<HunterTechniqueType, TechniqueState>();
		private float _sourceRefreshTimer;
		private const float SourceRefreshInterval = 0.5f;
		public void Setup(Player player)
		{
			if (!_setup)
			{
				_player = player;
				EnsureState(HunterTechniqueType.Archer);
				EnsureState(HunterTechniqueType.Crossbowman);
				RefreshActiveSources(forceLog: true);
				_setup = true;
				LogController("Controller setup complete.");
			}
		}

		private void Update()
		{
			if (_setup && !(_player == null) && IsSystemEnabled())
			{
				_sourceRefreshTimer += Time.deltaTime;
				if (_sourceRefreshTimer >= 0.5f)
				{
					_sourceRefreshTimer = 0f;
					RefreshActiveSources(forceLog: false);
				}
			}
		}

		public void ForceRefresh()
		{
			RefreshActiveSources(forceLog: true);
		}

		private TechniqueState EnsureState(HunterTechniqueType techniqueType)
		{
			if (!_states.TryGetValue(techniqueType, out var value))
			{
				value = new TechniqueState
				{
					TechniqueType = techniqueType,
					CurrentProgress = 0,
					MaxProgress = 1,
					IsReady = false,
					IsActive = false,
					LastTotalModifier = 0
				};
				_states[techniqueType] = value;
			}
			return value;
		}

		private void RefreshActiveSources(bool forceLog)
		{
			if (!(_player == null))
			{
				RefreshTechniqueState(HunterTechniqueType.Archer, forceLog);
				RefreshTechniqueState(HunterTechniqueType.Crossbowman, forceLog);
			}
		}

		private void RefreshTechniqueState(HunterTechniqueType techniqueType, bool forceLog)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			HunterTechniqueSystemConfigs.HunterTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
			if (techniqueDef == null)
			{
				SetInactive(techniqueState, forceLog, "Missing technique definition.");
				return;
			}
			bool flag = false;
			List<string> list = new List<string>();
			for (int i = 0; i < ActivationSourceDefs.Count; i++)
			{
				HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef hunterTechniqueActivationSourceDef = ActivationSourceDefs[i];
				if (hunterTechniqueActivationSourceDef != null && hunterTechniqueActivationSourceDef.TechniqueType == techniqueType && PlayerHasSource(_player, hunterTechniqueActivationSourceDef.SourceType, hunterTechniqueActivationSourceDef.SourceName))
				{
					flag = true;
					list.Add(hunterTechniqueActivationSourceDef.SourceName);
				}
			}
			int num = 0;
			List<string> list2 = new List<string>();
			for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
			{
				HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef hunterTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
				if (hunterTechniqueProgressModifierSourceDef != null && hunterTechniqueProgressModifierSourceDef.TechniqueType == techniqueType && PlayerHasSource(_player, hunterTechniqueProgressModifierSourceDef.SourceType, hunterTechniqueProgressModifierSourceDef.SourceName))
				{
					num += hunterTechniqueProgressModifierSourceDef.MaxProgressModifier;
					list2.Add(hunterTechniqueProgressModifierSourceDef.SourceName + "(" + FormatIntSigned(hunterTechniqueProgressModifierSourceDef.MaxProgressModifier) + ")");
				}
			}
			int num2 = Mathf.Max(1, techniqueDef.BaseMaxProgress + num);
			string text = string.Join(", ", list);
			string text2 = string.Join(", ", list2);
			bool flag2 = techniqueState.IsActive != flag || techniqueState.MaxProgress != num2 || techniqueState.LastTotalModifier != num || !string.Equals(techniqueState.ActiveSourceNames, text, StringComparison.Ordinal) || !string.Equals(techniqueState.ActiveModifierSourceNames, text2, StringComparison.Ordinal);
			techniqueState.IsActive = flag;
			techniqueState.MaxProgress = num2;
			techniqueState.LastTotalModifier = num;
			techniqueState.ActiveSourceNames = text;
			techniqueState.ActiveModifierSourceNames = text2;
			if (!flag)
			{
				techniqueState.CurrentProgress = 0;
				techniqueState.IsReady = false;
				if (flag2 | forceLog)
				{
					LogSources($"{techniqueType} inactive.");
				}
				return;
			}
			if (techniqueState.CurrentProgress > techniqueState.MaxProgress)
			{
				techniqueState.CurrentProgress = techniqueState.MaxProgress;
			}
			if (techniqueState.CurrentProgress >= techniqueState.MaxProgress)
			{
				techniqueState.CurrentProgress = techniqueState.MaxProgress;
				techniqueState.IsReady = true;
			}
			if (flag2 | forceLog)
			{
				LogSources($"{techniqueType} active | " + "Sources=" + text + " | Modifiers=" + text2 + " | " + $"Base={techniqueDef.BaseMaxProgress} | " + $"Modifier={num} | " + $"FinalMax={techniqueState.MaxProgress}");
			}
		}

		private void SetInactive(TechniqueState state, bool forceLog, string reason)
		{
			if (state != null)
			{
				bool num = state.IsActive || state.CurrentProgress != 0 || state.IsReady;
				state.IsActive = false;
				state.CurrentProgress = 0;
				state.IsReady = false;
				state.MaxProgress = 1;
				state.LastTotalModifier = 0;
				state.ActiveSourceNames = string.Empty;
				state.ActiveModifierSourceNames = string.Empty;
				if (num | forceLog)
				{
					LogSources($"{state.TechniqueType} inactive. Reason={reason}");
				}
			}
		}

		public void RegisterSuccessfulHit(HunterTechniqueType techniqueType, Character target)
		{
			if (!_setup || _player == null)
			{
				return;
			}
			RefreshTechniqueState(techniqueType, forceLog: false);
			TechniqueState techniqueState = EnsureState(techniqueType);
			if (!techniqueState.IsActive)
			{
				LogProgress($"Hit ignored. Technique is not active: {techniqueType}");
				return;
			}
			if (techniqueState.IsReady)
			{
				LogProgress($"{techniqueType} already ready. Progress remains {techniqueState.CurrentProgress}/{techniqueState.MaxProgress}");
				return;
			}
			techniqueState.CurrentProgress++;
			if (techniqueState.CurrentProgress >= techniqueState.MaxProgress)
			{
				techniqueState.CurrentProgress = techniqueState.MaxProgress;
				techniqueState.IsReady = true;
				HunterTechniqueSystemConfigs.HunterTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
				string arg = ((techniqueDef != null) ? techniqueDef.TechniqueNameKey : techniqueType.ToString());
				LogProgress($"{techniqueType} technique ready: {arg}");
			}
			else
			{
				LogProgress($"{techniqueType} progress: {techniqueState.CurrentProgress}/{techniqueState.MaxProgress}");
			}
		}

		public bool IsTechniqueActive(HunterTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).IsActive;
		}

		public bool IsTechniqueReady(HunterTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			if (techniqueState.IsActive)
			{
				return techniqueState.IsReady;
			}
			return false;
		}

		public int GetCurrentProgress(HunterTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).CurrentProgress;
		}

		public int GetMaxProgress(HunterTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).MaxProgress;
		}

		public void ResetTechniqueProgress(HunterTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			techniqueState.CurrentProgress = 0;
			techniqueState.IsReady = false;
			LogProgress($"{techniqueType} progress reset.");
		}

		public bool TryConsumeReady(HunterTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			if (!techniqueState.IsActive || !techniqueState.IsReady)
			{
				return false;
			}
			ResetTechniqueProgress(techniqueType);
			return true;
		}

		public bool TryGetPreferredUiTechnique(out HunterTechniqueType techniqueType)
		{
			techniqueType = HunterTechniqueType.None;
			if (TryGetCurrentWeaponTechnique(_player, out var techniqueType2) && IsTechniqueActive(techniqueType2))
			{
				techniqueType = techniqueType2;
				return true;
			}
			if (IsTechniqueActive(HunterTechniqueType.Archer))
			{
				techniqueType = HunterTechniqueType.Archer;
				return true;
			}
			if (IsTechniqueActive(HunterTechniqueType.Crossbowman))
			{
				techniqueType = HunterTechniqueType.Crossbowman;
				return true;
			}
			return false;
		}

		public bool TryGetUiData(out HunterTechniqueUIData data)
		{
			data = default;
			if (!TryGetPreferredUiTechnique(out var techniqueType))
			{
				return false;
			}
			TechniqueState techniqueState = EnsureState(techniqueType);
			HunterTechniqueSystemConfigs.HunterTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
			if (techniqueDef == null)
			{
				return false;
			}
			data = new HunterTechniqueUIData
			{
				TechniqueType = techniqueType,
				CurrentProgress = techniqueState.CurrentProgress,
				MaxProgress = techniqueState.MaxProgress,
				IsReady = techniqueState.IsReady,
				OwnerNameKey = techniqueDef.OwnerNameKey,
				TechniqueNameKey = techniqueDef.TechniqueNameKey,
				IconAssetName = techniqueDef.IconAssetName,
				ReadyIconAssetName = techniqueDef.ReadyIconAssetName
			};
			return true;
		}
	}

	public struct HunterTechniqueUIData
	{
		public HunterTechniqueType TechniqueType;
		public int CurrentProgress;
		public int MaxProgress;
		public bool IsReady;
		public string OwnerNameKey;
		public string TechniqueNameKey;
		public string IconAssetName;
		public string ReadyIconAssetName;
	}

	[HarmonyPatch(typeof(Character), "RPC_Damage")]
	private static class Character_RPC_Damage_Patch
	{
		private static void Prefix(Character __instance, HitData hit)
		{
			RegisterSuccessfulHit(__instance, hit);
		}
	}

	[HarmonyPatch(typeof(Attack), "Start", new Type[]
	{
		typeof(Humanoid),
		typeof(Rigidbody),
		typeof(ZSyncAnimation),
		typeof(CharacterAnimEvent),
		typeof(VisEquipment),
		typeof(ItemDrop.ItemData),
		typeof(Attack),
		typeof(float),
		typeof(float)
	})]
	private static class Attack_Start_HunterTechnique_Patch
	{
		private static void Postfix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, bool __result)
		{
			PrepareRapidReloadAttack(__instance, character, weapon, __result);
		}
	}

	[HarmonyPatch(typeof(Attack), "UseAmmo")]
	private static class Attack_UseAmmo_Patch
	{
		private static bool Prefix(Attack __instance, ref bool __result, ref ItemDrop.ItemData ammoItem)
		{
			return TryPreparePhantomArrow(__instance, ref __result, ref ammoItem);
		}

		private static void Postfix(Attack __instance, bool __result)
		{
			ConfirmPhantomArrowShot(__instance, __result);
			ConfirmPhantomArrowProcOnlyShot(__instance, __result);
			ConfirmRapidReloadShot(__instance, __result);
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	private static class Attack_FireProjectileBurst_HunterTechnique_Patch
	{
		private static void Prefix(Attack __instance, out bool __state)
		{
			__state = IsPhantomArrowAttack(__instance);
			if (__state)
			{
				_phantomArrowProjectileBurstDepth++;
			}
		}

		private static void Postfix(bool __state)
		{
			if (__state && _phantomArrowProjectileBurstDepth > 0)
			{
				_phantomArrowProjectileBurstDepth--;
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "Setup", new Type[]
	{
		typeof(Character),
		typeof(Vector3),
		typeof(float),
		typeof(HitData),
		typeof(ItemDrop.ItemData),
		typeof(ItemDrop.ItemData)
	})]
	private static class Projectile_Setup_HunterTechnique_Patch
	{
		private static void Postfix(Projectile __instance)
		{
			if (_phantomArrowProjectileBurstDepth > 0)
			{
				MarkPhantomArrowProjectile(__instance);
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class Projectile_OnHit_HunterTechnique_Patch
	{
		private static void Prefix(Projectile __instance, ItemDrop.ItemData ___m_weapon, Character ___m_owner, out (bool PhantomArrowHit, ItemDrop.ItemData PreviousWeapon, Character PreviousOwner) __state)
		{
			__state = (PhantomArrowHit: false, PreviousWeapon: _projectileHitWeapon, PreviousOwner: _projectileHitOwner);
			BeginProjectileHit(__instance, out var phantomArrowHit);
			__state.PhantomArrowHit = phantomArrowHit;
			_projectileHitWeapon = ___m_weapon;
			_projectileHitOwner = ___m_owner;
		}

		private static void Finalizer((bool PhantomArrowHit, ItemDrop.ItemData PreviousWeapon, Character PreviousOwner) __state)
		{
			EndProjectileHit(__state.PhantomArrowHit);
			_projectileHitWeapon = __state.PreviousWeapon;
			_projectileHitOwner = __state.PreviousOwner;
		}
	}

	[HarmonyPatch(typeof(Player), "QueueReloadAction")]
	private static class Player_QueueReloadAction_Patch
	{
		private static void Postfix(Player __instance)
		{
			TryApplyRapidReload(__instance);
		}
	}

	[HarmonyPatch(typeof(Hud), "Update")]
	private static class Hud_Update_Patch
	{
		private static void Postfix()
		{
			ManualUpdateUi();
		}
	}

	[HarmonyPatch(typeof(Hud), "OnDestroy")]
	private static class Hud_OnDestroy_Patch
	{
		private static void Prefix()
		{
			CleanupUi();
			LogUI("HUD destroyed. Hunter Technique UI cleaned up.");
		}
	}

	[HarmonyPatch(typeof(StatusEffect), "GetTooltipString")]
	private static class StatusEffect_GetTooltipString_Patch
	{
		private static void Postfix(StatusEffect __instance, ref string __result)
		{
			AppendStatusEffectTooltip(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
	private static class SE_Stats_GetTooltipString_Patch
	{
		private static void Postfix(SE_Stats __instance, ref string __result)
		{
			AppendStatusEffectTooltip(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(SE_Shield), "GetTooltipString")]
	private static class SE_Shield_GetTooltipString_Patch
	{
		private static void Postfix(SE_Shield __instance, ref string __result)
		{
			AppendStatusEffectTooltip(__instance, ref __result);
		}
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
	private static class ItemData_GetTooltip_Patch
	{
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			if (!appending)
			{
				AppendItemTooltip(item, ref __result);
			}
		}
	}

	private const string LocReady = "$ready_DO";
	private const string LocTooltipActivatesTechnique = "$hunter_tooltip_activates_technique_DO";
	private const string LocTooltipMaxProgress = "$hunter_tooltip_max_progress_DO";
	private const string LocTooltipWhenAnyTechniqueTriggers = "$hunter_tooltip_when_any_technique_triggers_DO";
	private const string LocTooltipWhenTechniqueTriggers = "$hunter_tooltip_when_technique_triggers_DO";
	private const string LocTooltipApplies = "$hunter_tooltip_applies_DO";
	private const string ArcherTechniqueColor = "#429642";
	private const string CrossbowmanTechniqueColor = "#C1A43D";
	private const string TooltipLabelColor = "#D0D0D0";
	private const string TooltipValueColor = "orange";
	private const string PhantomArrowFxPrefabName = "";
	private const string RapidReloadFxPrefabName = "";
	private static readonly Dictionary<string, HunterTechniqueType> InternalWeaponWhitelist = new Dictionary<string, HunterTechniqueType>(StringComparer.Ordinal)
	{
		{
			"SlingshotBlackmetal_DO",
			HunterTechniqueType.Archer
		},
		{
			"SlingshotCorewood_DO",
			HunterTechniqueType.Archer
		},
		{
			"SlingshotElderbark_DO",
			HunterTechniqueType.Archer
		},
		{
			"SlingshotFlametal_DO",
			HunterTechniqueType.Archer
		},
		{
			"SlingshotWood_DO",
			HunterTechniqueType.Archer
		}
	};
	private static readonly HashSet<string> InternalWeaponBlacklist = new HashSet<string>(StringComparer.Ordinal);
	private static readonly HashSet<string> InternalPhantomArrowProcOnlyWeapons = new HashSet<string>(StringComparer.Ordinal) { "BowEvoCoreAshlandsBlood_DO", "BowEvoCoreAshlandsLightning_DO" };
	private static bool _initialized;
	private static AssetBundle _assetBundle;
	private static readonly FieldInfo AttackCharacterField = AccessTools.Field(typeof(Attack), "m_character");
	private static readonly FieldInfo AttackWeaponField = AccessTools.Field(typeof(Attack), "m_weapon");
	private static readonly FieldInfo AttackAmmoItemField = AccessTools.Field(typeof(Attack), "m_ammoItem");
	private static readonly FieldInfo PlayerActionQueueField = AccessTools.Field(typeof(Player), "m_actionQueue");
	private static Attack _phantomArrowPendingAttack;
	private static Attack _phantomArrowConfirmedAttack;
	private static readonly ConditionalWeakTable<Projectile, PhantomArrowProjectileTag> PhantomArrowProjectiles = new ConditionalWeakTable<Projectile, PhantomArrowProjectileTag>();
	private static int _phantomArrowHitDepth;
	private static ItemDrop.ItemData _projectileHitWeapon;
	private static Character _projectileHitOwner;
	private static int _phantomArrowProjectileBurstDepth;
	private static Attack _rapidReloadArmedAttack;
	private static ItemDrop.ItemData _rapidReloadArmedWeapon;
	private static bool _rapidReloadShotConfirmed;
	private static bool _crossbowmanProgressBlocked;
	private static readonly List<HunterTechniqueSystemConfigs.HunterTechniqueDef> TechniqueDefs = new List<HunterTechniqueSystemConfigs.HunterTechniqueDef>();
	private static readonly List<HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef> ActivationSourceDefs = new List<HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef>();
	private static readonly List<HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef> ProgressModifierSourceDefs = new List<HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef>();
	private static readonly List<HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef> OnProcStatusEffectSourceDefs = new List<HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef>();
	private static bool _uiBuilt;
	private static GameObject _rootObject;
	private static RectTransform _rootRect;
	private static Hud _lastHud;
	private static SlotRefs _techniqueSlot;
	private static readonly Dictionary<HunterTechniqueType, Sprite> TechniqueSprites = new Dictionary<HunterTechniqueType, Sprite>();
	private static readonly Dictionary<HunterTechniqueType, Sprite> TechniqueReadySprites = new Dictionary<HunterTechniqueType, Sprite>();
	private static HunterTechniqueType _lastUiTechnique = HunterTechniqueType.None;
	private static string _lastUiText = string.Empty;
	private static Sprite _lastUiSprite;
	private static void Log(string category, string msg)
	{
	}

	private static void LogInit(string msg)
	{
	}

	private static void LogDefinitions(string msg)
	{
	}

	private static void LogController(string msg)
	{
	}

	private static void LogSources(string msg)
	{
	}

	private static void LogHit(string msg)
	{
	}

	private static void LogProgress(string msg)
	{
	}

	private static void LogUI(string msg)
	{
	}

	private static void LogTooltip(string msg)
	{
	}

	private static void LogAssets(string msg)
	{
	}

	private static void LogConsume(string msg)
	{
	}

	private static void LogOnProc(string msg)
	{
	}

	public static void Initialize(AssetBundle assetBundle)
	{
		if (_initialized)
		{
			LogInit("Initialize called more than once. Ignored.");
			return;
		}
		_assetBundle = assetBundle;
		RebuildDefinitions();
		LoadTechniqueSprites();
		HunterTechniqueSystemConfigs.DefinitionsChanged += OnDefinitionsChanged;
		_initialized = true;
		LogInit("HunterTechniqueSystem initialized.");
		LogInit("Technique definitions: " + TechniqueDefs.Count);
		LogInit("Activation source definitions: " + ActivationSourceDefs.Count);
		LogInit("Progress modifier source definitions: " + ProgressModifierSourceDefs.Count);
		LogInit("On-proc status effect source definitions: " + OnProcStatusEffectSourceDefs.Count);
	}

	private static void OnDefinitionsChanged()
	{
		RebuildDefinitions();
		LoadTechniqueSprites();
		HunterTechniqueController controller = GetController(Player.m_localPlayer);
		if (controller != null)
		{
			controller.ForceRefresh();
		}
		LogDefinitions("Definitions changed and rebuilt.");
	}

	private static void RebuildDefinitions()
	{
		TechniqueDefs.Clear();
		ActivationSourceDefs.Clear();
		ProgressModifierSourceDefs.Clear();
		OnProcStatusEffectSourceDefs.Clear();
		IReadOnlyList<HunterTechniqueSystemConfigs.HunterTechniqueDef> techniqueDefs = HunterTechniqueSystemConfigs.GetTechniqueDefs();
		if (techniqueDefs != null)
		{
			for (int i = 0; i < techniqueDefs.Count; i++)
			{
				if (techniqueDefs[i] != null)
				{
					TechniqueDefs.Add(techniqueDefs[i]);
				}
			}
		}
		IReadOnlyList<HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef> activationSourceDefs = HunterTechniqueSystemConfigs.GetActivationSourceDefs();
		if (activationSourceDefs != null)
		{
			for (int j = 0; j < activationSourceDefs.Count; j++)
			{
				if (activationSourceDefs[j] != null)
				{
					ActivationSourceDefs.Add(activationSourceDefs[j]);
				}
			}
		}
		IReadOnlyList<HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef> progressModifierSourceDefs = HunterTechniqueSystemConfigs.GetProgressModifierSourceDefs();
		if (progressModifierSourceDefs != null)
		{
			for (int k = 0; k < progressModifierSourceDefs.Count; k++)
			{
				if (progressModifierSourceDefs[k] != null)
				{
					ProgressModifierSourceDefs.Add(progressModifierSourceDefs[k]);
				}
			}
		}
		IReadOnlyList<HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef> onProcStatusEffectSourceDefs = HunterTechniqueSystemConfigs.GetOnProcStatusEffectSourceDefs();
		if (onProcStatusEffectSourceDefs != null)
		{
			for (int l = 0; l < onProcStatusEffectSourceDefs.Count; l++)
			{
				if (onProcStatusEffectSourceDefs[l] != null)
				{
					OnProcStatusEffectSourceDefs.Add(onProcStatusEffectSourceDefs[l]);
				}
			}
		}
		LogDefinitions("Rebuilt definitions. " + $"Techniques={TechniqueDefs.Count}, " + $"ActivationSources={ActivationSourceDefs.Count}, " + $"ProgressModifiers={ProgressModifierSourceDefs.Count}, " + $"OnProcSources={OnProcStatusEffectSourceDefs.Count}");
	}

	public static bool IsSystemEnabled()
	{
		if (_initialized && HunterTechniqueSystemConfigs.IsInitialized())
		{
			return HunterTechniqueSystemConfigs.IsSystemEnabled();
		}
		return false;
	}

	public static HunterTechniqueController GetOrCreateController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		HunterTechniqueController hunterTechniqueController = player.GetComponent<HunterTechniqueController>();
		if (hunterTechniqueController == null)
		{
			hunterTechniqueController = player.gameObject.AddComponent<HunterTechniqueController>();
			hunterTechniqueController.Setup(player);
			LogController("Created HunterTechniqueController on player.");
		}
		return hunterTechniqueController;
	}

	public static HunterTechniqueController GetController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		return player.GetComponent<HunterTechniqueController>();
	}

	public static bool TryGetController(Player player, out HunterTechniqueController controller)
	{
		controller = GetController(player);
		return controller != null;
	}

	public static HunterTechniqueSystemConfigs.HunterTechniqueDef GetTechniqueDef(HunterTechniqueType techniqueType)
	{
		for (int i = 0; i < TechniqueDefs.Count; i++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueDef hunterTechniqueDef = TechniqueDefs[i];
			if (hunterTechniqueDef != null && hunterTechniqueDef.TechniqueType == techniqueType)
			{
				return hunterTechniqueDef;
			}
		}
		return null;
	}

	private static bool TryGetTechniqueFromSkill(Skills.SkillType skillType, out HunterTechniqueType techniqueType)
	{
		techniqueType = HunterTechniqueType.None;
		switch (skillType)
		{
		case Skills.SkillType.Bows:
			techniqueType = HunterTechniqueType.Archer;
			return true;
		case Skills.SkillType.Crossbows:
			techniqueType = HunterTechniqueType.Crossbowman;
			return true;
		default:
			return false;
		}
	}

	private static bool TryGetTechniqueFromWeapon(ItemDrop.ItemData weapon, out HunterTechniqueType techniqueType)
	{
		techniqueType = HunterTechniqueType.None;
		string itemPrefabName = GetItemPrefabName(weapon);
		if (!string.IsNullOrEmpty(itemPrefabName) && InternalWeaponBlacklist.Contains(itemPrefabName))
		{
			LogHit("Weapon is internally blacklisted: " + itemPrefabName);
			return false;
		}
		if (!string.IsNullOrEmpty(itemPrefabName) && InternalWeaponWhitelist.TryGetValue(itemPrefabName, out var value))
		{
			techniqueType = value;
			return true;
		}
		if (weapon == null || weapon.m_shared == null)
		{
			return false;
		}
		return TryGetTechniqueFromSkill(weapon.m_shared.m_skillType, out techniqueType);
	}

	private static bool TryGetCurrentWeaponTechnique(Player player, out HunterTechniqueType techniqueType)
	{
		techniqueType = HunterTechniqueType.None;
		if (player == null)
		{
			return false;
		}
		return TryGetTechniqueFromWeapon(player.GetCurrentWeapon(), out techniqueType);
	}

	private static bool TryGetHitTechnique(Player attackerPlayer, HitData hit, out HunterTechniqueType techniqueType)
	{
		techniqueType = HunterTechniqueType.None;
		if (attackerPlayer == null || hit == null)
		{
			return false;
		}
		bool ranged = hit.m_ranged;
		if (ranged && _projectileHitOwner == attackerPlayer)
		{
			string itemPrefabName = GetItemPrefabName(_projectileHitWeapon);
			if (InternalWeaponBlacklist.Contains(itemPrefabName))
			{
				return false;
			}
			if (InternalWeaponWhitelist.TryGetValue(itemPrefabName, out techniqueType))
			{
				return true;
			}
		}
		if (!ranged)
		{
			ItemDrop.ItemData currentWeapon = attackerPlayer.GetCurrentWeapon();
			if (InternalWeaponBlacklist.Contains(GetItemPrefabName(currentWeapon)))
			{
				return false;
			}
			if (currentWeapon?.m_shared != null && (!InternalWeaponWhitelist.ContainsKey(GetItemPrefabName(currentWeapon)) || currentWeapon.m_shared.m_skillType == hit.m_skill) && TryGetTechniqueFromWeapon(currentWeapon, out techniqueType))
			{
				return true;
			}
		}
		return TryGetTechniqueFromSkill(hit.m_skill, out techniqueType);
	}

	private static bool ShouldSuppressNextHit(HunterTechniqueType techniqueType)
	{
		switch (techniqueType)
		{
		case HunterTechniqueType.Archer:
			if (_phantomArrowHitDepth > 0)
			{
				LogConsume("Suppressed Archer progress from Phantom Arrow projectile hit.");
				return true;
			}
			return false;
		case HunterTechniqueType.Crossbowman:
			if (_crossbowmanProgressBlocked)
			{
				LogConsume("Suppressed Crossbowman progress from Rapid Reload consuming attack.");
				return true;
			}
			return false;
		default:
			return false;
		}
	}

	private static bool StatusEffectNameMatchesSource(string seRawName, string seCleanName, string sourceSeName)
	{
		if (string.IsNullOrEmpty(sourceSeName))
		{
			return false;
		}
		if (!string.IsNullOrEmpty(seRawName) && string.Equals(seRawName, sourceSeName, StringComparison.Ordinal))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(seCleanName) && string.Equals(seCleanName, sourceSeName, StringComparison.Ordinal))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(seCleanName) && seCleanName.GetStableHashCode() == sourceSeName.GetStableHashCode())
		{
			return true;
		}
		return false;
	}

	private static bool PlayerHasSource(Player player, HunterTechniqueSourceType sourceType, string sourceName)
	{
		if (player == null || string.IsNullOrWhiteSpace(sourceName))
		{
			return false;
		}
		return sourceType switch
		{
			HunterTechniqueSourceType.StatusEffect => PlayerHasSourceStatusEffect(player, sourceName),
			HunterTechniqueSourceType.Item => PlayerHasSourceItem(player, sourceName),
			_ => false,
		};
	}

	private static bool PlayerHasSourceStatusEffect(Player player, string sourceName)
	{
		if (player == null || string.IsNullOrWhiteSpace(sourceName))
		{
			return false;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			return false;
		}
		List<StatusEffect> statusEffects = sEMan.GetStatusEffects();
		for (int i = 0; i < statusEffects.Count; i++)
		{
			StatusEffect statusEffect = statusEffects[i];
			if (!(statusEffect == null))
			{
				string name = statusEffect.name;
				string prefabName = Utils.GetPrefabName(name);
				if (StatusEffectNameMatchesSource(name, prefabName, sourceName))
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool PlayerHasSourceItem(Player player, string sourceName)
	{
		if (player == null || string.IsNullOrWhiteSpace(sourceName))
		{
			return false;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return false;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < allItems.Count; i++)
		{
			ItemDrop.ItemData itemData = allItems[i];
			if (itemData != null && itemData.m_equipped && string.Equals(GetItemPrefabName(itemData), sourceName, StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private static string GetItemPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return string.Empty;
		}
		if (item.m_dropPrefab != null)
		{
			return Utils.GetPrefabName(item.m_dropPrefab.name);
		}
		return string.Empty;
	}

	private static void RegisterSuccessfulHit(Character target, HitData hit)
	{
		if (!_initialized || !IsSystemEnabled() || target == null || hit == null)
		{
			return;
		}
		Character attacker = hit.GetAttacker();
		if (attacker == null)
		{
			return;
		}
		Player player = attacker as Player;
		if (player == null || Player.m_localPlayer == null || player != Player.m_localPlayer)
		{
			return;
		}
		HunterTechniqueType techniqueType;
		if (target == attacker)
		{
			LogHit("Ignored self-hit.");
		}
		else if (target.IsDead())
		{
			LogHit("Ignored hit on dead target.");
		}
		else if (!TryGetHitTechnique(player, hit, out techniqueType))
		{
			LogHit($"Ignored hit with unsupported skill: {hit.m_skill}");
		}
		else
		{
			if (ShouldSuppressNextHit(techniqueType))
			{
				return;
			}
			HunterTechniqueController orCreateController = GetOrCreateController(player);
			if (!(orCreateController == null))
			{
				string name = target.m_name;
				if (string.IsNullOrEmpty(name))
				{
					name = target.name;
				}
				LogHit("Successful character hit detected | " + $"Target={name} | Skill={hit.m_skill} | Technique={techniqueType}");
				orCreateController.RegisterSuccessfulHit(techniqueType, target);
			}
		}
	}

	private static void PrepareRapidReloadAttack(Attack attack, Humanoid character, ItemDrop.ItemData weapon, bool attackStarted)
	{
		if (!_initialized || !IsSystemEnabled() || !attackStarted || attack == null || character == null || weapon == null)
		{
			return;
		}
		Player player = character as Player;
		if (!(player == null) && !(Player.m_localPlayer == null) && !(player != Player.m_localPlayer) && TryGetTechniqueFromWeapon(weapon, out var techniqueType) && techniqueType == HunterTechniqueType.Crossbowman)
		{
			_crossbowmanProgressBlocked = false;
			_rapidReloadArmedAttack = null;
			_rapidReloadArmedWeapon = null;
			_rapidReloadShotConfirmed = false;
			HunterTechniqueController orCreateController = GetOrCreateController(player);
			if (orCreateController == null || !orCreateController.IsTechniqueReady(HunterTechniqueType.Crossbowman))
			{
				LogConsume("Crossbow attack started without Rapid Reload ready.");
				return;
			}
			_rapidReloadArmedAttack = attack;
			_rapidReloadArmedWeapon = weapon;
			_crossbowmanProgressBlocked = true;
			LogConsume("Rapid Reload armed for this crossbow attack.");
		}
	}

	private static void ConfirmRapidReloadShot(Attack attack, bool ammoUsed)
	{
		if (!_initialized || !IsSystemEnabled() || !ammoUsed || attack == null || attack != _rapidReloadArmedAttack || _rapidReloadShotConfirmed)
		{
			return;
		}
		Player player = (AttackCharacterField?.GetValue(attack) as Humanoid) as Player;
		if (!(player == null) && !(Player.m_localPlayer == null) && !(player != Player.m_localPlayer))
		{
			HunterTechniqueController orCreateController = GetOrCreateController(player);
			if (orCreateController == null || !orCreateController.TryConsumeReady(HunterTechniqueType.Crossbowman))
			{
				_rapidReloadArmedAttack = null;
				_rapidReloadArmedWeapon = null;
				_rapidReloadShotConfirmed = false;
				_crossbowmanProgressBlocked = false;
				LogConsume("Rapid Reload reservation was lost before shot.");
			}
			else
			{
				_rapidReloadShotConfirmed = true;
				SpawnTechniqueFx(HunterTechniqueType.Crossbowman, player.GetCenterPoint(), player.transform.rotation);
				ApplyOnProcStatusEffects(player, HunterTechniqueType.Crossbowman);
				LogConsume("Rapid Reload consumed on crossbow shot. Instant reload reserved.");
			}
		}
	}

	private static bool TryPreparePhantomArrow(Attack attack, ref bool result, ref ItemDrop.ItemData ammoItem)
	{
		if (!_initialized || !IsSystemEnabled() || attack == null)
		{
			return true;
		}
		Humanoid humanoid = AttackCharacterField?.GetValue(attack) as Humanoid;
		ItemDrop.ItemData itemData = AttackWeaponField?.GetValue(attack) as ItemDrop.ItemData;
		if (humanoid == null || itemData == null || itemData.m_shared == null)
		{
			return true;
		}
		Player player = humanoid as Player;
		if (player == null || Player.m_localPlayer == null || player != Player.m_localPlayer)
		{
			return true;
		}
		if (!TryGetTechniqueFromWeapon(itemData, out var techniqueType) || techniqueType != HunterTechniqueType.Archer)
		{
			return true;
		}
		HunterTechniqueController orCreateController = GetOrCreateController(player);
		if (orCreateController == null || !orCreateController.IsTechniqueReady(HunterTechniqueType.Archer))
		{
			return true;
		}
		if (string.IsNullOrWhiteSpace(itemData.m_shared.m_ammoType))
		{
			return true;
		}
		ItemDrop.ItemData itemData2 = humanoid.GetAmmoItem();
		if (itemData2 != null && (!humanoid.GetInventory().ContainsItem(itemData2) || itemData2.m_shared.m_ammoType != itemData.m_shared.m_ammoType))
		{
			itemData2 = null;
		}
		if (itemData2 == null)
		{
			itemData2 = humanoid.GetInventory().GetAmmoItem(itemData.m_shared.m_ammoType);
		}
		if (itemData2 == null)
		{
			return true;
		}
		if (itemData2.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable)
		{
			return true;
		}
		ammoItem = itemData2;
		AttackAmmoItemField?.SetValue(attack, itemData2);
		_phantomArrowPendingAttack = attack;
		result = true;
		return false;
	}

	private static void ConfirmPhantomArrowProcOnlyShot(Attack attack, bool ammoUsed)
	{
		if (!_initialized || !IsSystemEnabled() || !ammoUsed || attack == null)
		{
			return;
		}
		Humanoid humanoid = AttackCharacterField?.GetValue(attack) as Humanoid;
		ItemDrop.ItemData itemData = AttackWeaponField?.GetValue(attack) as ItemDrop.ItemData;
		if (humanoid == null || itemData == null || itemData.m_shared == null)
		{
			return;
		}
		Player player = humanoid as Player;
		if (player == null || Player.m_localPlayer == null || player != Player.m_localPlayer)
		{
			return;
		}
		string itemPrefabName = GetItemPrefabName(itemData);
		if (!string.IsNullOrEmpty(itemPrefabName) && InternalPhantomArrowProcOnlyWeapons.Contains(itemPrefabName) && TryGetTechniqueFromWeapon(itemData, out var techniqueType) && techniqueType == HunterTechniqueType.Archer)
		{
			HunterTechniqueController orCreateController = GetOrCreateController(player);
			if (!(orCreateController == null) && orCreateController.TryConsumeReady(HunterTechniqueType.Archer))
			{
				_phantomArrowConfirmedAttack = attack;
				ApplyOnProcStatusEffects(player, HunterTechniqueType.Archer);
				LogConsume("Phantom Arrow bypass consumed for '" + itemPrefabName + "'. On-proc effects triggered.");
			}
		}
	}

	private static void ConfirmPhantomArrowShot(Attack attack, bool ammoUsed)
	{
		if (!_initialized || !IsSystemEnabled() || !ammoUsed || attack == null || attack != _phantomArrowPendingAttack)
		{
			return;
		}
		_phantomArrowPendingAttack = null;
		Player player = (AttackCharacterField?.GetValue(attack) as Humanoid) as Player;
		if (!(player == null) && !(Player.m_localPlayer == null) && !(player != Player.m_localPlayer))
		{
			HunterTechniqueController orCreateController = GetOrCreateController(player);
			if (orCreateController == null || !orCreateController.TryConsumeReady(HunterTechniqueType.Archer))
			{
				LogConsume("Phantom Arrow reservation was lost before shot.");
				return;
			}
			_phantomArrowConfirmedAttack = attack;
			SpawnTechniqueFx(HunterTechniqueType.Archer, player.GetCenterPoint(), player.transform.rotation);
			ApplyOnProcStatusEffects(player, HunterTechniqueType.Archer);
			LogConsume("Phantom Arrow consumed on bow shot. Ammo was not removed.");
		}
	}

	private static bool IsPhantomArrowAttack(Attack attack)
	{
		if (attack != null)
		{
			return attack == _phantomArrowConfirmedAttack;
		}
		return false;
	}

	private static void MarkPhantomArrowProjectile(Projectile projectile)
	{
		if (!(projectile == null))
		{
			PhantomArrowProjectiles.GetValue(projectile, (Projectile _) => new PhantomArrowProjectileTag());
			LogConsume("Phantom Arrow projectile marked.");
		}
	}

	private static bool IsPhantomArrowProjectile(Projectile projectile)
	{
		if (projectile == null)
		{
			return false;
		}
		PhantomArrowProjectileTag value;
		return PhantomArrowProjectiles.TryGetValue(projectile, out value);
	}

	private static void BeginProjectileHit(Projectile projectile, out bool phantomArrowHit)
	{
		phantomArrowHit = IsPhantomArrowProjectile(projectile);
		if (phantomArrowHit)
		{
			_phantomArrowHitDepth++;
		}
	}

	private static void EndProjectileHit(bool phantomArrowHit)
	{
		if (phantomArrowHit && _phantomArrowHitDepth > 0)
		{
			_phantomArrowHitDepth--;
		}
	}

	private static void TryApplyRapidReload(Player player)
	{
		if (!_initialized || !IsSystemEnabled() || player == null || Player.m_localPlayer == null || player != Player.m_localPlayer)
		{
			return;
		}
		ItemDrop.ItemData currentWeapon = player.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_shared == null || !TryGetTechniqueFromWeapon(currentWeapon, out var techniqueType) || techniqueType != HunterTechniqueType.Crossbowman || _rapidReloadArmedAttack == null || _rapidReloadArmedWeapon != currentWeapon || !_rapidReloadShotConfirmed || !(PlayerActionQueueField?.GetValue(player) is List<Player.MinorActionData> { Count: not 0 } list))
		{
			return;
		}
		for (int num = list.Count - 1; num >= 0; num--)
		{
			Player.MinorActionData minorActionData = list[num];
			if (minorActionData != null && minorActionData.m_type == Player.MinorActionData.ActionType.Reload && minorActionData.m_item == currentWeapon)
			{
				minorActionData.m_duration = 0f;
				minorActionData.m_staminaDrain = 0f;
				minorActionData.m_eitrDrain = 0f;
				_rapidReloadArmedAttack = null;
				_rapidReloadArmedWeapon = null;
				_rapidReloadShotConfirmed = false;
				LogConsume("Rapid Reload instant reload applied.");
				break;
			}
		}
	}

	private static void SpawnTechniqueFx(HunterTechniqueType techniqueType, Vector3 position, Quaternion rotation)
	{
		if (!HunterTechniqueSystemConfigs.IsTechniqueFxEnabled())
		{
			return;
		}
		string techniqueFxPrefabName = GetTechniqueFxPrefabName(techniqueType);
		if (!string.IsNullOrWhiteSpace(techniqueFxPrefabName))
		{
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(techniqueFxPrefabName) : null);
			if (gameObject == null)
			{
				LogConsume("FX prefab not found: " + techniqueFxPrefabName);
			}
			else
			{
				UnityEngine.Object.Instantiate(gameObject, position, rotation);
			}
		}
	}

	private static string GetTechniqueFxPrefabName(HunterTechniqueType techniqueType)
	{
		return techniqueType switch
		{
			HunterTechniqueType.Archer => "",
			HunterTechniqueType.Crossbowman => "",
			_ => string.Empty,
		};
	}

	private static void ApplyOnProcStatusEffects(Player player, HunterTechniqueType triggerTechnique)
	{
		if (!_initialized || !IsSystemEnabled() || player == null || OnProcStatusEffectSourceDefs.Count == 0)
		{
			return;
		}
		for (int i = 0; i < OnProcStatusEffectSourceDefs.Count; i++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef hunterTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[i];
			if (hunterTechniqueOnProcStatusEffectSourceDef != null && (hunterTechniqueOnProcStatusEffectSourceDef.TriggerTechnique == HunterTechniqueType.Any || hunterTechniqueOnProcStatusEffectSourceDef.TriggerTechnique == triggerTechnique) && PlayerHasSource(player, hunterTechniqueOnProcStatusEffectSourceDef.SourceType, hunterTechniqueOnProcStatusEffectSourceDef.SourceName))
			{
				ApplyConfiguredStatusEffect(player, hunterTechniqueOnProcStatusEffectSourceDef.StatusEffectName);
			}
		}
	}

	private static void ApplyConfiguredStatusEffect(Player player, string statusEffectName)
	{
		if (player == null || string.IsNullOrWhiteSpace(statusEffectName))
		{
			return;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			return;
		}
		int stableHashCode = statusEffectName.GetStableHashCode();
		StatusEffect statusEffect = sEMan.GetStatusEffect(stableHashCode);
		if (statusEffect != null)
		{
			statusEffect.ResetTime();
			LogOnProc("Reset on-proc SE '" + statusEffectName + "'.");
			return;
		}
		if (sEMan.AddStatusEffect(stableHashCode, resetTime: true, 0, 0f, -1) != null)
		{
			LogOnProc("Applied registered on-proc SE '" + statusEffectName + "'.");
			return;
		}
		StatusEffect statusEffect2 = null;
		if (_assetBundle != null)
		{
			try
			{
				statusEffect2 = _assetBundle.LoadAsset<StatusEffect>(statusEffectName);
			}
			catch (Exception arg)
			{
				LogOnProc($"Exception while loading on-proc SE '{statusEffectName}' from asset bundle: {arg}");
			}
		}
		if (statusEffect2 == null)
		{
			LogOnProc("Failed to apply on-proc SE '" + statusEffectName + "'. Not found in registered status effects or Hunter asset bundle.");
		}
		else if (sEMan.AddStatusEffect(statusEffect2, resetTime: true, 0, 0f, -1) != null)
		{
			LogOnProc("Applied bundle on-proc SE '" + statusEffectName + "'.");
		}
		else
		{
			LogOnProc("Failed to apply bundle on-proc SE '" + statusEffectName + "'.");
		}
	}

	private static void LoadTechniqueSprites()
	{
		TechniqueSprites.Clear();
		TechniqueReadySprites.Clear();
		if (_assetBundle == null)
		{
			LogAssets("AssetBundle is null. Technique sprites cannot be loaded.");
			return;
		}
		for (int i = 0; i < TechniqueDefs.Count; i++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueDef hunterTechniqueDef = TechniqueDefs[i];
			if (hunterTechniqueDef != null)
			{
				TryLoadSprite(hunterTechniqueDef.TechniqueType, hunterTechniqueDef.IconAssetName, TechniqueSprites, ready: false);
				TryLoadSprite(hunterTechniqueDef.TechniqueType, hunterTechniqueDef.ReadyIconAssetName, TechniqueReadySprites, ready: true);
			}
		}
	}

	private static void TryLoadSprite(HunterTechniqueType techniqueType, string assetName, Dictionary<HunterTechniqueType, Sprite> target, bool ready)
	{
		if (string.IsNullOrWhiteSpace(assetName) || target == null)
		{
			return;
		}
		try
		{
			Sprite sprite = _assetBundle.LoadAsset<Sprite>(assetName);
			if (sprite == null)
			{
				LogAssets("Sprite not found: " + assetName);
				return;
			}
			target[techniqueType] = sprite;
			LogAssets(string.Format("Loaded {0} sprite '{1}' for {2}.", ready ? "ready" : "normal", assetName, techniqueType));
		}
		catch (Exception arg)
		{
			LogAssets($"Exception while loading sprite '{assetName}': {arg}");
		}
	}

	private static Sprite GetTechniqueSprite(HunterTechniqueType techniqueType, bool ready)
	{
		if (ready && TechniqueReadySprites.TryGetValue(techniqueType, out var value))
		{
			return value;
		}
		if (TechniqueSprites.TryGetValue(techniqueType, out var value2))
		{
			return value2;
		}
		return null;
	}

	private static EquipmentHudPreset BuildUiPreset()
	{
		return new EquipmentHudPreset
		{
			PosX = HunterTechniqueSystemConfigs.GetUiPosX(),
			PosY = HunterTechniqueSystemConfigs.GetUiPosY(),
			IconScale = HunterTechniqueSystemConfigs.GetUiIconScale(),
			TextOffsetX = HunterTechniqueSystemConfigs.GetUiTextOffsetX(),
			TextOffsetY = HunterTechniqueSystemConfigs.GetUiTextOffsetY(),
			TextFontSize = HunterTechniqueSystemConfigs.GetUiTextFontSize(),
			TextColor = HunterTechniqueSystemConfigs.GetUiTextColor()
		};
	}

	private static void EnsureUiBuilt()
	{
		if (_initialized)
		{
			Hud instance = Hud.instance;
			if (!(instance == null) && !(instance.m_rootObject == null) && !(instance.m_statusEffectTemplate == null) && (!_uiBuilt || !(_lastHud == instance) || !(_rootObject != null)))
			{
				CleanupUi();
				_lastHud = instance;
				_rootObject = new GameObject("Hunter_Legacy_HunterTechniqueSystemUI");
				_rootRect = _rootObject.AddComponent<RectTransform>();
				_rootRect.SetParent(instance.m_rootObject.transform, worldPositionStays: false);
				_rootRect.anchorMin = Vector2.zero;
				_rootRect.anchorMax = Vector2.one;
				_rootRect.offsetMin = Vector2.zero;
				_rootRect.offsetMax = Vector2.zero;
				_rootRect.SetAsLastSibling();
				_techniqueSlot = CreateSlot("HunterTechniqueSlot");
				_uiBuilt = true;
				LogUI("Hunter Technique UI built.");
			}
		}
	}

	private static SlotRefs CreateSlot(string objectName)
	{
		RectTransform rectTransform = UnityEngine.Object.Instantiate(Hud.instance.m_statusEffectTemplate, _rootRect);
		rectTransform.gameObject.name = objectName;
		rectTransform.gameObject.SetActive(value: true);
		Image image = FindChildComponent<Image>(rectTransform, "Icon");
		Transform transform = rectTransform.Find("Cooldown");
		TMP_Text timeText = FindChildComponent<TMP_Text>(rectTransform, "TimeText");
		TMP_Text tMP_Text = FindPrimaryText(rectTransform);
		if (image != null)
		{
			image.gameObject.name = "TechniqueIcon";
			image.gameObject.SetActive(value: true);
		}
		if (tMP_Text != null)
		{
			tMP_Text.transform.SetAsLastSibling();
		}
		SlotRefs slotRefs = new SlotRefs
		{
			Root = rectTransform,
			Icon = image,
			CooldownObject = ((transform != null) ? transform.gameObject : null),
			PrimaryText = tMP_Text,
			TimeText = timeText
		};
		if (slotRefs.TimeText != null)
		{
			slotRefs.TimeText.gameObject.SetActive(value: false);
		}
		if (slotRefs.CooldownObject != null)
		{
			slotRefs.CooldownObject.SetActive(value: false);
		}
		return slotRefs;
	}

	private static void CleanupUi()
	{
		if (_rootObject != null)
		{
			UnityEngine.Object.Destroy(_rootObject);
		}
		_rootObject = null;
		_rootRect = null;
		_techniqueSlot = null;
		_uiBuilt = false;
		_lastHud = null;
		_lastUiTechnique = HunterTechniqueType.None;
		_lastUiText = string.Empty;
		_lastUiSprite = null;
	}

	private static void ManualUpdateUi()
	{
		if (!_initialized || !IsSystemEnabled())
		{
			return;
		}
		EnsureUiBuilt();
		if (!_uiBuilt || _rootObject == null || _rootRect == null)
		{
			return;
		}
		Hud instance = Hud.instance;
		if (instance == null || !instance.IsVisible() || Minimap.IsOpen())
		{
			if (_rootObject.activeSelf)
			{
				_rootObject.SetActive(value: false);
			}
			return;
		}
		if (!_rootObject.activeSelf)
		{
			if (_techniqueSlot != null) _techniqueSlot.AppliedPreset = null;
			_rootObject.SetActive(value: true);
		}
		if (!HunterTechniqueSystemConfigs.IsCustomUiEnabled())
		{
			SetSlotVisible(_techniqueSlot, visible: false);
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			SetSlotVisible(_techniqueSlot, visible: false);
			return;
		}
		HunterTechniqueController orCreateController = GetOrCreateController(localPlayer);
		if (orCreateController == null || !orCreateController.TryGetUiData(out var data))
		{
			SetSlotVisible(_techniqueSlot, visible: false);
		}
		else
		{
			UpdateTechniqueSlot(data);
		}
	}

	private static void UpdateTechniqueSlot(HunterTechniqueUIData data)
	{
		if (_techniqueSlot != null)
		{
			EquipmentHudPreset preset = BuildUiPreset();
			ApplyPreset(_techniqueSlot, preset);
			Sprite techniqueSprite = GetTechniqueSprite(data.TechniqueType, data.IsReady);
			string text = data.IsReady ? Localize("$ready_DO") : _techniqueSlot.Progress.Format(data.CurrentProgress, data.MaxProgress);
			SetSlotVisible(_techniqueSlot, visible: true);
			if (_techniqueSlot.Icon != null && _lastUiSprite != techniqueSprite)
			{
				_techniqueSlot.Icon.sprite = techniqueSprite;
				_lastUiSprite = techniqueSprite;
			}
			if (_techniqueSlot.PrimaryText != null && !string.Equals(_lastUiText, text, StringComparison.Ordinal))
			{
				_techniqueSlot.PrimaryText.text = text;
				_lastUiText = text;
			}
			if (_lastUiTechnique != data.TechniqueType)
			{
				_lastUiTechnique = data.TechniqueType;
				LogUI($"UI technique changed: {data.TechniqueType}");
			}
		}
	}

	private static void ApplyPreset(SlotRefs slot, EquipmentHudPreset preset)
	{
		if (slot != null && !(slot.Root == null) && slot.AppliedPreset != preset)
		{
			slot.Root.anchorMin = new Vector2(0f, 0f);
			slot.Root.anchorMax = new Vector2(0f, 0f);
			slot.Root.pivot = new Vector2(0f, 0f);
			slot.Root.anchoredPosition = new Vector2(preset.PosX, preset.PosY);
			slot.Root.localScale = Vector3.one * preset.IconScale;
			if (slot.Icon != null)
			{
				slot.Icon.gameObject.SetActive(value: true);
			}
			if (slot.PrimaryText != null)
			{
				slot.PrimaryText.rectTransform.anchoredPosition = new Vector2(preset.TextOffsetX, preset.TextOffsetY);
				slot.PrimaryText.enableAutoSizing = false;
				slot.PrimaryText.fontSize = preset.TextFontSize;
				slot.PrimaryText.fontSizeMin = preset.TextFontSize;
				slot.PrimaryText.fontSizeMax = preset.TextFontSize;
				slot.PrimaryText.color = ParseColorOrDefault(preset.TextColor, Color.white);
			}
			if (slot.TimeText != null)
			{
				slot.TimeText.gameObject.SetActive(value: false);
			}
			if (slot.CooldownObject != null)
			{
				slot.CooldownObject.SetActive(value: false);
			}
			slot.AppliedPreset = preset;
		}
	}

	private static Color ParseColorOrDefault(string raw, Color fallback)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return fallback;
		}
		if (ColorUtility.TryParseHtmlString(raw, out var color))
		{
			return color;
		}
		return fallback;
	}

	private static void SetSlotVisible(SlotRefs slot, bool visible)
	{
		if (!(slot?.Root == null) && slot.Root.gameObject.activeSelf != visible)
		{
			if (!visible) slot.AppliedPreset = null;
			slot.Root.gameObject.SetActive(visible);
		}
	}

	private static T FindChildComponent<T>(RectTransform root, string childName) where T : Component
	{
		if (root == null || string.IsNullOrEmpty(childName))
		{
			return null;
		}
		Transform transform = root.Find(childName);
		if (transform == null)
		{
			return null;
		}
		return transform.GetComponent<T>();
	}

	private static TMP_Text FindPrimaryText(RectTransform root)
	{
		if (root == null)
		{
			return null;
		}
		TMP_Text[] componentsInChildren = root.GetComponentsInChildren<TMP_Text>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			if (!(componentsInChildren[i] == null) && !string.Equals(componentsInChildren[i].name, "TimeText", StringComparison.Ordinal))
			{
				return componentsInChildren[i];
			}
		}
		return null;
	}

	private static void AppendStatusEffectTooltip(StatusEffect se, ref string result)
	{
		if (!_initialized || !IsSystemEnabled() || se == null)
		{
			return;
		}
		string text = BuildStatusEffectTooltipBlock(se);
		if (!string.IsNullOrEmpty(text))
		{
			if (!string.IsNullOrEmpty(result))
			{
				result += "\n";
			}
			result += text;
		}
	}

	private static void AppendItemTooltip(ItemDrop.ItemData item, ref string result)
	{
		if (!_initialized || !IsSystemEnabled() || item == null)
		{
			return;
		}
		string text = BuildItemTooltipBlock(item);
		if (!string.IsNullOrEmpty(text))
		{
			if (!string.IsNullOrEmpty(result))
			{
				result += "\n\n";
			}
			result += text;
		}
	}

	private static string BuildStatusEffectTooltipBlock(StatusEffect se)
	{
		if (se == null)
		{
			return string.Empty;
		}
		string name = se.name;
		string prefabName = Utils.GetPrefabName(name);
		List<string> list = new List<string>();
		for (int i = 0; i < ActivationSourceDefs.Count; i++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef hunterTechniqueActivationSourceDef = ActivationSourceDefs[i];
			if (hunterTechniqueActivationSourceDef != null && hunterTechniqueActivationSourceDef.SourceType == HunterTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, hunterTechniqueActivationSourceDef.SourceName))
			{
				AddActivationTooltipLine(hunterTechniqueActivationSourceDef.TechniqueType, list);
			}
		}
		for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef hunterTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
			if (hunterTechniqueProgressModifierSourceDef != null && hunterTechniqueProgressModifierSourceDef.SourceType == HunterTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, hunterTechniqueProgressModifierSourceDef.SourceName))
			{
				AddProgressModifierTooltipLine(hunterTechniqueProgressModifierSourceDef.TechniqueType, hunterTechniqueProgressModifierSourceDef.MaxProgressModifier, list);
			}
		}
		for (int k = 0; k < OnProcStatusEffectSourceDefs.Count; k++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef hunterTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[k];
			if (hunterTechniqueOnProcStatusEffectSourceDef != null && hunterTechniqueOnProcStatusEffectSourceDef.SourceType == HunterTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, hunterTechniqueOnProcStatusEffectSourceDef.SourceName))
			{
				AddOnProcTooltipLines(hunterTechniqueOnProcStatusEffectSourceDef, list);
			}
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return string.Join("\n", list);
	}

	private static string BuildItemTooltipBlock(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return string.Empty;
		}
		string itemPrefabName = GetItemPrefabName(item);
		if (string.IsNullOrEmpty(itemPrefabName))
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		for (int i = 0; i < ActivationSourceDefs.Count; i++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueActivationSourceDef hunterTechniqueActivationSourceDef = ActivationSourceDefs[i];
			if (hunterTechniqueActivationSourceDef != null && hunterTechniqueActivationSourceDef.SourceType == HunterTechniqueSourceType.Item && string.Equals(itemPrefabName, hunterTechniqueActivationSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddActivationTooltipLine(hunterTechniqueActivationSourceDef.TechniqueType, list);
			}
		}
		for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueProgressModifierSourceDef hunterTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
			if (hunterTechniqueProgressModifierSourceDef != null && hunterTechniqueProgressModifierSourceDef.SourceType == HunterTechniqueSourceType.Item && string.Equals(itemPrefabName, hunterTechniqueProgressModifierSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddProgressModifierTooltipLine(hunterTechniqueProgressModifierSourceDef.TechniqueType, hunterTechniqueProgressModifierSourceDef.MaxProgressModifier, list);
			}
		}
		for (int k = 0; k < OnProcStatusEffectSourceDefs.Count; k++)
		{
			HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef hunterTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[k];
			if (hunterTechniqueOnProcStatusEffectSourceDef != null && hunterTechniqueOnProcStatusEffectSourceDef.SourceType == HunterTechniqueSourceType.Item && string.Equals(itemPrefabName, hunterTechniqueOnProcStatusEffectSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddOnProcTooltipLines(hunterTechniqueOnProcStatusEffectSourceDef, list);
			}
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return string.Join("\n", list);
	}

	private static void AddActivationTooltipLine(HunterTechniqueType techniqueType, List<string> lines)
	{
		if (lines != null && GetTechniqueDef(techniqueType) != null)
		{
			string text = Colorize(Localize("$hunter_tooltip_activates_technique_DO") + ":", "#D0D0D0");
			string coloredTechniqueName = GetColoredTechniqueName(techniqueType);
			lines.Add(text + " " + coloredTechniqueName);
		}
	}

	private static void AddProgressModifierTooltipLine(HunterTechniqueType techniqueType, int maxProgressModifier, List<string> lines)
	{
		if (lines != null && maxProgressModifier != 0 && GetTechniqueDef(techniqueType) != null)
		{
			string coloredTechniqueName = GetColoredTechniqueName(techniqueType);
			string text = Colorize(Localize("$hunter_tooltip_max_progress_DO") + ":", "#D0D0D0");
			string text2 = Colorize(FormatIntSigned(maxProgressModifier), "orange");
			lines.Add(coloredTechniqueName + " " + text + " " + text2);
		}
	}

	private static void AddOnProcTooltipLines(HunterTechniqueSystemConfigs.HunterTechniqueOnProcStatusEffectSourceDef def, List<string> lines)
	{
		if (def == null || lines == null)
		{
			return;
		}
		string item;
		if (def.TriggerTechnique == HunterTechniqueType.Any)
		{
			item = Colorize(Localize("$hunter_tooltip_when_any_technique_triggers_DO"), "#D0D0D0");
		}
		else
		{
			string coloredTechniqueName = GetColoredTechniqueName(def.TriggerTechnique);
			item = ColorizeTechniqueTriggerText(string.Format(Localize("$hunter_tooltip_when_technique_triggers_DO"), coloredTechniqueName), coloredTechniqueName);
		}
		StatusEffect statusEffectPrefab = GetStatusEffectPrefab(def.StatusEffectName);
		string text = Colorize((statusEffectPrefab != null && !string.IsNullOrWhiteSpace(statusEffectPrefab.m_name)) ? Localize(statusEffectPrefab.m_name) : def.StatusEffectName, "orange");
		string text2 = Colorize(Localize("$hunter_tooltip_applies_DO") + ":", "#D0D0D0");
		lines.Add(item);
		lines.Add(text2 + " " + text);
		if (statusEffectPrefab != null)
		{
			string tooltipString = statusEffectPrefab.GetTooltipString();
			if (!string.IsNullOrWhiteSpace(tooltipString))
			{
				lines.Add(Localize(tooltipString));
			}
		}
	}

	private static string GetColoredTechniqueName(HunterTechniqueType techniqueType)
	{
		HunterTechniqueSystemConfigs.HunterTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
		string text = ((techniqueDef != null) ? Localize(techniqueDef.TechniqueNameKey) : techniqueType.ToString());
		return techniqueType switch
		{
			HunterTechniqueType.Archer => Colorize(text, "#429642"),
			HunterTechniqueType.Crossbowman => Colorize(text, "#C1A43D"),
			_ => text,
		};
	}

	private static string Colorize(string text, string color)
	{
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(color))
		{
			return text ?? string.Empty;
		}
		return "<color=" + color + ">" + text + "</color>";
	}

	private static string ColorizeTechniqueTriggerText(string formattedText, string coloredTechniqueName)
	{
		if (string.IsNullOrEmpty(formattedText) || string.IsNullOrEmpty(coloredTechniqueName))
		{
			return formattedText ?? string.Empty;
		}
		int num = formattedText.IndexOf(coloredTechniqueName, StringComparison.Ordinal);
		if (num < 0)
		{
			return formattedText;
		}
		string text = formattedText.Substring(0, num);
		return string.Concat(str2: Colorize(formattedText.Substring(num + coloredTechniqueName.Length), "#D0D0D0"), str0: Colorize(text, "#D0D0D0"), str1: coloredTechniqueName);
	}

	private static string GetStatusEffectDisplayName(string statusEffectName)
	{
		StatusEffect statusEffectPrefab = GetStatusEffectPrefab(statusEffectName);
		if (statusEffectPrefab != null && !string.IsNullOrWhiteSpace(statusEffectPrefab.m_name))
		{
			return Localize(statusEffectPrefab.m_name);
		}
		return statusEffectName;
	}

	private static StatusEffect GetStatusEffectPrefab(string statusEffectName)
	{
		if (string.IsNullOrWhiteSpace(statusEffectName))
		{
			return null;
		}
		if (ObjectDB.instance != null)
		{
			int stableHashCode = statusEffectName.GetStableHashCode();
			StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect(stableHashCode);
			if (statusEffect != null)
			{
				return statusEffect;
			}
		}
		if (_assetBundle != null)
		{
			try
			{
				StatusEffect statusEffect2 = _assetBundle.LoadAsset<StatusEffect>(statusEffectName);
				if (statusEffect2 != null)
				{
					return statusEffect2;
				}
			}
			catch (Exception arg)
			{
				LogTooltip($"Exception while loading tooltip SE '{statusEffectName}' from asset bundle: {arg}");
			}
		}
		return null;
	}

	private static string FormatIntSigned(int value)
	{
		if (value < 0)
		{
			return value.ToString();
		}
		return "+" + value;
	}

	private static string Localize(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return string.Empty;
		}
		if (Localization.instance == null)
		{
			return raw;
		}
		return Localization.instance.Localize(raw);
	}
}
