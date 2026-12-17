using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ValheimCommon.Performance;

namespace Warrior_Glory;

public static class WarriorTechniqueSystem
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

	private sealed class AttackState
	{
		public Player Player;
		public WarriorTechniqueType Technique;
		public bool Armed;
		public bool Consumed;
		public bool HadValidHit;
		public float StaminaSpent;
		public float StaminaRefunded;
		public int HitEvent;
		public int LastProgressEvent = -1;
	}

	private sealed class ProjectileState
	{
		public AttackState Attack;
		public int EventId;
		public bool ProgressGranted;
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

	public sealed class WarriorTechniqueController : MonoBehaviour
	{
		private sealed class TechniqueState
		{
			public WarriorTechniqueType TechniqueType;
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
		private readonly Dictionary<WarriorTechniqueType, TechniqueState> _states = new Dictionary<WarriorTechniqueType, TechniqueState>();
		private float _sourceRefreshTimer;
		private const float SourceRefreshInterval = 0.5f;
		public void Setup(Player player)
		{
			if (!_setup)
			{
				_player = player;
				EnsureState(WarriorTechniqueType.Execution);
				EnsureState(WarriorTechniqueType.Discipline);
				EnsureState(WarriorTechniqueType.Suppression);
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

		private TechniqueState EnsureState(WarriorTechniqueType techniqueType)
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
				RefreshTechniqueState(WarriorTechniqueType.Execution, forceLog);
				RefreshTechniqueState(WarriorTechniqueType.Discipline, forceLog);
				RefreshTechniqueState(WarriorTechniqueType.Suppression, forceLog);
			}
		}

		private void RefreshTechniqueState(WarriorTechniqueType techniqueType, bool forceLog)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			WarriorTechniqueSystemConfigs.WarriorTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
			if (techniqueDef == null)
			{
				SetInactive(techniqueState, forceLog, "Missing technique definition.");
				return;
			}
			bool flag = false;
			List<string> list = new List<string>();
			for (int i = 0; i < ActivationSourceDefs.Count; i++)
			{
				WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef warriorTechniqueActivationSourceDef = ActivationSourceDefs[i];
				if (warriorTechniqueActivationSourceDef != null && warriorTechniqueActivationSourceDef.TechniqueType == techniqueType && PlayerHasSource(_player, warriorTechniqueActivationSourceDef.SourceType, warriorTechniqueActivationSourceDef.SourceName))
				{
					flag = true;
					list.Add(warriorTechniqueActivationSourceDef.SourceName);
				}
			}
			int num = 0;
			List<string> list2 = new List<string>();
			for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
			{
				WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef warriorTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
				if (warriorTechniqueProgressModifierSourceDef != null && warriorTechniqueProgressModifierSourceDef.TechniqueType == techniqueType && PlayerHasSource(_player, warriorTechniqueProgressModifierSourceDef.SourceType, warriorTechniqueProgressModifierSourceDef.SourceName))
				{
					num += warriorTechniqueProgressModifierSourceDef.MaxProgressModifier;
					list2.Add(warriorTechniqueProgressModifierSourceDef.SourceName + "(" + FormatIntSigned(warriorTechniqueProgressModifierSourceDef.MaxProgressModifier) + ")");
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

		public void RegisterSuccessfulHit(WarriorTechniqueType techniqueType, Character target)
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
				WarriorTechniqueSystemConfigs.WarriorTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
				string arg = ((techniqueDef != null) ? techniqueDef.TechniqueNameKey : techniqueType.ToString());
				LogProgress($"{techniqueType} technique ready: {arg}");
			}
			else
			{
				LogProgress($"{techniqueType} progress: {techniqueState.CurrentProgress}/{techniqueState.MaxProgress}");
			}
		}

		public bool IsTechniqueActive(WarriorTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).IsActive;
		}

		public bool IsTechniqueReady(WarriorTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			if (techniqueState.IsActive)
			{
				return techniqueState.IsReady;
			}
			return false;
		}

		public int GetCurrentProgress(WarriorTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).CurrentProgress;
		}

		public int GetMaxProgress(WarriorTechniqueType techniqueType)
		{
			return EnsureState(techniqueType).MaxProgress;
		}

		public void ResetTechniqueProgress(WarriorTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			techniqueState.CurrentProgress = 0;
			techniqueState.IsReady = false;
			LogProgress($"{techniqueType} progress reset.");
		}

		public bool TryConsumeReady(WarriorTechniqueType techniqueType)
		{
			TechniqueState techniqueState = EnsureState(techniqueType);
			if (!techniqueState.IsActive || !techniqueState.IsReady)
			{
				return false;
			}
			ResetTechniqueProgress(techniqueType);
			return true;
		}

		public bool TryGetPreferredUiTechnique(out WarriorTechniqueType techniqueType)
		{
			techniqueType = WarriorTechniqueType.None;
			if (TryGetCurrentWeaponTechnique(_player, out var techniqueType2) && IsTechniqueActive(techniqueType2))
			{
				techniqueType = techniqueType2;
				return true;
			}
			if (IsTechniqueActive(WarriorTechniqueType.Execution))
			{
				techniqueType = WarriorTechniqueType.Execution;
				return true;
			}
			if (IsTechniqueActive(WarriorTechniqueType.Discipline))
			{
				techniqueType = WarriorTechniqueType.Discipline;
				return true;
			}
			if (IsTechniqueActive(WarriorTechniqueType.Suppression))
			{
				techniqueType = WarriorTechniqueType.Suppression;
				return true;
			}
			return false;
		}

		public bool TryGetUiData(out WarriorTechniqueUIData data)
		{
			data = default;
			if (!TryGetPreferredUiTechnique(out var techniqueType))
			{
				return false;
			}
			TechniqueState techniqueState = EnsureState(techniqueType);
			WarriorTechniqueSystemConfigs.WarriorTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
			if (techniqueDef == null)
			{
				return false;
			}
			data = new WarriorTechniqueUIData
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

	public struct WarriorTechniqueUIData
	{
		public WarriorTechniqueType TechniqueType;
		public int CurrentProgress;
		public int MaxProgress;
		public bool IsReady;
		public string OwnerNameKey;
		public string TechniqueNameKey;
		public string IconAssetName;
		public string ReadyIconAssetName;
	}

	private sealed class SuppressionHitMarker
	{
		public bool Apply;
	}

	[HarmonyPatch(typeof(Character), "Awake")]
	private static class Character_Awake_Suppression_Patch
	{
		private static void Postfix(Character __instance)
		{
			ZNetView view = __instance.GetComponent<ZNetView>();
			if (view == null || !view.IsValid())
			{
				return;
			}
			view.Register("WG_SuppressionStagger", (long sender, Vector3 direction) =>
			{
				if (view.IsOwner() && !__instance.IsDead() && !__instance.IsBoss() && !(__instance.m_staggerDamageFactor <= 0f))
				{
					__instance.Stagger(direction);
				}
			});
		}
	}

	[HarmonyPatch(typeof(Character), "Damage")]
	private static class Character_Damage_Patch
	{
		private static void Prefix(Character __instance, HitData hit)
		{
			RegisterAttackHit(__instance, hit);
		}

		private static void Postfix(Character __instance, HitData hit)
		{
			if (hit == null || !SuppressionHits.TryGetValue(hit, out var value))
			{
				return;
			}
			SuppressionHits.Remove(hit);
			if (value.Apply)
			{
				ZNetView component = __instance.GetComponent<ZNetView>();
				if (component != null && component.IsValid())
				{
					component.InvokeRPC("WG_SuppressionStagger", hit.m_dir);
				}
			}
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
	private static class Attack_Start_Patch
	{
		private static void Postfix(Attack __instance, Humanoid character, ItemDrop.ItemData weapon, bool __result)
		{
			BeginAttack(__instance, character, weapon, __result);
		}
	}

	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	private static class Attack_Melee_Patch
	{
		private static void Prefix(Attack __instance, out AttackState __state)
		{
			AttackStates.TryGetValue(__instance, out __state);
			_currentMeleeAttack = __state;
			if (__state != null)
			{
				__state.HitEvent++;
			}
		}

		private static void Finalizer(Exception __exception, AttackState __state)
		{
			if (_currentMeleeAttack == __state)
			{
				_currentMeleeAttack = null;
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "DoAreaAttack")]
	private static class Attack_Area_Patch
	{
		private static void Prefix(Attack __instance, out AttackState __state)
		{
			AttackStates.TryGetValue(__instance, out __state);
			_currentMeleeAttack = __state;
			if (__state != null)
			{
				__state.HitEvent++;
			}
		}

		private static void Finalizer(Exception __exception, AttackState __state)
		{
			if (_currentMeleeAttack == __state)
			{
				_currentMeleeAttack = null;
			}
		}
	}

	[HarmonyPatch(typeof(Attack), "FireProjectileBurst")]
	private static class Attack_ProjectileBurst_Patch
	{
		private static void Prefix(Attack __instance, out AttackState __state)
		{
			AttackStates.TryGetValue(__instance, out __state);
			_currentProjectileBurst = __state;
		}

		private static void Finalizer(Exception __exception, AttackState __state)
		{
			if (_currentProjectileBurst == __state)
			{
				_currentProjectileBurst = null;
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
	private static class Projectile_Setup_Patch
	{
		private static void Postfix(Projectile __instance)
		{
			if (_currentProjectileBurst != null)
			{
				ProjectileState value = ProjectileStates.GetValue(__instance, (Projectile _) => new ProjectileState());
				value.Attack = _currentProjectileBurst;
				value.EventId = ++_currentProjectileBurst.HitEvent;
			}
		}
	}

	[HarmonyPatch(typeof(Projectile), "OnHit")]
	private static class Projectile_OnHit_Patch
	{
		private static void Prefix(Projectile __instance, out ProjectileState __state)
		{
			ProjectileStates.TryGetValue(__instance, out __state);
			_currentProjectileHit = __state;
		}

		private static void Finalizer(Exception __exception, ProjectileState __state)
		{
			if (_currentProjectileHit == __state)
			{
				_currentProjectileHit = null;
			}
		}
	}

	[HarmonyPatch(typeof(Player), "UseStamina")]
	private static class Player_UseStamina_Patch
	{
		private static void Prefix(Player __instance, out float __state)
		{
			__state = __instance.GetStamina();
		}

		private static void Postfix(Player __instance, float __state)
		{
			TrackStaminaUse(__instance, __state);
		}
	}

	[HarmonyPatch(typeof(Attack), "Update", new Type[] { typeof(float) })]
	private static class Attack_Update_Patch
	{
		private static void Prefix(Attack __instance, out AttackState __state)
		{
			AttackStates.TryGetValue(__instance, out __state);
			_staminaAttack = __state;
		}

		private static void Finalizer(Exception __exception, AttackState __state)
		{
			if (_staminaAttack == __state)
			{
				_staminaAttack = null;
			}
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
			LogUI("HUD destroyed. Warrior Technique UI cleaned up.");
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
	private const string LocTooltipActivatesTechnique = "$warrior_tooltip_activates_technique_DO";
	private const string LocTooltipMaxProgress = "$warrior_tooltip_max_progress_DO";
	private const string LocTooltipWhenAnyTechniqueTriggers = "$warrior_tooltip_when_any_technique_triggers_DO";
	private const string LocTooltipWhenTechniqueTriggers = "$warrior_tooltip_when_technique_triggers_DO";
	private const string LocTooltipApplies = "$warrior_tooltip_applies_DO";
	private const string ExecutionTechniqueColor = "#D3A359";
	private const string DisciplineTechniqueColor = "#D57B42";
	private const string SuppressionTechniqueColor = "#C23331";
	private const string TooltipLabelColor = "#D0D0D0";
	private const string TooltipValueColor = "orange";
	private const string ExecutionFxPrefabName = "";
	private const string DisciplineFxPrefabName = "";
	private const string SuppressionFxPrefabName = "";
	private static readonly Dictionary<string, WarriorTechniqueType> InternalWeaponWhitelist = new Dictionary<string, WarriorTechniqueType>(StringComparer.Ordinal);
	private static readonly HashSet<string> InternalWeaponBlacklist = new HashSet<string>(StringComparer.Ordinal);
	private static bool _initialized;
	private static AssetBundle _assetBundle;
	private static readonly FieldInfo AttackCharacterField = AccessTools.Field(typeof(Attack), "m_character");
	private static readonly FieldInfo AttackWeaponField = AccessTools.Field(typeof(Attack), "m_weapon");
	private static readonly FieldInfo AttackAmmoItemField = AccessTools.Field(typeof(Attack), "m_ammoItem");
	private static readonly FieldInfo PlayerActionQueueField = AccessTools.Field(typeof(Player), "m_actionQueue");
	private static readonly HashSet<Skills.SkillType> SupportedCustomSkills = new HashSet<Skills.SkillType>
	{
		CustomSkills.GetSkillType("Chakrams"),
		CustomSkills.GetSkillType("Throwing"),
		CustomSkills.GetSkillType("Scythes")
	};
	private static readonly ConditionalWeakTable<Attack, AttackState> AttackStates = new ConditionalWeakTable<Attack, AttackState>();
	private static readonly ConditionalWeakTable<Projectile, ProjectileState> ProjectileStates = new ConditionalWeakTable<Projectile, ProjectileState>();
	private static AttackState _currentMeleeAttack;
	private static AttackState _currentProjectileBurst;
	private static ProjectileState _currentProjectileHit;
	private static AttackState _staminaAttack;
	private static Attack _lastStartedAttack;
	private static readonly List<WarriorTechniqueSystemConfigs.WarriorTechniqueDef> TechniqueDefs = new List<WarriorTechniqueSystemConfigs.WarriorTechniqueDef>();
	private static readonly List<WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef> ActivationSourceDefs = new List<WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef>();
	private static readonly List<WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef> ProgressModifierSourceDefs = new List<WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef>();
	private static readonly List<WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef> OnProcStatusEffectSourceDefs = new List<WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef>();
	private static bool _uiBuilt;
	private static GameObject _rootObject;
	private static RectTransform _rootRect;
	private static Hud _lastHud;
	private static SlotRefs _techniqueSlot;
	private static readonly Dictionary<WarriorTechniqueType, Sprite> TechniqueSprites = new Dictionary<WarriorTechniqueType, Sprite>();
	private static readonly Dictionary<WarriorTechniqueType, Sprite> TechniqueReadySprites = new Dictionary<WarriorTechniqueType, Sprite>();
	private static WarriorTechniqueType _lastUiTechnique = WarriorTechniqueType.None;
	private static string _lastUiText = string.Empty;
	private static Sprite _lastUiSprite;
	private const string SuppressionRpcName = "WG_SuppressionStagger";
	private static readonly ConditionalWeakTable<HitData, SuppressionHitMarker> SuppressionHits = new ConditionalWeakTable<HitData, SuppressionHitMarker>();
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
		WarriorTechniqueSystemConfigs.DefinitionsChanged += OnDefinitionsChanged;
		_initialized = true;
		LogInit("WarriorTechniqueSystem initialized.");
		LogInit("Technique definitions: " + TechniqueDefs.Count);
		LogInit("Activation source definitions: " + ActivationSourceDefs.Count);
		LogInit("Progress modifier source definitions: " + ProgressModifierSourceDefs.Count);
		LogInit("On-proc status effect source definitions: " + OnProcStatusEffectSourceDefs.Count);
	}

	private static void OnDefinitionsChanged()
	{
		RebuildDefinitions();
		LoadTechniqueSprites();
		WarriorTechniqueController controller = GetController(Player.m_localPlayer);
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
		IReadOnlyList<WarriorTechniqueSystemConfigs.WarriorTechniqueDef> techniqueDefs = WarriorTechniqueSystemConfigs.GetTechniqueDefs();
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
		IReadOnlyList<WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef> activationSourceDefs = WarriorTechniqueSystemConfigs.GetActivationSourceDefs();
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
		IReadOnlyList<WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef> progressModifierSourceDefs = WarriorTechniqueSystemConfigs.GetProgressModifierSourceDefs();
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
		IReadOnlyList<WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef> onProcStatusEffectSourceDefs = WarriorTechniqueSystemConfigs.GetOnProcStatusEffectSourceDefs();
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
		if (_initialized && WarriorTechniqueSystemConfigs.IsInitialized())
		{
			return WarriorTechniqueSystemConfigs.IsSystemEnabled();
		}
		return false;
	}

	public static WarriorTechniqueController GetOrCreateController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		WarriorTechniqueController warriorTechniqueController = player.GetComponent<WarriorTechniqueController>();
		if (warriorTechniqueController == null)
		{
			warriorTechniqueController = player.gameObject.AddComponent<WarriorTechniqueController>();
			warriorTechniqueController.Setup(player);
			LogController("Created WarriorTechniqueController on player.");
		}
		return warriorTechniqueController;
	}

	public static WarriorTechniqueController GetController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		return player.GetComponent<WarriorTechniqueController>();
	}

	public static bool TryGetController(Player player, out WarriorTechniqueController controller)
	{
		controller = GetController(player);
		return controller != null;
	}

	public static WarriorTechniqueSystemConfigs.WarriorTechniqueDef GetTechniqueDef(WarriorTechniqueType techniqueType)
	{
		for (int i = 0; i < TechniqueDefs.Count; i++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueDef warriorTechniqueDef = TechniqueDefs[i];
			if (warriorTechniqueDef != null && warriorTechniqueDef.TechniqueType == techniqueType)
			{
				return warriorTechniqueDef;
			}
		}
		return null;
	}

	private static bool IsSupportedSkill(Skills.SkillType skill)
	{
		switch (skill)
		{
		case Skills.SkillType.Swords:
		case Skills.SkillType.Knives:
		case Skills.SkillType.Clubs:
		case Skills.SkillType.Polearms:
		case Skills.SkillType.Spears:
		case Skills.SkillType.Axes:
		case Skills.SkillType.Unarmed:
			return true;
		default:
			return SupportedCustomSkills.Contains(skill);
		}
	}

	private static bool TryGetTechniqueFromWeapon(ItemDrop.ItemData weapon, bool allowInternalWhitelist, out WarriorTechniqueType techniqueType)
	{
		techniqueType = WarriorTechniqueType.None;
		if (weapon?.m_shared == null)
		{
			return false;
		}
		string itemPrefabName = GetItemPrefabName(weapon);
		if (InternalWeaponBlacklist.Contains(itemPrefabName))
		{
			return false;
		}
		if (!IsSupportedSkill(weapon.m_shared.m_skillType))
		{
			return false;
		}
		WarriorTechniqueController controller = GetController(Player.m_localPlayer);
		if (controller == null)
		{
			return false;
		}
		if (controller.IsTechniqueActive(WarriorTechniqueType.Execution))
		{
			techniqueType = WarriorTechniqueType.Execution;
			return true;
		}
		if (controller.IsTechniqueActive(WarriorTechniqueType.Discipline))
		{
			techniqueType = WarriorTechniqueType.Discipline;
			return true;
		}
		if (controller.IsTechniqueActive(WarriorTechniqueType.Suppression))
		{
			techniqueType = WarriorTechniqueType.Suppression;
			return true;
		}
		return false;
	}

	private static bool TryGetCurrentWeaponTechnique(Player player, out WarriorTechniqueType techniqueType)
	{
		techniqueType = WarriorTechniqueType.None;
		if (player != null)
		{
			return TryGetTechniqueFromWeapon(player.GetCurrentWeapon(), allowInternalWhitelist: true, out techniqueType);
		}
		return false;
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

	private static bool PlayerHasSource(Player player, WarriorTechniqueSourceType sourceType, string sourceName)
	{
		if (player == null || string.IsNullOrWhiteSpace(sourceName))
		{
			return false;
		}
		return sourceType switch
		{
			WarriorTechniqueSourceType.StatusEffect => PlayerHasSourceStatusEffect(player, sourceName),
			WarriorTechniqueSourceType.Item => PlayerHasSourceItem(player, sourceName),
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

	private static void BeginAttack(Attack attack, Humanoid character, ItemDrop.ItemData weapon, bool started)
	{
		if (!started || !IsSystemEnabled() || attack == null || weapon?.m_shared == null || !(character is Player player) || player != Player.m_localPlayer || !IsSupportedSkill(weapon.m_shared.m_skillType) || (attack.m_attackType != Attack.AttackType.Horizontal && attack.m_attackType != Attack.AttackType.Vertical && attack.m_attackType != Attack.AttackType.Area && attack.m_attackType != Attack.AttackType.Projectile))
		{
			return;
		}
		WarriorTechniqueController orCreateController = GetOrCreateController(player);
		if (orCreateController == null)
		{
			return;
		}
		WarriorTechniqueType warriorTechniqueType;
		if (orCreateController.IsTechniqueActive(WarriorTechniqueType.Execution))
		{
			warriorTechniqueType = WarriorTechniqueType.Execution;
		}
		else
		{
			warriorTechniqueType = (orCreateController.IsTechniqueActive(WarriorTechniqueType.Discipline) ? WarriorTechniqueType.Discipline : (orCreateController.IsTechniqueActive(WarriorTechniqueType.Suppression) ? WarriorTechniqueType.Suppression : WarriorTechniqueType.None));
		}
		if (warriorTechniqueType != WarriorTechniqueType.None)
		{
			AttackState value = AttackStates.GetValue(attack, (Attack _) => new AttackState());
			value.Player = player;
			value.Technique = warriorTechniqueType;
			value.Armed = orCreateController.IsTechniqueReady(warriorTechniqueType);
			value.Consumed = false;
			value.HadValidHit = false;
			value.StaminaSpent = 0f;
			value.StaminaRefunded = 0f;
			value.HitEvent = 0;
			value.LastProgressEvent = -1;
			_lastStartedAttack = attack;
		}
	}

	private static bool IsValidTarget(Character target, HitData hit, AttackState state)
	{
		if (state == null || target == null || hit == null || state.Player == null)
		{
			return false;
		}
		if (target == state.Player || target.IsDead() || hit.m_damage.GetTotalDamage() <= 0f)
		{
			return false;
		}
		if (hit.GetAttacker() != state.Player || !IsSupportedSkill(hit.m_skill))
		{
			return false;
		}
		if (target is Player player && !state.Player.IsPVPEnabled() && !player.IsPVPEnabled())
		{
			return false;
		}
		return true;
	}

	private static void RegisterAttackHit(Character target, HitData hit)
	{
		AttackState attackState = _currentProjectileHit?.Attack ?? _currentMeleeAttack;
		if (!IsSystemEnabled() || !IsValidTarget(target, hit, attackState) || attackState.Player != Player.m_localPlayer)
		{
			return;
		}
		WarriorTechniqueController orCreateController = GetOrCreateController(attackState.Player);
		if (orCreateController == null)
		{
			return;
		}
		if (attackState.Armed)
		{
			if (!attackState.Consumed)
			{
				if (!orCreateController.TryConsumeReady(attackState.Technique))
				{
					return;
				}
				attackState.Consumed = true;
				SpawnTechniqueFx(attackState.Technique, attackState.Player.GetCenterPoint(), attackState.Player.transform.rotation);
				ApplyOnProcStatusEffects(attackState.Player, attackState.Technique);
			}
			if (attackState.Technique == WarriorTechniqueType.Execution)
			{
				hit.m_damage.Modify(2f);
			}
			else if (attackState.Technique == WarriorTechniqueType.Discipline)
			{
				RefundDiscipline(attackState);
			}
			else if (attackState.Technique == WarriorTechniqueType.Suppression && !target.IsBoss() && target.m_staggerDamageFactor > 0f)
			{
				SuppressionHits.GetValue(hit, (HitData _) => new SuppressionHitMarker()).Apply = true;
			}
		}
		else if (!attackState.Consumed)
		{
			if (_currentProjectileHit != null)
			{
				if (!_currentProjectileHit.ProgressGranted)
				{
					_currentProjectileHit.ProgressGranted = true;
					orCreateController.RegisterSuccessfulHit(attackState.Technique, target);
				}
			}
			else if (attackState.LastProgressEvent != attackState.HitEvent)
			{
				attackState.LastProgressEvent = attackState.HitEvent;
				orCreateController.RegisterSuccessfulHit(attackState.Technique, target);
			}
		}
		attackState.HadValidHit = true;
	}

	private static void RefundDiscipline(AttackState state)
	{
		float num = Mathf.Max(0f, state.StaminaSpent - state.StaminaRefunded);
		if (!(num <= 0f))
		{
			state.Player.AddStamina(num);
			state.StaminaRefunded += num;
		}
	}

	private static void TrackStaminaUse(Player player, float before)
	{
		if (_staminaAttack != null && !(_staminaAttack.Player != player))
		{
			float num = Mathf.Max(0f, before - player.GetStamina());
			_staminaAttack.StaminaSpent += num;
			if (_staminaAttack.Consumed && _staminaAttack.Technique == WarriorTechniqueType.Discipline)
			{
				RefundDiscipline(_staminaAttack);
			}
		}
	}

	private static void SpawnTechniqueFx(WarriorTechniqueType type, Vector3 position, Quaternion rotation)
	{
		if (!WarriorTechniqueSystemConfigs.IsTechniqueFxEnabled())
		{
			return;
		}
		string text = type switch
		{
			WarriorTechniqueType.Discipline => "",
			WarriorTechniqueType.Execution => "",
			_ => "",
		};
		if (!string.IsNullOrWhiteSpace(text))
		{
			GameObject gameObject = ZNetScene.instance?.GetPrefab(text);
			if (gameObject != null)
			{
				UnityEngine.Object.Instantiate(gameObject, position, rotation);
			}
		}
	}

	private static void ApplyOnProcStatusEffects(Player player, WarriorTechniqueType triggerTechnique)
	{
		if (!_initialized || !IsSystemEnabled() || player == null || OnProcStatusEffectSourceDefs.Count == 0)
		{
			return;
		}
		for (int i = 0; i < OnProcStatusEffectSourceDefs.Count; i++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef warriorTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[i];
			if (warriorTechniqueOnProcStatusEffectSourceDef != null && (warriorTechniqueOnProcStatusEffectSourceDef.TriggerTechnique == WarriorTechniqueType.Any || warriorTechniqueOnProcStatusEffectSourceDef.TriggerTechnique == triggerTechnique) && PlayerHasSource(player, warriorTechniqueOnProcStatusEffectSourceDef.SourceType, warriorTechniqueOnProcStatusEffectSourceDef.SourceName))
			{
				ApplyConfiguredStatusEffect(player, warriorTechniqueOnProcStatusEffectSourceDef.StatusEffectName);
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
			LogOnProc("Failed to apply on-proc SE '" + statusEffectName + "'. Not found in registered status effects or Warrior asset bundle.");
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
			WarriorTechniqueSystemConfigs.WarriorTechniqueDef warriorTechniqueDef = TechniqueDefs[i];
			if (warriorTechniqueDef != null)
			{
				TryLoadSprite(warriorTechniqueDef.TechniqueType, warriorTechniqueDef.IconAssetName, TechniqueSprites, ready: false);
				TryLoadSprite(warriorTechniqueDef.TechniqueType, warriorTechniqueDef.ReadyIconAssetName, TechniqueReadySprites, ready: true);
			}
		}
	}

	private static void TryLoadSprite(WarriorTechniqueType techniqueType, string assetName, Dictionary<WarriorTechniqueType, Sprite> target, bool ready)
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

	private static Sprite GetTechniqueSprite(WarriorTechniqueType techniqueType, bool ready)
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
			PosX = WarriorTechniqueSystemConfigs.GetUiPosX(),
			PosY = WarriorTechniqueSystemConfigs.GetUiPosY(),
			IconScale = WarriorTechniqueSystemConfigs.GetUiIconScale(),
			TextOffsetX = WarriorTechniqueSystemConfigs.GetUiTextOffsetX(),
			TextOffsetY = WarriorTechniqueSystemConfigs.GetUiTextOffsetY(),
			TextFontSize = WarriorTechniqueSystemConfigs.GetUiTextFontSize(),
			TextColor = WarriorTechniqueSystemConfigs.GetUiTextColor()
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
				_rootObject = new GameObject("Warrior_Glory_WarriorTechniqueSystemUI");
				_rootRect = _rootObject.AddComponent<RectTransform>();
				_rootRect.SetParent(instance.m_rootObject.transform, worldPositionStays: false);
				_rootRect.anchorMin = Vector2.zero;
				_rootRect.anchorMax = Vector2.one;
				_rootRect.offsetMin = Vector2.zero;
				_rootRect.offsetMax = Vector2.zero;
				_rootRect.SetAsLastSibling();
				_techniqueSlot = CreateSlot("WarriorTechniqueSlot");
				_uiBuilt = true;
				LogUI("Warrior Technique UI built.");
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
		_lastUiTechnique = WarriorTechniqueType.None;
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
		if (!WarriorTechniqueSystemConfigs.IsCustomUiEnabled())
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
		WarriorTechniqueController orCreateController = GetOrCreateController(localPlayer);
		if (orCreateController == null || !orCreateController.TryGetUiData(out var data))
		{
			SetSlotVisible(_techniqueSlot, visible: false);
		}
		else
		{
			UpdateTechniqueSlot(data);
		}
	}

	private static void UpdateTechniqueSlot(WarriorTechniqueUIData data)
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
			WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef warriorTechniqueActivationSourceDef = ActivationSourceDefs[i];
			if (warriorTechniqueActivationSourceDef != null && warriorTechniqueActivationSourceDef.SourceType == WarriorTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, warriorTechniqueActivationSourceDef.SourceName))
			{
				AddActivationTooltipLine(warriorTechniqueActivationSourceDef.TechniqueType, list);
			}
		}
		for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef warriorTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
			if (warriorTechniqueProgressModifierSourceDef != null && warriorTechniqueProgressModifierSourceDef.SourceType == WarriorTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, warriorTechniqueProgressModifierSourceDef.SourceName))
			{
				AddProgressModifierTooltipLine(warriorTechniqueProgressModifierSourceDef.TechniqueType, warriorTechniqueProgressModifierSourceDef.MaxProgressModifier, list);
			}
		}
		for (int k = 0; k < OnProcStatusEffectSourceDefs.Count; k++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef warriorTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[k];
			if (warriorTechniqueOnProcStatusEffectSourceDef != null && warriorTechniqueOnProcStatusEffectSourceDef.SourceType == WarriorTechniqueSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, warriorTechniqueOnProcStatusEffectSourceDef.SourceName))
			{
				AddOnProcTooltipLines(warriorTechniqueOnProcStatusEffectSourceDef, list);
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
			WarriorTechniqueSystemConfigs.WarriorTechniqueActivationSourceDef warriorTechniqueActivationSourceDef = ActivationSourceDefs[i];
			if (warriorTechniqueActivationSourceDef != null && warriorTechniqueActivationSourceDef.SourceType == WarriorTechniqueSourceType.Item && string.Equals(itemPrefabName, warriorTechniqueActivationSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddActivationTooltipLine(warriorTechniqueActivationSourceDef.TechniqueType, list);
			}
		}
		for (int j = 0; j < ProgressModifierSourceDefs.Count; j++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueProgressModifierSourceDef warriorTechniqueProgressModifierSourceDef = ProgressModifierSourceDefs[j];
			if (warriorTechniqueProgressModifierSourceDef != null && warriorTechniqueProgressModifierSourceDef.SourceType == WarriorTechniqueSourceType.Item && string.Equals(itemPrefabName, warriorTechniqueProgressModifierSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddProgressModifierTooltipLine(warriorTechniqueProgressModifierSourceDef.TechniqueType, warriorTechniqueProgressModifierSourceDef.MaxProgressModifier, list);
			}
		}
		for (int k = 0; k < OnProcStatusEffectSourceDefs.Count; k++)
		{
			WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef warriorTechniqueOnProcStatusEffectSourceDef = OnProcStatusEffectSourceDefs[k];
			if (warriorTechniqueOnProcStatusEffectSourceDef != null && warriorTechniqueOnProcStatusEffectSourceDef.SourceType == WarriorTechniqueSourceType.Item && string.Equals(itemPrefabName, warriorTechniqueOnProcStatusEffectSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddOnProcTooltipLines(warriorTechniqueOnProcStatusEffectSourceDef, list);
			}
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return string.Join("\n", list);
	}

	private static void AddActivationTooltipLine(WarriorTechniqueType techniqueType, List<string> lines)
	{
		if (lines != null && GetTechniqueDef(techniqueType) != null)
		{
			string text = Colorize(Localize("$warrior_tooltip_activates_technique_DO") + ":", "#D0D0D0");
			string coloredTechniqueName = GetColoredTechniqueName(techniqueType);
			lines.Add(text + " " + coloredTechniqueName);
		}
	}

	private static void AddProgressModifierTooltipLine(WarriorTechniqueType techniqueType, int maxProgressModifier, List<string> lines)
	{
		if (lines != null && maxProgressModifier != 0 && GetTechniqueDef(techniqueType) != null)
		{
			string coloredTechniqueName = GetColoredTechniqueName(techniqueType);
			string text = Colorize(Localize("$warrior_tooltip_max_progress_DO") + ":", "#D0D0D0");
			string text2 = Colorize(FormatIntSigned(maxProgressModifier), "orange");
			lines.Add(coloredTechniqueName + " " + text + " " + text2);
		}
	}

	private static void AddOnProcTooltipLines(WarriorTechniqueSystemConfigs.WarriorTechniqueOnProcStatusEffectSourceDef def, List<string> lines)
	{
		if (def == null || lines == null)
		{
			return;
		}
		string item;
		if (def.TriggerTechnique == WarriorTechniqueType.Any)
		{
			item = Colorize(Localize("$warrior_tooltip_when_any_technique_triggers_DO"), "#D0D0D0");
		}
		else
		{
			string coloredTechniqueName = GetColoredTechniqueName(def.TriggerTechnique);
			item = ColorizeTechniqueTriggerText(string.Format(Localize("$warrior_tooltip_when_technique_triggers_DO"), coloredTechniqueName), coloredTechniqueName);
		}
		StatusEffect statusEffectPrefab = GetStatusEffectPrefab(def.StatusEffectName);
		string text = Colorize((statusEffectPrefab != null && !string.IsNullOrWhiteSpace(statusEffectPrefab.m_name)) ? Localize(statusEffectPrefab.m_name) : def.StatusEffectName, "orange");
		string text2 = Colorize(Localize("$warrior_tooltip_applies_DO") + ":", "#D0D0D0");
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

	private static string GetColoredTechniqueName(WarriorTechniqueType techniqueType)
	{
		WarriorTechniqueSystemConfigs.WarriorTechniqueDef techniqueDef = GetTechniqueDef(techniqueType);
		string text = ((techniqueDef != null) ? Localize(techniqueDef.TechniqueNameKey) : techniqueType.ToString());
		return techniqueType switch
		{
			WarriorTechniqueType.Execution => Colorize(text, "#D3A359"),
			WarriorTechniqueType.Discipline => Colorize(text, "#D57B42"),
			WarriorTechniqueType.Suppression => Colorize(text, "#C23331"),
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
