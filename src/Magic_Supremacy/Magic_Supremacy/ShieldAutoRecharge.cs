using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace Magic_Supremacy;

public static class ShieldAutoRecharge
{
	private static class DevLog
	{
		public const bool Enabled = false;
		public const bool Lifecycle = true;
		public const bool Detection = true;
		public const bool Cooldown = true;
		public const bool Reapply = true;
		public const bool Tooltip = true;
		public const bool Perf = false;
	}

	public sealed class ShieldAutoRechargeController : MonoBehaviour
	{
		private Player _player;
		private float _updateAccumulator;
		private readonly Dictionary<int, ShieldAutoRechargeRuntimeState> _runtimeStates = new Dictionary<int, ShieldAutoRechargeRuntimeState>();
		public void Setup(Player player)
		{
			_player = player;
			_updateAccumulator = 0f;
			_runtimeStates.Clear();
			EnsureInitialized();
			for (int i = 0; i < Defs.Count; i++)
			{
				ShieldAutoRechargeDef shieldAutoRechargeDef = Defs[i];
				if (shieldAutoRechargeDef != null && shieldAutoRechargeDef.TriggerSeHash != 0)
				{
					_runtimeStates[shieldAutoRechargeDef.TriggerSeHash] = new ShieldAutoRechargeRuntimeState();
				}
			}
			LogLifecycle($"Controller setup complete. Runtime states = {_runtimeStates.Count}");
		}

		public void ManualUpdate(float dt)
		{
			if (_player == null)
			{
				_player = GetComponent<Player>();
				if (_player == null)
				{
					return;
				}
			}
			EnsureInitialized();
			_updateAccumulator += dt;
			if (_updateAccumulator < 0.1f)
			{
				return;
			}
			float updateAccumulator = _updateAccumulator;
			_updateAccumulator = 0f;
			SEMan sEMan = _player.GetSEMan();
			if (sEMan == null)
			{
				LogPerf("Skipping update because Player.GetSEMan() returned null.");
				return;
			}
			for (int i = 0; i < Defs.Count; i++)
			{
				ShieldAutoRechargeDef shieldAutoRechargeDef = Defs[i];
				if (shieldAutoRechargeDef == null || shieldAutoRechargeDef.TriggerSeHash == 0 || shieldAutoRechargeDef.ShieldSeHash == 0)
				{
					continue;
				}
				if (!_runtimeStates.TryGetValue(shieldAutoRechargeDef.TriggerSeHash, out var value) || value == null)
				{
					value = new ShieldAutoRechargeRuntimeState();
					_runtimeStates[shieldAutoRechargeDef.TriggerSeHash] = value;
					LogPerf("Created missing runtime state for trigger '" + shieldAutoRechargeDef.TriggerSeName + "'.");
				}
				bool flag = sEMan.HaveStatusEffect(shieldAutoRechargeDef.TriggerSeHash);
				bool flag2 = sEMan.HaveStatusEffect(shieldAutoRechargeDef.ShieldSeHash);
				if (value.LastObservedTriggerActive != flag)
				{
					LogDetection($"Trigger '{shieldAutoRechargeDef.TriggerSeName}' active = {flag}");
					value.LastObservedTriggerActive = flag;
				}
				if (value.LastObservedShieldActive != flag2)
				{
					LogDetection($"Shield '{shieldAutoRechargeDef.ShieldSeName}' active = {flag2}");
					value.LastObservedShieldActive = flag2;
				}
				if (!flag)
				{
					if (flag2)
					{
						if (TryRemoveStatusEffect(_player, shieldAutoRechargeDef.ShieldSeHash, shieldAutoRechargeDef.ShieldSeName))
						{
							LogReapply("Trigger '" + shieldAutoRechargeDef.TriggerSeName + "' is gone. Removed linked shield '" + shieldAutoRechargeDef.ShieldSeName + "'.");
						}
						else
						{
							LogReapply("Trigger '" + shieldAutoRechargeDef.TriggerSeName + "' is gone. Failed to remove linked shield '" + shieldAutoRechargeDef.ShieldSeName + "'.");
						}
						flag2 = false;
						value.LastObservedShieldActive = false;
					}
					if (value.WasTriggerActiveLastTick || value.WaitingForReapply || value.ReapplyTimer > 0f)
					{
						LogLifecycle("Trigger '" + shieldAutoRechargeDef.TriggerSeName + "' lost. Resetting recharge state.");
					}
					value.WasTriggerActiveLastTick = false;
					value.WaitingForReapply = false;
					value.ReapplyTimer = 0f;
					continue;
				}
				if (!value.WasTriggerActiveLastTick)
				{
					value.WasTriggerActiveLastTick = true;
					value.WaitingForReapply = false;
					value.ReapplyTimer = 0f;
					LogLifecycle("Trigger '" + shieldAutoRechargeDef.TriggerSeName + "' became active.");
					if (!flag2)
					{
						if (TryAddStatusEffect(_player, shieldAutoRechargeDef))
						{
							LogReapply("Immediate shield apply succeeded. Trigger='" + shieldAutoRechargeDef.TriggerSeName + "', Shield='" + shieldAutoRechargeDef.ShieldSeName + "'.");
						}
						else
						{
							LogReapply($"Immediate shield apply failed. Starting cooldown. Trigger='{shieldAutoRechargeDef.TriggerSeName}', Shield='{shieldAutoRechargeDef.ShieldSeName}', Cooldown={shieldAutoRechargeDef.ReapplyCooldown:0.##}s.");
							value.WaitingForReapply = true;
							value.ReapplyTimer = Mathf.Max(0f, shieldAutoRechargeDef.ReapplyCooldown);
						}
					}
					continue;
				}
				if (flag2)
				{
					if (value.WaitingForReapply || value.ReapplyTimer > 0f)
					{
						LogCooldown("Shield '" + shieldAutoRechargeDef.ShieldSeName + "' is active again. Clearing cooldown state.");
					}
					value.WaitingForReapply = false;
					value.ReapplyTimer = 0f;
					continue;
				}
				if (!value.WaitingForReapply)
				{
					value.WaitingForReapply = true;
					value.ReapplyTimer = Mathf.Max(0f, shieldAutoRechargeDef.ReapplyCooldown);
					LogCooldown($"Shield '{shieldAutoRechargeDef.ShieldSeName}' missing while trigger '{shieldAutoRechargeDef.TriggerSeName}' is active. Starting cooldown: {shieldAutoRechargeDef.ReapplyCooldown:0.##}s.");
					continue;
				}
				value.ReapplyTimer -= updateAccumulator;
				if (value.ReapplyTimer > 0f)
				{
					continue;
				}
				bool flag3 = sEMan.HaveStatusEffect(shieldAutoRechargeDef.TriggerSeHash);
				bool flag4 = !sEMan.HaveStatusEffect(shieldAutoRechargeDef.ShieldSeHash);
				if (!flag3)
				{
					LogCooldown("Cooldown finished, but trigger '" + shieldAutoRechargeDef.TriggerSeName + "' is no longer active. Reapply cancelled.");
					value.WaitingForReapply = false;
					value.ReapplyTimer = 0f;
					value.WasTriggerActiveLastTick = false;
					continue;
				}
				if (!flag4)
				{
					LogCooldown("Cooldown finished, but shield '" + shieldAutoRechargeDef.ShieldSeName + "' is already present. Reapply skipped.");
					value.WaitingForReapply = false;
					value.ReapplyTimer = 0f;
					continue;
				}
				if (TryAddStatusEffect(_player, shieldAutoRechargeDef))
				{
					LogReapply("Cooldown reapply succeeded. Trigger='" + shieldAutoRechargeDef.TriggerSeName + "', Shield='" + shieldAutoRechargeDef.ShieldSeName + "'.");
				}
				else
				{
					LogReapply("Cooldown reapply failed. Trigger='" + shieldAutoRechargeDef.TriggerSeName + "', Shield='" + shieldAutoRechargeDef.ShieldSeName + "'.");
				}
				value.WaitingForReapply = false;
				value.ReapplyTimer = 0f;
			}
		}

		public bool TryGetRuntimeState(int triggerSeHash, out ShieldAutoRechargeRuntimeState state)
		{
			return _runtimeStates.TryGetValue(triggerSeHash, out state);
		}
	}

	public struct ShieldAutoRechargeUIData
	{
		public bool IsActive;
		public string TriggerSeName;
		public string ShieldSeName;
		public float Cooldown;
		public float RemainingTime;
		public bool IsShieldActive;
		public bool IsRecharging;
		public float NormalizedCooldown;
	}

	public sealed class ShieldAutoRechargeDef
	{
		public string TriggerSeName;
		public string ShieldSeName;
		public float ReapplyCooldown;
		public string TooltipLabelKey;
		public bool ShowShieldValue;
		public Skills.SkillType ShieldSkillType;
		public int TriggerSeHash;
		public int ShieldSeHash;
	}

	public sealed class ShieldAutoRechargeRuntimeState
	{
		public bool WasTriggerActiveLastTick;
		public bool WaitingForReapply;
		public float ReapplyTimer;
		public bool LastObservedTriggerActive;
		public bool LastObservedShieldActive;
	}

	[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
	private static class ShieldAutoRecharge_SEStats_GetTooltipString_Patch
	{
		private static void Postfix(SE_Stats __instance, ref string __result)
		{
			EnsureInitialized();
			if (__instance == null)
			{
				return;
			}
			ShieldAutoRechargeDef defByTriggerSeHash = GetDefByTriggerSeHash(__instance.NameHash());
			if (defByTriggerSeHash == null)
			{
				return;
			}
			string text = BuildTooltipBlock(Player.m_localPlayer, defByTriggerSeHash);
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			if (string.IsNullOrEmpty(__result))
			{
				__result = text;
			}
			else
			{
				if (!__result.EndsWith("\n", StringComparison.Ordinal))
				{
					__result += "\n";
				}
				__result += text;
			}
			if (!_tooltipLogOnce.Contains(defByTriggerSeHash.TriggerSeHash))
			{
				_tooltipLogOnce.Add(defByTriggerSeHash.TriggerSeHash);
				LogTooltip("Added tooltip block for trigger SE '" + defByTriggerSeHash.TriggerSeName + "' using label key '" + defByTriggerSeHash.TooltipLabelKey + "'.");
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class ShieldAutoRecharge_Player_Update_Patch
	{
		private static void Postfix(Player __instance)
		{
			EnsureInitialized();
			if (!(__instance == null) && !(__instance != Player.m_localPlayer))
			{
				ShieldAutoRechargeController orCreateController = GetOrCreateController(__instance);
				if (!(orCreateController == null))
				{
					orCreateController.ManualUpdate(Time.deltaTime);
				}
			}
		}
	}

	private const float CheckInterval = 0.1f;
	private const string LocSeconds = "$seconds_DO";
	private const string LocShieldDamage = "$se_shield_damage";
	private const string DefaultTooltipLabelKey = "$shield_auto_recharge_DO";
	private const string TooltipColor_ShieldAutoRecharge_Label = "#FFFFFF";
	private const string TooltipColor_ShieldAutoRecharge_Value = "#a19165";
	private const string TooltipColor_ShieldAutoRecharge_Seconds = "#FFFFFF";
	private static readonly List<ShieldAutoRechargeDef> Defs = new List<ShieldAutoRechargeDef>
	{
		new ShieldAutoRechargeDef
		{
			TriggerSeName = "SE_StonecallerArmor_DO",
			ShieldSeName = "SE_StonecallerShield_DO",
			ReapplyCooldown = 30f,
			TooltipLabelKey = "$shield_auto_recharge_DO",
			ShowShieldValue = true,
			ShieldSkillType = Skills.SkillType.ElementalMagic
		},
		new ShieldAutoRechargeDef
		{
			TriggerSeName = "SE_TotemcallerArmor_DO",
			ShieldSeName = "SE_TotemcallerShield_DO",
			ReapplyCooldown = 12f,
			TooltipLabelKey = "$reactive_auto_recharge_DO",
			ShowShieldValue = false,
			ShieldSkillType = Skills.SkillType.BloodMagic
		},
		new ShieldAutoRechargeDef
		{
			TriggerSeName = "SE_FirecallerArmor_DO",
			ShieldSeName = "SE_FirecallerShield_DO",
			ReapplyCooldown = 15f,
			TooltipLabelKey = "$reactive_auto_recharge_DO",
			ShowShieldValue = false,
			ShieldSkillType = Skills.SkillType.ElementalMagic
		}
	};
	private static bool _initialized;
	private static readonly HashSet<int> _tooltipLogOnce = new HashSet<int>();
	public static void Initialize()
	{
		EnsureInitialized();
	}

	private static void EnsureInitialized()
	{
		if (_initialized)
		{
			return;
		}
		for (int i = 0; i < Defs.Count; i++)
		{
			ShieldAutoRechargeDef shieldAutoRechargeDef = Defs[i];
			if (shieldAutoRechargeDef != null)
			{
				shieldAutoRechargeDef.TriggerSeHash = ((!string.IsNullOrEmpty(shieldAutoRechargeDef.TriggerSeName)) ? shieldAutoRechargeDef.TriggerSeName.GetStableHashCode() : 0);
				shieldAutoRechargeDef.ShieldSeHash = ((!string.IsNullOrEmpty(shieldAutoRechargeDef.ShieldSeName)) ? shieldAutoRechargeDef.ShieldSeName.GetStableHashCode() : 0);
				LogPerf($"Initialized def[{i}] " + $"Trigger='{shieldAutoRechargeDef.TriggerSeName}' ({shieldAutoRechargeDef.TriggerSeHash}), " + $"Shield='{shieldAutoRechargeDef.ShieldSeName}' ({shieldAutoRechargeDef.ShieldSeHash}), " + $"Cooldown={shieldAutoRechargeDef.ReapplyCooldown:0.##}, " + "TooltipLabelKey='" + shieldAutoRechargeDef.TooltipLabelKey + "', " + $"ShowShieldValue={shieldAutoRechargeDef.ShowShieldValue}, " + $"ShieldSkillType={shieldAutoRechargeDef.ShieldSkillType}");
			}
		}
		_initialized = true;
		LogLifecycle($"ShieldAutoRecharge initialized. Def count = {Defs.Count}");
	}

	private static void LogLifecycle(string msg)
	{
	}

	private static void LogDetection(string msg)
	{
	}

	private static void LogCooldown(string msg)
	{
	}

	private static void LogReapply(string msg)
	{
	}

	private static void LogTooltip(string msg)
	{
	}

	private static void LogPerf(string msg)
	{
	}

	private static string Localize(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return string.Empty;
		}
		if (Localization.instance == null)
		{
			return key;
		}
		return Localization.instance.Localize(key);
	}

	private static string ApplyColor(string raw, string hexColor)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return string.Empty;
		}
		if (string.IsNullOrEmpty(hexColor))
		{
			return raw;
		}
		return "<color=" + hexColor + ">" + raw + "</color>";
	}

	private static string FormatNumber(float value)
	{
		if (Mathf.Approximately(value, Mathf.Round(value)))
		{
			return Mathf.RoundToInt(value).ToString();
		}
		return value.ToString("0.#");
	}

	private static string BuildRechargeTooltipLine(ShieldAutoRechargeDef def)
	{
		if (def == null)
		{
			return string.Empty;
		}
		string text = ApplyColor(Localize(string.IsNullOrEmpty(def.TooltipLabelKey) ? "$shield_auto_recharge_DO" : def.TooltipLabelKey), "#FFFFFF");
		string text2 = ApplyColor(FormatNumber(def.ReapplyCooldown), "#a19165");
		string text3 = ApplyColor(Localize("$seconds_DO"), "#FFFFFF");
		return text + ": " + text2 + " " + text3;
	}

	private static float GetShieldTooltipValue(Player player, ShieldAutoRechargeDef def)
	{
		if (def == null || def.ShieldSeHash == 0)
		{
			return 0f;
		}
		if (!(GetStatusEffectAsset(def.ShieldSeHash) is SE_Shield sE_Shield))
		{
			return 0f;
		}
		float num = 0f;
		if (player != null && def.ShieldSkillType != Skills.SkillType.None)
		{
			Skills skills = player.GetSkills();
			if ((object)skills != null && (bool)skills)
			{
				num = skills.GetSkillLevel(def.ShieldSkillType);
			}
		}
		float num2 = sE_Shield.m_absorbDamage + sE_Shield.m_absorbDamagePerSkillLevel * num;
		if (Game.m_worldLevel > 0)
		{
			num2 += sE_Shield.m_absorbDamageWorldLevel * (float)Game.m_worldLevel;
		}
		LogTooltip("Shield='" + def.ShieldSeName + "', " + $"Base={sE_Shield.m_absorbDamage}, " + $"PerSkill={sE_Shield.m_absorbDamagePerSkillLevel}, " + $"Skill={def.ShieldSkillType}, " + $"SkillLevel={num:0.##}, " + $"WorldLevel={Game.m_worldLevel}, " + $"WorldBonus={sE_Shield.m_absorbDamageWorldLevel}, " + $"Final={num2:0.##}");
		return Mathf.Max(0f, num2);
	}

	private static string BuildShieldValueTooltipLine(Player player, ShieldAutoRechargeDef def)
	{
		if (def == null || !def.ShowShieldValue)
		{
			return string.Empty;
		}
		if (!(GetStatusEffectAsset(def.ShieldSeHash) is SE_Shield))
		{
			return string.Empty;
		}
		float shieldTooltipValue = GetShieldTooltipValue(player, def);
		string text = ApplyColor(Localize("$se_shield_damage"), "#FFFFFF");
		string text2 = ApplyColor(FormatNumber(shieldTooltipValue), "#a19165");
		return text + " " + text2;
	}

	private static string BuildTooltipBlock(Player player, ShieldAutoRechargeDef def)
	{
		if (def == null)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		string text = BuildRechargeTooltipLine(def);
		if (!string.IsNullOrEmpty(text))
		{
			list.Add(text);
		}
		string text2 = BuildShieldValueTooltipLine(player, def);
		if (!string.IsNullOrEmpty(text2))
		{
			list.Add(text2);
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return string.Join("\n", list);
	}

	private static ShieldAutoRechargeDef GetDefByTriggerSeHash(int triggerSeHash)
	{
		if (triggerSeHash == 0)
		{
			return null;
		}
		for (int i = 0; i < Defs.Count; i++)
		{
			ShieldAutoRechargeDef shieldAutoRechargeDef = Defs[i];
			if (shieldAutoRechargeDef != null && shieldAutoRechargeDef.TriggerSeHash == triggerSeHash)
			{
				return shieldAutoRechargeDef;
			}
		}
		return null;
	}

	private static StatusEffect GetStatusEffectAsset(int seHash)
	{
		if (seHash == 0 || ObjectDB.instance == null)
		{
			return null;
		}
		return ObjectDB.instance.GetStatusEffect(seHash);
	}

	private static bool TryAddStatusEffect(Player player, ShieldAutoRechargeDef def)
	{
		if (player == null || def == null || def.ShieldSeHash == 0)
		{
			return false;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			LogReapply("Cannot add SE '" + def.ShieldSeName + "'. Player SEMan is null.");
			return false;
		}
		StatusEffect statusEffectAsset = GetStatusEffectAsset(def.ShieldSeHash);
		if (statusEffectAsset == null)
		{
			LogReapply("Cannot add SE '" + def.ShieldSeName + "'. ObjectDB returned null.");
			return false;
		}
		float num = 0f;
		if (def.ShieldSkillType != Skills.SkillType.None)
		{
			Skills skills = player.GetSkills();
			if ((object)skills != null && (bool)skills)
			{
				num = skills.GetSkillLevel(def.ShieldSkillType);
			}
		}
		StatusEffect statusEffect = sEMan.AddStatusEffect(statusEffectAsset, resetTime: true, 1, num, -1);
		bool flag = sEMan.HaveStatusEffect(def.ShieldSeHash);
		if ((statusEffect != null) | flag)
		{
			LogReapply("AddStatusEffect succeeded. Shield='" + def.ShieldSeName + "', " + $"Skill={def.ShieldSkillType}, " + $"SkillLevel={num:0.##}");
			return true;
		}
		LogReapply("AddStatusEffect for '" + def.ShieldSeName + "' returned null and effect is still absent after call.");
		return false;
	}

	private static bool TryRemoveStatusEffect(Player player, int seHash, string seNameForLogs, bool quiet = true)
	{
		if (player == null || seHash == 0)
		{
			return false;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			LogReapply("Cannot remove SE '" + seNameForLogs + "'. Player SEMan is null.");
			return false;
		}
		if (!sEMan.RemoveStatusEffect(seHash, quiet))
		{
			LogReapply("RemoveStatusEffect returned false for '" + seNameForLogs + "'.");
			return false;
		}
		return true;
	}

	public static ShieldAutoRechargeController GetOrCreateController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		EnsureInitialized();
		ShieldAutoRechargeController shieldAutoRechargeController = player.GetComponent<ShieldAutoRechargeController>();
		if (shieldAutoRechargeController == null)
		{
			shieldAutoRechargeController = player.gameObject.AddComponent<ShieldAutoRechargeController>();
			shieldAutoRechargeController.Setup(player);
			LogLifecycle("Created ShieldAutoRechargeController on local player.");
		}
		return shieldAutoRechargeController;
	}

	public static bool TryGetController(Player player, out ShieldAutoRechargeController controller)
	{
		controller = null;
		if (player == null)
		{
			return false;
		}
		controller = player.GetComponent<ShieldAutoRechargeController>();
		return controller != null;
	}

	public static bool TryGetUIData(Player player, out List<ShieldAutoRechargeUIData> dataList)
	{
		dataList = null;
		if (!_initialized || player == null)
		{
			return false;
		}
		if (!TryGetController(player, out var controller))
		{
			return false;
		}
		SEMan sEMan = player.GetSEMan();
		if (sEMan == null)
		{
			return false;
		}
		dataList = new List<ShieldAutoRechargeUIData>();
		foreach (ShieldAutoRechargeDef def in Defs)
		{
			if (def != null && def.TriggerSeHash != 0 && def.ShieldSeHash != 0 && controller.TryGetRuntimeState(def.TriggerSeHash, out var state) && state != null && sEMan.HaveStatusEffect(def.TriggerSeHash))
			{
				bool isShieldActive = sEMan.HaveStatusEffect(def.ShieldSeHash);
				float num = Mathf.Max(0f, state.ReapplyTimer);
				float value = ((def.ReapplyCooldown > 0f) ? (1f - num / def.ReapplyCooldown) : 1f);
				dataList.Add(new ShieldAutoRechargeUIData
				{
					IsActive = true,
					TriggerSeName = def.TriggerSeName,
					ShieldSeName = def.ShieldSeName,
					Cooldown = def.ReapplyCooldown,
					RemainingTime = num,
					IsShieldActive = isShieldActive,
					IsRecharging = state.WaitingForReapply,
					NormalizedCooldown = Mathf.Clamp01(value)
				});
			}
		}
		return dataList.Count > 0;
	}

	public static bool TryGetUIDataForTrigger(Player player, string triggerSeName, out ShieldAutoRechargeUIData data)
	{
		data = default;
		if (string.IsNullOrEmpty(triggerSeName))
		{
			return false;
		}
		if (!TryGetUIData(player, out var dataList))
		{
			return false;
		}
		for (int i = 0; i < dataList.Count; i++)
		{
			if (string.Equals(dataList[i].TriggerSeName, triggerSeName, StringComparison.Ordinal))
			{
				data = dataList[i];
				return true;
			}
		}
		return false;
	}

	public static bool HasAnyActive(Player player)
	{
		if (TryGetUIData(player, out var dataList))
		{
			return dataList.Count > 0;
		}
		return false;
	}

	public static bool HasAnyRecharging(Player player)
	{
		if (!TryGetUIData(player, out var dataList))
		{
			return false;
		}
		foreach (ShieldAutoRechargeUIData item in dataList)
		{
			if (item.IsRecharging)
			{
				return true;
			}
		}
		return false;
	}
}
