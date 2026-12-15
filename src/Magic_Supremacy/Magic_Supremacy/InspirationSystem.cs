using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using ServerSync;
using UnityEngine;

namespace Magic_Supremacy;

public static class InspirationSystem
{
	public sealed class InspirationController : MonoBehaviour
	{
		private Player _player;
		private float _currentProgress;
		private int _currentPoints;
		private int _currentMaxPoints;
		private bool _isActive;
		private float _lastLoggedGainPercent = float.MinValue;
		private int _lastLoggedMaxPoints = int.MinValue;
		private string _lastLoggedActiveSourcesKey = string.Empty;
		private float _suppressNotEnoughMessageUntil;
		private bool _lastSpendWasSecondary;
		private int _lastSpendCost;
		private string _lastSpendWeaponPrefabName = string.Empty;
		public void Setup(Player player)
		{
			_player = player;
			_currentProgress = 0f;
			_currentPoints = 0;
			_currentMaxPoints = GetBaseMaxPoints();
			_isActive = false;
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
			if (!IsSystemEnabled())
			{
				if (_isActive || _currentProgress > 0f || _currentPoints > 0)
				{
					Log("Inspiration system globally disabled. Resetting state.");
				}
				RemoveVisualStatusEffect();
				ResetState();
				return;
			}
			List<InspirationSourceDef> list = CollectActiveSources();
			bool flag = false;
			for (int i = 0; i < list.Count; i++)
			{
				if (list[i].ActivatesInspiration)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				if (_isActive)
				{
					Log("Inspiration system deactivated. Progress and points reset.");
				}
				RemoveVisualStatusEffect();
				ResetState();
				return;
			}
			if (!_isActive)
			{
				Log("Inspiration system activated.");
			}
			_isActive = true;
			float num = 0f;
			int num2 = 0;
			for (int j = 0; j < list.Count; j++)
			{
				num += list[j].InspirationGainPercentBonus;
				num2 += list[j].MaxInspirationBonus;
			}
			int value = GetBaseMaxPoints() + num2;
			_currentMaxPoints = Mathf.Clamp(value, 0, 8);
			if (_currentPoints > _currentMaxPoints)
			{
				Log($"Current points {_currentPoints} exceed new max {_currentMaxPoints}. Clamping.");
				_currentPoints = _currentMaxPoints;
			}
			string text = string.Join(" | ", list.ConvertAll<string>(GetSourceDisplayName));
			if (!Mathf.Approximately(_lastLoggedGainPercent, num) || _lastLoggedMaxPoints != _currentMaxPoints || !string.Equals(_lastLoggedActiveSourcesKey, text, StringComparison.Ordinal))
			{
				_lastLoggedGainPercent = num;
				_lastLoggedMaxPoints = _currentMaxPoints;
				_lastLoggedActiveSourcesKey = text;
				Log("Active sources: " + text);
				Log($"Gain bonus total: {num:0.##}%, Final max inspiration: {_currentMaxPoints}");
			}
			TickProgress(dt, num);
			RefreshVisualStatusEffect();
		}

		private List<InspirationSourceDef> CollectActiveSources()
		{
			List<InspirationSourceDef> list = new List<InspirationSourceDef>();
			for (int i = 0; i < InspirationSourceDefs.Count; i++)
			{
				InspirationSourceDef inspirationSourceDef = InspirationSourceDefs[i];
				if (HasSource(inspirationSourceDef))
				{
					list.Add(inspirationSourceDef);
				}
			}
			return list;
		}

		private bool HasSource(InspirationSourceDef def)
		{
			return def.SourceType switch
			{
				InspirationSourceType.Item => HasItemSource(def.SourceName),
				InspirationSourceType.StatusEffect => HasStatusEffectSource(def.SourceName),
				_ => false,
			};
		}

		private bool HasItemSource(string prefabName)
		{
			if (_player == null)
			{
				return false;
			}
			List<ItemDrop.ItemData> allItems = _player.GetInventory().GetAllItems();
			for (int i = 0; i < allItems.Count; i++)
			{
				ItemDrop.ItemData itemData = allItems[i];
				if (itemData.m_equipped && string.Equals(GetItemPrefabName(itemData), prefabName, StringComparison.Ordinal))
				{
					return true;
				}
			}
			return false;
		}

		private bool HasStatusEffectSource(string seName)
		{
			if (_player == null || _player.GetSEMan() == null || string.IsNullOrEmpty(seName))
			{
				return false;
			}
			return _player.GetSEMan().HaveStatusEffect(seName.GetStableHashCode());
		}

		private void TickProgress(float dt, float totalGainPercent)
		{
			if (_currentMaxPoints <= 0)
			{
				if (_currentProgress != 0f || _currentPoints != 0)
				{
					Log("Current max inspiration is 0. Resetting progress and points.");
				}
				_currentProgress = 0f;
				_currentPoints = 0;
				return;
			}
			if (_currentPoints >= _currentMaxPoints)
			{
				if (_currentProgress != 0f)
				{
					Log($"At max inspiration ({_currentPoints}/{_currentMaxPoints}), resetting progress to 0.");
				}
				_currentProgress = 0f;
				return;
			}
			float num = GetBaseGainPerSecond() * (1f + totalGainPercent / 100f);
			if (num <= 0f)
			{
				return;
			}
			_currentProgress += num * dt;
			float progressPerPoint = GetProgressPerPoint();
			while (_currentProgress >= progressPerPoint)
			{
				_currentProgress -= progressPerPoint;
				if (_currentPoints < _currentMaxPoints)
				{
					_currentPoints++;
					OnPointGained();
					Log($"Gained inspiration point. Points={_currentPoints}/{_currentMaxPoints}, Progress={_currentProgress:0.##}");
					continue;
				}
				_currentProgress = 0f;
				Log($"Reached max inspiration while processing progress. Progress reset to 0. Points={_currentPoints}/{_currentMaxPoints}");
				break;
			}
			if (_currentPoints >= _currentMaxPoints)
			{
				_currentProgress = 0f;
			}
		}

		private void OnPointGained()
		{
			if (!IsPointGainFxEnabled() || string.IsNullOrWhiteSpace("sfx_inspiration_gain_DO") || _player == null)
			{
				return;
			}
			GameObject gameObject = ((ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab("sfx_inspiration_gain_DO") : null);
			if (gameObject == null && ObjectDB.instance != null)
			{
				gameObject = ObjectDB.instance.GetItemPrefab("sfx_inspiration_gain_DO");
			}
			if (gameObject == null && Magic_SupremacyPlugin.MainAssetBundle != null)
			{
				try
				{
					gameObject = Magic_SupremacyPlugin.MainAssetBundle.LoadAsset<GameObject>("sfx_inspiration_gain_DO");
				}
				catch
				{
				}
			}
			if (gameObject == null)
			{
				Log("Point gain FX prefab not found: 'sfx_inspiration_gain_DO'.");
			}
			else
			{
				UnityEngine.Object.Instantiate(gameObject, _player.transform.position, Quaternion.identity);
			}
		}

		private void RefreshVisualStatusEffect()
		{
			if (_player == null)
			{
				return;
			}
			SEMan sEMan = _player.GetSEMan();
			if (sEMan != null && !(_visualStatusEffect == null))
			{
				int visualStatusEffectNameHash = _visualStatusEffectNameHash;
				StatusEffect statusEffect = sEMan.GetStatusEffect(visualStatusEffectNameHash);
				if (statusEffect == null)
				{
					sEMan.AddStatusEffect(_visualStatusEffect, resetTime: true, 0, 0f, -1);
					Log("Added visual SE_Inspiration_DO.");
				}
				else
				{
					statusEffect.ResetTime();
				}
			}
		}

		private void RemoveVisualStatusEffect()
		{
			if (!(_player == null))
			{
				SEMan sEMan = _player.GetSEMan();
				if (sEMan != null && !(_visualStatusEffect == null) && sEMan.RemoveStatusEffect(_visualStatusEffectNameHash, quiet: true))
				{
					Log("Removed visual SE_Inspiration_DO.");
				}
			}
		}

		public bool CanSpend(int cost)
		{
			if (!_isActive)
			{
				return cost <= 0;
			}
			if (cost <= 0)
			{
				return true;
			}
			return _currentPoints >= cost;
		}

		public bool TrySpend(int cost, bool secondaryAttack, string weaponPrefabName)
		{
			if (!_isActive)
			{
				return cost <= 0;
			}
			if (cost <= 0)
			{
				return true;
			}
			if (_currentPoints < cost)
			{
				return false;
			}
			_currentPoints -= cost;
			_suppressNotEnoughMessageUntil = Time.time + 0.35f;
			_lastSpendWasSecondary = secondaryAttack;
			_lastSpendCost = cost;
			_lastSpendWeaponPrefabName = weaponPrefabName ?? string.Empty;
			RefreshVisualStatusEffect();
			return true;
		}

		public bool ShouldSuppressNotEnoughMessage(int cost, bool secondaryAttack, string weaponPrefabName)
		{
			if (Time.time > _suppressNotEnoughMessageUntil)
			{
				return false;
			}
			if (_lastSpendWasSecondary != secondaryAttack)
			{
				return false;
			}
			if (_lastSpendCost != cost)
			{
				return false;
			}
			if (!string.Equals(_lastSpendWeaponPrefabName, weaponPrefabName ?? string.Empty, StringComparison.Ordinal))
			{
				return false;
			}
			return true;
		}

		public void ResetState()
		{
			_currentProgress = 0f;
			_currentPoints = 0;
			_currentMaxPoints = GetBaseMaxPoints();
			_isActive = false;
			_lastLoggedGainPercent = float.MinValue;
			_lastLoggedMaxPoints = int.MinValue;
			_lastLoggedActiveSourcesKey = string.Empty;
			_suppressNotEnoughMessageUntil = 0f;
			_lastSpendWasSecondary = false;
			_lastSpendCost = 0;
			_lastSpendWeaponPrefabName = string.Empty;
		}

		public int GetCurrentPoints()
		{
			return _currentPoints;
		}

		public int GetCurrentMaxPoints()
		{
			return _currentMaxPoints;
		}

		public float GetCurrentProgress()
		{
			return _currentProgress;
		}

		public bool IsActive()
		{
			return _isActive;
		}
	}

	public struct InspirationUIData
	{
		public bool IsActive;
		public int CurrentPoints;
		public int MaxPoints;
		public float Progress;
		public float ProgressMax;
		public float ProgressNormalized;
	}

	public sealed class InspirationUsageDef
	{
		public string DisplayName;
		public string PrefabName;
		public bool PrimaryUsesInspiration;
		public bool SecondaryUsesInspiration;
		public int PrimaryInspirationCost;
		public int SecondaryInspirationCost;
	}

	public enum InspirationSourceType
	{
		Item,
		StatusEffect
	}

	public sealed class InspirationSourceDef
	{
		public string DisplayName;
		public string Name;
		public InspirationSourceType SourceType;
		public string SourceName;
		public bool ActivatesInspiration;
		public float InspirationGainPercentBonus;
		public int MaxInspirationBonus;
	}

	[HarmonyPatch(typeof(StatusEffect), "GetIconText")]
	private static class Inspiration_StatusEffect_GetIconText_Patch
	{
		private static void Postfix(StatusEffect __instance, ref string __result)
		{
			if (!_initialized || !IsSystemEnabled() || __instance == null || __instance.NameHash() != _visualStatusEffectNameHash)
			{
				return;
			}
			Player localPlayer = Player.m_localPlayer;
			if ((object)localPlayer != null)
			{
				if (!TryGetController(localPlayer, out var controller) || !controller.IsActive())
				{
					__result = "";
				}
				else
				{
					__result = $"{controller.GetCurrentPoints()}/{controller.GetCurrentMaxPoints()}";
				}
			}
		}
	}

	[HarmonyPatch(typeof(StatusEffect), "GetTooltipString")]
	private static class Inspiration_StatusEffect_GetTooltipString_Patch
	{
		private static void Postfix(StatusEffect __instance, ref string __result)
		{
			if (_initialized && IsSystemEnabled() && !(__instance == null) && __instance.NameHash() == _visualStatusEffectNameHash)
			{
				Player localPlayer = Player.m_localPlayer;
				if ((object)localPlayer != null && TryGetController(localPlayer, out var controller) && controller.IsActive())
				{
					__result = Localization.instance.Localize("$se_inspiration_tooltip") + $"\n{controller.GetCurrentPoints()}/{controller.GetCurrentMaxPoints()}";
				}
			}
		}
	}

	[HarmonyPatch(typeof(Player), "Update")]
	private static class Inspiration_PlayerUpdate_Patch
	{
		private static void Postfix(Player __instance)
		{
			if (_initialized && !(__instance != Player.m_localPlayer))
			{
				InspirationController orCreateController = GetOrCreateController(__instance);
				if (!(orCreateController == null))
				{
					orCreateController.ManualUpdate(Time.deltaTime);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Humanoid), "StartAttack")]
	private static class Inspiration_Humanoid_StartAttack_Patch
	{
		private struct AttackSpendState
		{
			public bool ShouldSpend;
			public int Cost;
			public bool SecondaryAttack;
			public string WeaponPrefabName;
		}

		private static bool Prefix(Humanoid __instance, Character target, bool secondaryAttack, ref bool __result, ref AttackSpendState __state)
		{
			__state = default;
			if (!_initialized || !IsSystemEnabled())
			{
				return true;
			}
			if (!(__instance is Player player))
			{
				return true;
			}
			ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
			if (currentWeapon == null)
			{
				return true;
			}
			InspirationUsageDef usageDef = GetUsageDef(currentWeapon);
			if (usageDef == null)
			{
				return true;
			}
			bool flag = (secondaryAttack ? usageDef.SecondaryUsesInspiration : usageDef.PrimaryUsesInspiration);
			int num = (secondaryAttack ? usageDef.SecondaryInspirationCost : usageDef.PrimaryInspirationCost);
			if (!flag || num <= 0)
			{
				return true;
			}
			InspirationController orCreateController = GetOrCreateController(player);
			if (orCreateController == null)
			{
				return true;
			}
			string itemPrefabName = GetItemPrefabName(currentWeapon);
			if (!orCreateController.CanSpend(num))
			{
				if (!orCreateController.ShouldSuppressNotEnoughMessage(num, secondaryAttack, itemPrefabName))
				{
					__instance.Message(MessageHud.MessageType.Center, "$msg_not_enough_inspiration_DO");
				}
				Log(string.Format("Blocked {0} attack for {1}. Need={2}, Current={3}/{4}.", secondaryAttack ? "secondary" : "primary", itemPrefabName, num, orCreateController.GetCurrentPoints(), orCreateController.GetCurrentMaxPoints()));
				__result = false;
				return false;
			}
			__state.ShouldSpend = true;
			__state.Cost = num;
			__state.SecondaryAttack = secondaryAttack;
			__state.WeaponPrefabName = itemPrefabName;
			Log(string.Format("Allowed {0} attack for {1}. Cost={2}, Current={3}/{4}.", secondaryAttack ? "secondary" : "primary", itemPrefabName, num, orCreateController.GetCurrentPoints(), orCreateController.GetCurrentMaxPoints()));
			return true;
		}

		private static void Postfix(Humanoid __instance, bool __result, AttackSpendState __state)
		{
			if (_initialized && IsSystemEnabled() && __result && __state.ShouldSpend && __instance is Player player && TryGetController(player, out var controller) && !(controller == null))
			{
				if (controller.TrySpend(__state.Cost, __state.SecondaryAttack, __state.WeaponPrefabName))
				{
					Log(string.Format("Spent {0} inspiration on {1} attack. Weapon={2}, Remaining={3}/{4}.", __state.Cost, __state.SecondaryAttack ? "secondary" : "primary", __state.WeaponPrefabName, controller.GetCurrentPoints(), controller.GetCurrentMaxPoints()));
				}
				else
				{
					Log($"Failed to spend inspiration in Postfix for {__state.WeaponPrefabName}. Cost={__state.Cost}, Current={controller.GetCurrentPoints()}/{controller.GetCurrentMaxPoints()}.");
				}
			}
		}
	}

	[HarmonyPatch(typeof(StatusEffect), "GetTooltipString")]
	private static class Inspiration_StatusEffect_GetTooltipString_SourcePatch
	{
		private static void Postfix(StatusEffect __instance, ref string __result)
		{
			AppendStatusEffectSourceTooltip(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(SE_Stats), "GetTooltipString")]
	private static class Inspiration_SEStats_GetTooltipString_SourcePatch
	{
		private static void Postfix(SE_Stats __instance, ref string __result)
		{
			AppendStatusEffectSourceTooltip(__instance, ref __result);
		}
	}

	[HarmonyPatch(typeof(SE_Shield), "GetTooltipString")]
	private static class Inspiration_SEShield_GetTooltipString_SourcePatch
	{
		private static void Postfix(SE_Shield __instance, ref string __result)
		{
			AppendStatusEffectSourceTooltip(__instance, ref __result);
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
	private static class Inspiration_ItemTooltip_Patch
	{
		private static void Postfix(ItemDrop.ItemData item, int qualityLevel, bool crafting, float worldLevel, int stackOverride, bool appending, ref string __result)
		{
			if (_initialized && item != null)
			{
				string text = BuildItemSourceTooltipBlock(item);
				if (!string.IsNullOrEmpty(text))
				{
					__result = InsertItemSourceBlockBeforeSpecialSections(item, qualityLevel, __result, text);
				}
				string text2 = BuildUsageTooltipBlock(item);
				if (!string.IsNullOrEmpty(text2))
				{
					__result += text2;
				}
			}
		}
	}

	private const bool EnableInspirationDebugLogs = false;
	private const int AbsoluteMaxInspirationPoints = 8;
	private const string MsgNotEnoughInspiration = "$msg_not_enough_inspiration_DO";
	private const string LocItemInspirationActivates = "$item_inspiration_activates_DO";
	private const string LocItemInspirationGainSpeed = "$item_inspiration_gain_speed_DO";
	private const string LocItemInspirationMaxBonus = "$item_inspiration_max_bonus_DO";
	private const string LocItemInspirationCostsHeader = "$item_inspiration_costs_DO";
	private const string LocItemInspirationPrimaryCost = "$main_attack_DO";
	private const string LocItemInspirationSecondaryCost = "$secondary_attack_DO";
	private const string VisualStatusEffectAssetName = "SE_Inspiration_DO";
	private static StatusEffect _visualStatusEffect;
	private static int _visualStatusEffectNameHash;
	private const string InspirationPointGainFxPrefabName = "sfx_inspiration_gain_DO";
	private static bool _initialized;
	private const float NotEnoughMessageSuppressAfterSpendSeconds = 0.35f;
	private const string TooltipColor_Activates_Label = "#00E0C6";
	private const string TooltipColor_GainSpeed_Label = "#FFFFFF";
	private const string TooltipColor_GainSpeed_Value = "#00E0C6";
	private const string TooltipColor_MaxBonus_Label = "#FFFFFF";
	private const string TooltipColor_MaxBonus_Value = "#00E0C6";
	private const string TooltipColor_CostsHeader = "#00E0C6";
	private const string TooltipColor_PrimaryCost_Label = "#FFFFFF";
	private const string TooltipColor_PrimaryCost_Value = "#00E0C6";
	private const string TooltipColor_SecondaryCost_Label = "#FFFFFF";
	private const string TooltipColor_SecondaryCost_Value = "#00E0C6";
	private static readonly List<InspirationUsageDef> InspirationUsageDefs = new List<InspirationUsageDef>();
	private static readonly List<InspirationSourceDef> InspirationSourceDefs = new List<InspirationSourceDef>();
	private static void Log(string msg)
	{
	}

	internal static void Initialize(ConfigFile config, AssetBundle assetBundle, ConfigSync configSync)
	{
		if (_initialized)
		{
			Log("Initialize called more than once. Ignored.");
			return;
		}
		InspirationSystemConfigs.Initialize(config, configSync);
		if (assetBundle == null)
		{
			Log("AssetBundle is null. SE_Inspiration_DO could not be loaded.");
		}
		else
		{
			try
			{
				_visualStatusEffect = assetBundle.LoadAsset<StatusEffect>("SE_Inspiration_DO");
				if (_visualStatusEffect == null)
				{
					Log("Could not load visual status effect asset 'SE_Inspiration_DO'.");
				}
				else
				{
					_visualStatusEffectNameHash = _visualStatusEffect.NameHash();
					Log("Loaded visual status effect asset 'SE_Inspiration_DO'.");
				}
			}
			catch (Exception arg)
			{
				Log(string.Format("Exception while loading '{0}': {1}", "SE_Inspiration_DO", arg));
			}
		}
		_initialized = true;
		Log("InspirationSystem initialized.");
	}

	internal static void SetDefinitions(List<InspirationSourceDef> sources, List<InspirationUsageDef> consumers)
	{
		InspirationSourceDefs.Clear();
		InspirationUsageDefs.Clear();
		if (sources != null)
		{
			InspirationSourceDefs.AddRange(sources);
		}
		if (consumers != null)
		{
			InspirationUsageDefs.AddRange(consumers);
		}
		Log($"Definitions set. Sources={InspirationSourceDefs.Count}, Consumers={InspirationUsageDefs.Count}.");
	}

	public static bool IsSystemEnabled()
	{
		if (_initialized)
		{
			return InspirationSystemConfigs.IsSystemEnabled();
		}
		return false;
	}

	public static float GetProgressPerPoint()
	{
		return InspirationSystemConfigs.GetProgressPerPoint();
	}

	public static float GetBaseGainPerSecond()
	{
		return InspirationSystemConfigs.GetBaseGainPerSecond();
	}

	public static int GetBaseMaxPoints()
	{
		return InspirationSystemConfigs.GetBaseMaxPoints();
	}

	public static bool IsPointGainFxEnabled()
	{
		return InspirationSystemConfigs.IsPointGainFxEnabled();
	}

	public static StatusEffect GetVisualStatusEffect()
	{
		return _visualStatusEffect;
	}

	public static int GetVisualStatusEffectNameHash()
	{
		return _visualStatusEffectNameHash;
	}

	public static InspirationController GetOrCreateController(Player player)
	{
		if (player == null)
		{
			return null;
		}
		InspirationController inspirationController = player.GetComponent<InspirationController>();
		if (inspirationController == null)
		{
			inspirationController = player.gameObject.AddComponent<InspirationController>();
			inspirationController.Setup(player);
			Log("Created InspirationController on local player.");
		}
		return inspirationController;
	}

	public static bool TryGetController(Player player, out InspirationController controller)
	{
		controller = null;
		if (player == null)
		{
			return false;
		}
		controller = player.GetComponent<InspirationController>();
		return controller != null;
	}

	public static InspirationUsageDef GetUsageDef(ItemDrop.ItemData item)
	{
		string itemPrefabName = GetItemPrefabName(item);
		if (string.IsNullOrEmpty(itemPrefabName))
		{
			return null;
		}
		for (int i = 0; i < InspirationUsageDefs.Count; i++)
		{
			if (string.Equals(InspirationUsageDefs[i].PrefabName, itemPrefabName, StringComparison.Ordinal))
			{
				return InspirationUsageDefs[i];
			}
		}
		return null;
	}

	public static string GetItemPrefabName(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return string.Empty;
		}
		if (item.m_dropPrefab != null)
		{
			return item.m_dropPrefab.name;
		}
		return string.Empty;
	}

	private static string GetSourceDisplayName(InspirationSourceDef def)
	{
		return $"{def.SourceType}:{def.SourceName}";
	}

	private static string FormatPercent(float value)
	{
		if (Mathf.Approximately(value, Mathf.Round(value)))
		{
			return Mathf.RoundToInt(value).ToString();
		}
		return value.ToString("0.#");
	}

	private static string FormatPercentSigned(float value)
	{
		string text = FormatPercent(value);
		if (!(value > 0f))
		{
			return text;
		}
		return "+" + text;
	}

	private static string FormatIntSigned(int value)
	{
		if (value < 0)
		{
			return value.ToString();
		}
		return "+" + value;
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

	private static string BuildTextLine(string labelKey, string labelColor)
	{
		return ApplyColor(Localize(labelKey), labelColor);
	}

	private static string BuildStatLine(string labelKey, string value, string labelColor, string valueColor)
	{
		string text = ApplyColor(Localize(labelKey), labelColor);
		string text2 = ApplyColor(value, valueColor);
		return text + ": " + text2;
	}

	private static void AddSourceDefTooltipLines(InspirationSourceDef def, List<string> lines)
	{
		if (def != null && lines != null)
		{
			if (def.ActivatesInspiration)
			{
				lines.Add(BuildTextLine("$item_inspiration_activates_DO", "#00E0C6"));
			}
			if (!Mathf.Approximately(def.InspirationGainPercentBonus, 0f))
			{
				lines.Add(BuildStatLine("$item_inspiration_gain_speed_DO", FormatPercentSigned(def.InspirationGainPercentBonus) + "%", "#FFFFFF", "#00E0C6"));
			}
			if (def.MaxInspirationBonus != 0)
			{
				lines.Add(BuildStatLine("$item_inspiration_max_bonus_DO", FormatIntSigned(def.MaxInspirationBonus), "#FFFFFF", "#00E0C6"));
			}
		}
	}

	private static string BuildItemSourceTooltipBlock(ItemDrop.ItemData item)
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
		for (int i = 0; i < InspirationSourceDefs.Count; i++)
		{
			InspirationSourceDef inspirationSourceDef = InspirationSourceDefs[i];
			if (inspirationSourceDef != null && inspirationSourceDef.SourceType == InspirationSourceType.Item && string.Equals(itemPrefabName, inspirationSourceDef.SourceName, StringComparison.Ordinal))
			{
				AddSourceDefTooltipLines(inspirationSourceDef, list);
			}
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return "\n" + string.Join("\n", list);
	}

	private static string BuildStatusEffectSourceTooltipBlock(StatusEffect se)
	{
		if (se == null)
		{
			return string.Empty;
		}
		string name = se.name;
		string prefabName = Utils.GetPrefabName(name);
		List<string> list = new List<string>();
		for (int i = 0; i < InspirationSourceDefs.Count; i++)
		{
			InspirationSourceDef inspirationSourceDef = InspirationSourceDefs[i];
			if (inspirationSourceDef != null && inspirationSourceDef.SourceType == InspirationSourceType.StatusEffect && StatusEffectNameMatchesSource(name, prefabName, inspirationSourceDef.SourceName))
			{
				AddSourceDefTooltipLines(inspirationSourceDef, list);
			}
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		return string.Join("\n", list);
	}

	private static void AppendStatusEffectSourceTooltip(StatusEffect se, ref string result)
	{
		if (!_initialized || !IsSystemEnabled() || se == null || se.NameHash() == _visualStatusEffectNameHash)
		{
			return;
		}
		string text = BuildStatusEffectSourceTooltipBlock(se);
		if (!string.IsNullOrEmpty(text))
		{
			if (!string.IsNullOrEmpty(result))
			{
				result += "\n";
			}
			result += text;
		}
	}

	private static string BuildUsageTooltipBlock(ItemDrop.ItemData item)
	{
		if (item == null)
		{
			return string.Empty;
		}
		InspirationUsageDef usageDef = GetUsageDef(item);
		if (usageDef == null)
		{
			return string.Empty;
		}
		List<string> list = new List<string>();
		if (usageDef.PrimaryUsesInspiration && usageDef.PrimaryInspirationCost > 0)
		{
			list.Add(BuildStatLine("$main_attack_DO", usageDef.PrimaryInspirationCost.ToString(), "#FFFFFF", "#00E0C6"));
		}
		if (usageDef.SecondaryUsesInspiration && usageDef.SecondaryInspirationCost > 0)
		{
			list.Add(BuildStatLine("$secondary_attack_DO", usageDef.SecondaryInspirationCost.ToString(), "#FFFFFF", "#00E0C6"));
		}
		if (list.Count == 0)
		{
			return string.Empty;
		}
		string text = ApplyColor(Localize("$item_inspiration_costs_DO"), "#00E0C6");
		return "\n\n" + text + "\n" + string.Join("\n", list);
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

	private static string InsertItemSourceBlockBeforeSpecialSections(ItemDrop.ItemData item, int qualityLevel, string result, string block)
	{
		if (item == null || string.IsNullOrEmpty(result) || string.IsNullOrEmpty(block))
		{
			return result;
		}
		float skillLevel = 0f;
		if (Player.m_localPlayer != null && item.m_shared != null)
		{
			skillLevel = Player.m_localPlayer.GetSkillLevel(item.m_shared.m_skillType);
		}
		string statusEffectTooltip = item.GetStatusEffectTooltip(qualityLevel, skillLevel);
		string chainTooltip = item.GetChainTooltip(qualityLevel, skillLevel);
		string setStatusEffectTooltip = item.GetSetStatusEffectTooltip(qualityLevel, skillLevel);
		int num = -1;
		if (!string.IsNullOrEmpty(statusEffectTooltip))
		{
			int num2 = result.IndexOf(statusEffectTooltip, StringComparison.Ordinal);
			if (num2 >= 0)
			{
				num = ((num2 - 2 >= 0 && result.Substring(num2 - 2, 2) == "\n\n") ? (num2 - 2) : num2);
			}
		}
		if (num < 0 && !string.IsNullOrEmpty(chainTooltip))
		{
			int num3 = result.IndexOf(chainTooltip, StringComparison.Ordinal);
			if (num3 >= 0)
			{
				num = ((num3 - 2 >= 0 && result.Substring(num3 - 2, 2) == "\n\n") ? (num3 - 2) : num3);
			}
		}
		if (num < 0)
		{
			int num4 = result.IndexOf("\n$item_eitrregen_modifier:", StringComparison.Ordinal);
			if (num4 >= 0)
			{
				num = num4;
			}
		}
		if (num < 0 && !string.IsNullOrEmpty(setStatusEffectTooltip))
		{
			int num5 = result.IndexOf("\n\n$item_seteffect", StringComparison.Ordinal);
			if (num5 >= 0)
			{
				num = num5;
			}
		}
		if (num < 0)
		{
			int num6 = result.IndexOf("\n$item_fulladrenaline:", StringComparison.Ordinal);
			if (num6 >= 0)
			{
				num = num6;
			}
		}
		if (num >= 0)
		{
			return result.Insert(num, block);
		}
		return result + block;
	}

	private static string Localize(string key)
	{
		if (Localization.instance == null)
		{
			return key;
		}
		return Localization.instance.Localize(key);
	}

	public static bool TryGetUIData(Player player, out InspirationUIData data)
	{
		data = default;
		if (!_initialized || !IsSystemEnabled() || player == null)
		{
			return false;
		}
		if (!TryGetController(player, out var controller))
		{
			return false;
		}
		if (!controller.IsActive())
		{
			return false;
		}
		float progressPerPoint = GetProgressPerPoint();
		float currentProgress = controller.GetCurrentProgress();
		int currentPoints = Mathf.Clamp(controller.GetCurrentPoints(), 0, 8);
		int maxPoints = Mathf.Clamp(controller.GetCurrentMaxPoints(), 0, 8);
		data = new InspirationUIData
		{
			IsActive = true,
			CurrentPoints = currentPoints,
			MaxPoints = maxPoints,
			Progress = currentProgress,
			ProgressMax = progressPerPoint,
			ProgressNormalized = ((progressPerPoint > 0f) ? Mathf.Clamp01(currentProgress / progressPerPoint) : 0f)
		};
		return true;
	}

	public static int GetCurrentPointIndex(Player player)
	{
		if (!TryGetController(player, out var controller))
		{
			return 0;
		}
		return Mathf.Clamp(controller.GetCurrentPoints(), 0, 8);
	}

	public static bool HasActiveInspiration(Player player)
	{
		if (TryGetController(player, out var controller))
		{
			return controller.IsActive();
		}
		return false;
	}
}
