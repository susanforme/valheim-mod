// Adapted for AllInOne from MidnightMods-AchievementEnabler. See Modules.md for provenance.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

namespace AchievementEnabler;

public class AchievementEnabler
{
	internal static ManualLogSource Log;

	internal static void Initialize()
	{
		Log = AllInOne.AllInOnePlugin.Log;
		ValConfig.Init();
		if (AllInOne.Settings.Dedicated) return;
		ClearCheatedItemsCommand.Register();
		global::AchievementEnabler.Logger.LogInfo("Ready.");
	}
}
internal static class AchievementGatePatches
{
	[HarmonyPatch(typeof(Achievements), "CanGetAchievements")]
	private static class StatWriteGate
	{
		private static bool Prefix(ref bool __result)
		{
			if (!ValConfig.Active) return true;
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Achievements), "IsCheatedAtAll")]
	private static class CheatedAtAllGate
	{
		private static bool Prefix(ref bool __result)
		{
			if (!ValConfig.Active) return true;
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(Achievements), "CheckMetaAchievementProgressUnlock")]
	private static class MetaAchievements
	{
		private static bool running;

		private static void Award(Achievement achievement)
		{
			if (InitializeSweep.Running)
			{
				Logger.LogDebug("'" + achievement.m_id + "' is earned by holding other achievements, and was already due.");
				Achievements.AchievementEvent(achievement, synchronize: false, showPopup: false);
			}
			else
			{
				Logger.LogInfo("Awarding '" + achievement.m_id + "', which is earned by holding other achievements.");
				Achievements.AchievementEvent(achievement);
			}
		}

		private static bool Prefix(string calleeId)
		{
			if (!ValConfig.Active) return true;
			if (running || Achievements.m_instance == null)
			{
				return false;
			}
			running = true;
			try
			{
				bool flag;
				do
				{
					flag = false;
					foreach (AchievementList achievementList in Achievements.m_instance.m_achievementLists)
					{
						foreach (Achievement achievement in achievementList.m_achievements)
						{
							if (!(achievement.m_id == calleeId) && achievement.m_otherAchievementTriggers.Count != 0 && !achievement.m_unlocked && achievement.CheckUnlocked())
							{
								Award(achievement);
								flag = true;
							}
						}
					}
				}
				while (flag);
			}
			finally
			{
				running = false;
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(Achievements), "Initialize")]
	private static class InitializeSweep
	{
		internal static bool Running;

		private static void Prefix()
		{
			if (!ValConfig.Active) return;
			Running = true;
		}

		private static void Finalizer()
		{
			Running = false;
		}
	}

	[HarmonyPatch]
	private static class BypassCheatChecks
	{
		private static readonly MethodInfo Getter = AccessTools.PropertyGetter(typeof(PlayerProfile), "s_bypassCheatChecks");

		private static bool Prepare() => Getter != null;

		private static MethodBase TargetMethod()
		{
			return Getter;
		}

		private static bool Prefix(ref bool __result)
		{
			if (!ValConfig.Active) return true;
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop), "OnCreateNew", new Type[]
	{
		typeof(ItemDrop),
		typeof(bool)
	})]
	private static class NewItemDrop
	{
		private static void Prefix(ref bool cheated)
		{
			if (!ValConfig.Active) return;
			cheated = false;
		}
	}

	[HarmonyPatch(typeof(CharacterDrop), "DropItems")]
	private static class CreatureLoot
	{
		private static void Prefix(ref bool cheated)
		{
			if (!ValConfig.Active) return;
			cheated = false;
		}
	}

	[HarmonyPatch(typeof(Inventory), "AddItem", new Type[]
	{
		typeof(string),
		typeof(int),
		typeof(int),
		typeof(int),
		typeof(long),
		typeof(string),
		typeof(bool),
		typeof(bool)
	})]
	private static class NewInventoryItem
	{
		private static void Prefix(ref bool cheated)
		{
			if (!ValConfig.Active) return;
			cheated = false;
		}
	}

	[HarmonyPatch(typeof(Terminal.ConsoleCommand), "RunAction")]
	private static class CheatCommand
	{
		private static void Prefix(Terminal.ConsoleCommand __instance, out bool __state)
		{
			__state = __instance.IsCheat;
			if (ValConfig.Active && !AllInOne.Settings.Remote) __instance.IsCheat = false;
		}

		private static void Finalizer(Terminal.ConsoleCommand __instance, bool __state)
		{
			__instance.IsCheat = __state;
		}
	}

	[HarmonyPatch(typeof(ServerOptionsGUI), "SetKeyAndValueIsCheat")]
	private static class SetKey
	{
		private static bool Prefix(ref bool __result)
		{
			if (!ValConfig.Active) return true;
			__result = false;
			return false;
		}
	}
}
internal static class AchievementsPanelPatches
{
	[HarmonyPatch(typeof(InventoryGui), "UpdateAchievementsList")]
	private static class AchievementsList
	{
		private static bool warned;

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			int num = ReplaceFieldReads(list, "m_isSecret", "IsSecret");
			int num2 = ReplaceFieldReads(list, "m_clickable", "IsClickable");
			if (!warned && num == 0)
			{
				Logger.LogWarning("Could not find the secret-achievement check in InventoryGui.UpdateAchievementsList, so secret achievements stay concealed there.");
			}
			if (!warned && num2 == 0)
			{
				Logger.LogWarning("Could not find the clickable check in InventoryGui.UpdateAchievementsList, so achievements the game keeps shut stay shut.");
			}
			warned |= num == 0 || num2 == 0;
			return list;
		}
	}

	[HarmonyPatch(typeof(AchievementsGui), "OnOpenAchievementDetails")]
	private static class AchievementDetails
	{
		private static bool warned;

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			if (ReplaceFieldReads(list, "m_isSecret", "IsSecret") == 0 && !warned)
			{
				warned = true;
				Logger.LogWarning("Could not find the secret-achievement check in AchievementsGui.OnOpenAchievementDetails, so secret achievements stay concealed there.");
			}
			return list;
		}

		private static void Prefix(AchievementsGui __instance, Achievement achievement, bool clickable, out bool __state)
		{
			__state = ValConfig.Active && clickable && !__instance.m_achievementDetails.activeSelf && !IsConcealed(achievement);
			if (__state)
			{
				GatherConcealedRequirements();
			}
		}

		private static void Postfix(AchievementDetailUnlockCondition ___m_achievementDetailsElementPrefab, RectTransform ___m_achievementDetailsListRoot, Achievement achievement, bool __state)
		{
			if (!ValConfig.Active) return;
			if (!__state || !ValConfig.ShowAllRequirements.Value)
			{
				return;
			}
			foreach (Achievement otherAchievementTrigger in achievement.m_otherAchievementTriggers)
			{
				string text = (IsConcealed(otherAchievementTrigger) ? "$inventory_achievement_secret" : otherAchievementTrigger.m_name);
				AddRow(___m_achievementDetailsElementPrefab, ___m_achievementDetailsListRoot, Localization.instance.Localize(text), otherAchievementTrigger.m_unlocked ? 1f : 0f, 1f);
			}
		}
	}

	[HarmonyPatch(typeof(AchievementsGui), "CreateStatRow")]
	private static class RequirementRow
	{
		private static bool Prefix(AchievementDetailUnlockCondition ___m_achievementDetailsElementPrefab, RectTransform ___m_achievementDetailsListRoot, string statKey, float currentAmount, float totalAmount)
		{
			if (!ValConfig.Active) return true;
			if (!ValConfig.ShowAllRequirements.Value || (currentAmount < totalAmount && concealedRequirements.Contains(statKey)))
			{
				return true;
			}
			AddRow(___m_achievementDetailsElementPrefab, ___m_achievementDetailsListRoot, RequirementName(statKey), currentAmount, totalAmount);
			return false;
		}
	}

	private static readonly HashSet<string> concealedRequirements = new HashSet<string>();

	private static bool IsSecret(Achievement achievement)
	{
		if (achievement.m_isSecret)
		{
			return !ValConfig.Active || !ValConfig.ShowSecretAchievements.Value;
		}
		return false;
	}

	private static bool IsClickable(Achievement achievement)
	{
		if (!achievement.m_clickable)
		{
			return ValConfig.Active && ValConfig.ShowAllRequirements.Value;
		}
		return true;
	}

	private static bool IsConcealed(Achievement achievement)
	{
		if (IsSecret(achievement))
		{
			return !achievement.m_unlocked;
		}
		return false;
	}

	private static void GatherConcealedRequirements()
	{
		concealedRequirements.Clear();
		foreach (AchievementList achievementList in Achievements.m_instance.m_achievementLists)
		{
			foreach (Achievement achievement in achievementList.m_achievements)
			{
				if (!IsConcealed(achievement))
				{
					continue;
				}
				foreach (Achievement.PlayerStatRequirement item in achievement.m_statTrigger)
				{
					HashSet<string> hashSet = concealedRequirements;
					PlayerStatType stat = item.m_stat;
					hashSet.Add(stat.ToString());
				}
				foreach (Achievement.EnemyStatRequirement enemyStatsTrigger in achievement.m_enemyStatsTriggers)
				{
					concealedRequirements.Add(enemyStatsTrigger.m_stat);
				}
				List<Achievement.DictStatRequirement>[] array = new List<Achievement.DictStatRequirement>[8] { achievement.m_knownWorldTriggers, achievement.m_knownWorldKeysTriggers, achievement.m_knownCommandsTriggers, achievement.m_piecePlacedTriggers, achievement.m_itemPickupTriggers, achievement.m_itemCraftTriggers, achievement.m_foodEatenTriggers, achievement.m_pickableTriggers };
				for (int i = 0; i < array.Length; i++)
				{
					foreach (Achievement.DictStatRequirement item2 in array[i])
					{
						concealedRequirements.Add(item2.m_stat);
					}
				}
			}
		}
	}

	private static int ReplaceFieldReads(List<CodeInstruction> code, string field, string replacement)
	{
		FieldInfo field2 = AccessTools.Field(typeof(Achievement), field);
		MethodInfo operand = AccessTools.Method(typeof(AchievementsPanelPatches), replacement);
		int num = 0;
		foreach (CodeInstruction item in code)
		{
			if (item.LoadsField(field2))
			{
				item.opcode = OpCodes.Call;
				item.operand = operand;
				num++;
			}
		}
		return num;
	}

	private static void AddRow(AchievementDetailUnlockCondition prefab, RectTransform root, string name, float current, float total)
	{
		AchievementDetailUnlockCondition achievementDetailUnlockCondition = UnityEngine.Object.Instantiate(prefab, root);
		achievementDetailUnlockCondition.gameObject.SetActive(value: true);
		Color color = ((current >= total) ? Color.green : Color.gray);
		achievementDetailUnlockCondition.StatName.color = color;
		achievementDetailUnlockCondition.Progress.color = color;
		achievementDetailUnlockCondition.StatName.text = name;
		achievementDetailUnlockCondition.Progress.text = $"{Mathf.FloorToInt(current)} / {total}";
	}

	private static string RequirementName(string statKey)
	{
		if (!Enum.TryParse<PlayerStatType>(statKey, out var _))
		{
			string text = Localization.instance.Localize(statKey);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
			return statKey;
		}
		string text2 = "stat_" + statKey;
		string text3 = Localization.instance.Localize("$" + text2);
		if (text3 != "[" + text2 + "]")
		{
			return text3;
		}
		string text4 = Regex.Replace(statKey, "(?<=[a-z])(?=[A-Z0-9])", " ");
		return text4.Substring(0, 1) + text4.Substring(1).ToLowerInvariant();
	}
}
internal static class AchievementStatBackfill
{
	[HarmonyPatch(typeof(PlayerProfile), "LoadPlayerFromDisk")]
	private static class CharacterLoad
	{
		private static void Postfix(PlayerProfile __instance, bool __result)
		{
			if (!ValConfig.Active) return;
			if (__result && ValConfig.BackfillAchievementStats.Value)
			{
				Backfill(__instance);
			}
		}
	}

	private const int RawStats = 0;

	private const int Any = 1;

	private static void Backfill(PlayerProfile profile)
	{
		PlayerProfile.PlayerStats[] playerStats = profile.m_playerStats;
		if (playerStats == null || playerStats.Length <= 1)
		{
			Logger.LogWarning("The character's stat tables are not the shape this game version was expected to have; left alone.");
			return;
		}
		PlayerProfile.PlayerStats playerStats2 = playerStats[0];
		PlayerProfile.PlayerStats playerStats3 = playerStats[1];
		if (playerStats2 == null || playerStats3 == null)
		{
			return;
		}
		int num = Merge(playerStats2.m_stats, playerStats3.m_stats);
		if (playerStats2.m_enemyStats != null && playerStats3.m_enemyStats != null)
		{
			for (int i = 0; i < playerStats2.m_enemyStats.Length && i < playerStats3.m_enemyStats.Length; i++)
			{
				num += Merge(playerStats2.m_enemyStats[i], playerStats3.m_enemyStats[i]);
			}
		}
		num += Merge(playerStats2.m_itemPickupStats, playerStats3.m_itemPickupStats);
		num += Merge(playerStats2.m_itemCraftStats, playerStats3.m_itemCraftStats);
		num += Merge(playerStats2.m_pickableStats, playerStats3.m_pickableStats);
		num += Merge(playerStats2.m_foodEatenStats, playerStats3.m_foodEatenStats);
		num += Merge(playerStats2.m_piecesPlacedStats, playerStats3.m_piecesPlacedStats);
		if (num > 0)
		{
			Logger.LogInfo($"Counted {num} stat(s) towards achievements on character '{profile.GetName()}' that the game had recorded but not counted.");
		}
		else
		{
			Logger.LogDebug("Nothing to count towards achievements on character '" + profile.GetName() + "'.");
		}
	}

	private static int Merge<TKey>(Dictionary<TKey, float> raw, Dictionary<TKey, float> counted)
	{
		if (raw == null || counted == null)
		{
			return 0;
		}
		int num = 0;
		foreach (KeyValuePair<TKey, float> item in raw)
		{
			if (!counted.TryGetValue(item.Key, out var value) || !(value >= item.Value))
			{
				counted[item.Key] = item.Value;
				num++;
			}
		}
		return num;
	}
}
internal static class BestStatPatches
{
	[HarmonyPatch(typeof(PlayerProfile), "SetStat")]
	private static class RecordWrite
	{
		private static bool Prefix(PlayerProfile __instance, PlayerStatType stat, float amount, bool cheated)
		{
			if (!ValConfig.Active) return true;
			if (!ValConfig.KeepBestStats.Value || !BestStats.Contains(stat))
			{
				return true;
			}
			PlayerProfile.PlayerStats[] playerStats = __instance.m_playerStats;
			if (playerStats == null || playerStats.Length <= 1)
			{
				return true;
			}
			Raise(playerStats[0].m_stats, stat, amount);
			if (Achievements.CanGetAchievements(cheated))
			{
				Raise(playerStats[1].m_stats, stat, amount);
				Raise(playerStats[Achievements.GetCurrentAchievementDifficultyIndex()].m_stats, stat, amount);
				if (playerStats[1][stat] > amount)
				{
					Logger.LogDebug($"Kept {stat} at {playerStats[1][stat]} rather than lowering it to {amount}.");
				}
				Achievements.AchievementStatSetEvent(stat, (uint)playerStats[1][stat]);
			}
			return false;
		}
	}

	[HarmonyPatch(typeof(PlayerProfile), "LoadPlayerFromDisk")]
	private static class CharacterLoad
	{
		[HarmonyPriority(200)]
		private static void Postfix(PlayerProfile __instance, bool __result)
		{
			if (!ValConfig.Active) return;
			if (__result && ValConfig.KeepBestStats.Value)
			{
				Repair(__instance);
			}
		}
	}

	private const int RawStats = 0;

	private const int Any = 1;

	private const int FirstDifficulty = 2;

	private static readonly HashSet<PlayerStatType> BestStats = FindBestStats();

	private static HashSet<PlayerStatType> FindBestStats()
	{
		HashSet<PlayerStatType> hashSet = new HashSet<PlayerStatType>
		{
			PlayerStatType.ConsecutiveDaysSurvivedMax,
			PlayerStatType.MaxComfort,
			PlayerStatType.MaxBuildingHeight,
			PlayerStatType.MaxBuildingHeightWorld
		};
		foreach (PlayerStatType value in Enum.GetValues(typeof(PlayerStatType)))
		{
			if (value.ToString().StartsWith("BuildCluster", StringComparison.Ordinal))
			{
				hashSet.Add(value);
			}
		}
		return hashSet;
	}

	private static void Repair(PlayerProfile profile)
	{
		PlayerProfile.PlayerStats[] playerStats = profile.m_playerStats;
		if (playerStats == null || playerStats.Length <= 1 || playerStats[0] == null || playerStats[1] == null)
		{
			return;
		}
		Dictionary<PlayerStatType, float> dictionary = new Dictionary<PlayerStatType, float>();
		foreach (PlayerStatType bestStat in BestStats)
		{
			dictionary[bestStat] = Get(playerStats[1].m_stats, bestStat);
		}
		StreakIntoBest(playerStats[0]);
		StreakIntoBest(playerStats[1]);
		foreach (PlayerStatType bestStat2 in BestStats)
		{
			float num = 0f;
			for (int i = 2; i < playerStats.Length; i++)
			{
				if (playerStats[i] != null)
				{
					num = Math.Max(num, Get(playerStats[i].m_stats, bestStat2));
				}
			}
			Raise(playerStats[0].m_stats, bestStat2, num);
			Raise(playerStats[1].m_stats, bestStat2, num);
		}
		List<string> list = new List<string>();
		foreach (PlayerStatType bestStat3 in BestStats)
		{
			float num2 = Get(playerStats[1].m_stats, bestStat3);
			if (num2 > dictionary[bestStat3])
			{
				list.Add($"{bestStat3} {dictionary[bestStat3]:0.#} -> {num2:0.#}");
			}
		}
		if (list.Count > 0)
		{
			Logger.LogInfo("Restored best stats on character '" + profile.GetName() + "' that the game had lowered: " + string.Join(", ", list) + ".");
		}
		else
		{
			Logger.LogDebug("No lowered best stats to restore on character '" + profile.GetName() + "'.");
		}
	}

	private static void StreakIntoBest(PlayerProfile.PlayerStats table)
	{
		if (table != null)
		{
			Raise(table.m_stats, PlayerStatType.ConsecutiveDaysSurvivedMax, Get(table.m_stats, PlayerStatType.ConsecutiveDaysSurvived));
		}
	}

	private static void Raise(Dictionary<PlayerStatType, float> stats, PlayerStatType stat, float value)
	{
		if (!stats.TryGetValue(stat, out var value2) || value2 < value)
		{
			stats[stat] = value;
		}
	}

	private static float Get(Dictionary<PlayerStatType, float> stats, PlayerStatType stat)
	{
		if (!stats.TryGetValue(stat, out var value))
		{
			return 0f;
		}
		return value;
	}
}
internal static class CheatFlagPatches
{
	[HarmonyPatch(typeof(PlayerProfile), "LoadPlayerFromDisk")]
	private static class CharacterLoad
	{
		private static void Postfix(PlayerProfile __instance, bool __result)
		{
			if (!ValConfig.Active) return;
			if (__result && __instance.m_usedCheats && ValConfig.ClearCharacterCheatFlag.Value)
			{
				__instance.m_usedCheats = false;
				Logger.LogInfo("Cleared the cheat flag on character '" + __instance.GetName() + "'.");
			}
		}
	}

	[HarmonyPatch(typeof(Achievements), "IsWorldCheated")]
	private static class WorldCheck
	{
		private static bool Prefix(ref bool __result)
		{
			if (!ValConfig.Active) return true;
			if (!ValConfig.IgnoreWorldCheatFlag.Value)
			{
				return true;
			}
			__result = false;
			return false;
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "Load", new Type[]
	{
		typeof(ZPackage),
		typeof(ItemDrop.ItemData),
		typeof(Version.Item)
	})]
	private static class ItemLoad
	{
		private static void Postfix(ItemDrop.ItemData itemData)
		{
			if (!ValConfig.Active) return;
			if (ValConfig.ClearItemCheatFlagOnLoad.Value)
			{
				itemData.m_cheated = false;
			}
		}
	}

	[HarmonyPatch]
	private static class InventoryLoad
	{
		private static IEnumerable<MethodBase> TargetMethods()
		{
			yield return AccessTools.Method(typeof(Inventory), "Load", new Type[1] { typeof(ZPackage) });
			yield return AccessTools.Method(typeof(Inventory), "Load", new Type[2]
			{
				typeof(ZPackage),
				typeof(bool)
			});
		}

		private static void Postfix(Inventory __instance)
		{
			if (!ValConfig.Active) return;
			if (!ValConfig.ClearItemCheatFlagOnLoad.Value)
			{
				return;
			}
			foreach (ItemDrop.ItemData allItem in __instance.GetAllItems())
			{
				allItem.m_cheated = false;
			}
		}
	}
}
internal static class ClearCheatedItemsCommand
{
	internal const string Name = "clearcheateditems";

	internal static void Register()
	{
		new Terminal.ConsoleCommand("clearcheateditems", Loc.T("AchievementProgress.clears_the_cheated_flag_from_every_item"), (Terminal.ConsoleEventFailable)Run, true, true, false, false, false, false, (Terminal.ConsoleOptionsFetcher)null, false, false, false);
	}

	private static object Run(Terminal.ConsoleEventArgs args)
	{
		if (!ValConfig.Active) return false;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return Loc.T("AchievementProgress.you_need_to_be_in_a_world");
		}
		List<string> list = new List<string>();
		foreach (ItemDrop.ItemData allItem in localPlayer.GetInventory().GetAllItems())
		{
			if (allItem.m_cheated)
			{
				allItem.m_cheated = false;
				string text = Localization.instance.Localize(allItem.m_shared.m_name);
				list.Add((allItem.m_stack > 1) ? $"{text} x{allItem.m_stack}" : text);
			}
		}
		if (list.Count == 0)
		{
			args.Context.AddString(Loc.T("AchievementProgress.Nothing_to_clear_none_of_the_items"));
			return true;
		}
		args.Context.AddString(Loc.T("AchievementProgress.Cleared_the_cheated_flag_from_item_s", list.Count, string.Join(", ", list)));
		Logger.LogInfo(string.Format("{0} cleared the cheated flag from {1} item(s).", "clearcheateditems", list.Count));
		return true;
	}
}
internal class Logger
{
	public static LogLevel Level = LogLevel.Info;

	public static void EnableDebugLogging(object sender, EventArgs e)
	{
		CheckEnableDebugLogging();
	}

	public static void CheckEnableDebugLogging()
	{
		if (ValConfig.EnableDebugMode.Value)
		{
			Level = LogLevel.Debug;
		}
		else
		{
			Level = LogLevel.Info;
		}
	}

	public static void SetDebugLogging(bool state)
	{
		if (state)
		{
			Level = LogLevel.Debug;
		}
		else
		{
			Level = LogLevel.Info;
		}
	}

	public static void LogDebug(string message)
	{
		if (Level >= LogLevel.Debug)
		{
			AchievementEnabler.Log.LogInfo("[DEBUG]" + message);
		}
	}

	public static void LogInfo(string message)
	{
		if (Level >= LogLevel.Info)
		{
			AchievementEnabler.Log.LogInfo(message);
		}
	}

	public static void LogWarning(string message)
	{
		if (Level >= LogLevel.Warning)
		{
			AchievementEnabler.Log.LogWarning(message);
		}
	}

	public static void LogError(string message)
	{
		if (Level >= LogLevel.Error)
		{
			AchievementEnabler.Log.LogError(message);
		}
	}
}
internal class ValConfig
{
	internal static bool Active => Enabled.Value && AllInOne.Settings.Ready;

	public static ConfigEntry<bool> Enabled;

	public static ConfigEntry<bool> EnableDebugMode;

	public static ConfigEntry<bool> ClearCharacterCheatFlag;

	public static ConfigEntry<bool> IgnoreWorldCheatFlag;

	public static ConfigEntry<bool> ClearItemCheatFlagOnLoad;

	public static ConfigEntry<bool> BackfillAchievementStats;

	public static ConfigEntry<bool> KeepBestStats;

	public static ConfigEntry<bool> ShowAllRequirements;

	public static ConfigEntry<bool> ShowSecretAchievements;

	public static ConfigEntry<bool> VanillaOnlyRequirements;

	public static void Init()
	{
		Enabled = AllInOne.Settings.Bind("Achievements - General", "Enabled", true, Loc.T("AchievementProgress.Enabled"), Loc.T("config.AchievementProgress.Enabled.help"));
		EnableDebugMode = AllInOne.Settings.Bind("Achievements - General", "EnableDebugMode", false, Loc.T("CameraModule.Verbose_Logging"), Loc.T("config.AchievementProgress.EnableDebugMode.help"));
		ClearCharacterCheatFlag = AllInOne.Settings.Bind("Achievements - CheatFlags", "ClearCharacterCheatFlag", true, Loc.T("AchievementProgress.Clear_Character_Cheat_Flag"), Loc.T("config.AchievementProgress.ClearCharacterCheatFlag.help"));
		IgnoreWorldCheatFlag = AllInOne.Settings.Bind("Achievements - CheatFlags", "IgnoreWorldCheatFlag", true, Loc.T("AchievementProgress.Ignore_World_Cheat_Flag"), Loc.T("config.AchievementProgress.IgnoreWorldCheatFlag.help"));
		ClearItemCheatFlagOnLoad = AllInOne.Settings.Bind("Achievements - CheatFlags", "ClearItemCheatFlagOnLoad", true, Loc.T("AchievementProgress.Clear_Item_Cheat_Flag_On_Load"), Loc.T("config.AchievementProgress.ClearItemCheatFlagOnLoad.help"));
		BackfillAchievementStats = AllInOne.Settings.Bind("Achievements - Achievements", "BackfillAchievementStats", true, Loc.T("AchievementProgress.Backfill_Achievement_Stats"), Loc.T("config.AchievementProgress.BackfillAchievementStats.help"));
		KeepBestStats = AllInOne.Settings.Bind("Achievements - Achievements", "KeepBestStats", true, Loc.T("AchievementProgress.Keep_Best_Stats"), Loc.T("config.AchievementProgress.KeepBestStats.help"));
		ShowAllRequirements = AllInOne.Settings.Bind("Achievements - AchievementsPanel", "ShowAllRequirements", false, Loc.T("AchievementProgress.Show_All_Requirements"), Loc.T("config.AchievementProgress.ShowAllRequirements.help"));
		ShowSecretAchievements = AllInOne.Settings.Bind("Achievements - AchievementsPanel", "ShowSecretAchievements", false, Loc.T("AchievementProgress.Show_Secret_Achievements"), Loc.T("config.AchievementProgress.ShowSecretAchievements.help"));
		VanillaOnlyRequirements = AllInOne.Settings.Bind("Achievements - Achievements", "VanillaOnlyRequirements", false, Loc.T("AchievementProgress.Vanilla_Only_Requirements"), Loc.T("config.AchievementProgress.VanillaOnlyRequirements.help"));

		Logger.CheckEnableDebugLogging();
		EnableDebugMode.SettingChanged += Logger.EnableDebugLogging;
		VanillaOnlyRequirements.SettingChanged += VanillaRequirementPatches.Reapply;
	}
}
internal static class MainMenuPatches
{
	[HarmonyPatch(typeof(FejdStartup), "SetupGui")]
	private static class ModdedLabel
	{
		private static bool warned;

		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo field = AccessTools.Field(typeof(FejdStartup), "m_moddedText");
			MethodInfo method = AccessTools.Method(typeof(GameObject), "SetActive");
			List<CodeInstruction> list = new List<CodeInstruction>(instructions);
			int num = 0;
			for (int i = 0; i + 2 < list.Count; i++)
			{
				if (list[i].LoadsField(field) && list[i + 2].Calls(method))
				{
					list[i + 1].opcode = OpCodes.Ldc_I4_1;
					list[i + 1].operand = null;
					num++;
				}
			}
			if (num == 0 && !warned)
			{
				warned = true;
				Logger.LogWarning("Could not find m_moddedText.SetActive in FejdStartup.SetupGui, so the main menu's modded label was not changed.");
			}
			return list;
		}
	}
}
internal static class VanillaRequirementPatches
{
	[HarmonyPatch(typeof(ObjectDB), "Awake")]
	private static class ObjectDBAwake
	{
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "com.jotunn.jotunn" })]
		private static void Prefix(ObjectDB __instance)
		{
			if (!ValConfig.Active) return;
			RecordItems(__instance.m_items);
		}
	}

	[HarmonyPatch(typeof(ObjectDB), "CopyOtherDB")]
	private static class ObjectDBCopy
	{
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "com.jotunn.jotunn" })]
		private static void Prefix(ObjectDB other)
		{
			if (!ValConfig.Active) return;
			RecordItems(other?.m_items);
		}
	}

	[HarmonyPatch(typeof(ZNetScene), "Awake")]
	private static class ZNetSceneAwake
	{
		[HarmonyPriority(800)]
		[HarmonyBefore(new string[] { "com.jotunn.jotunn" })]
		private static void Prefix(ZNetScene __instance)
		{
			if (!ValConfig.Active) return;
			RecordCreatures(__instance.m_prefabs);
		}
	}

	[HarmonyPatch]
	private static class Filter
	{
		private static bool Prepare()
		{
			if (Initialize != null)
			{
				return true;
			}
			Logger.LogWarning("Could not find Achievements.Initialize; VanillaOnlyRequirements will have no effect.");
			return false;
		}

		private static MethodBase TargetMethod()
		{
			return Initialize;
		}

		private static void Postfix()
		{
			if (!ValConfig.Active) return;
			if (!ValConfig.VanillaOnlyRequirements.Value || Achievements.m_instance == null)
			{
				return;
			}
			if (s_itemNames == null || s_pieceNames == null || s_creatureNames == null)
			{
				Logger.LogWarning("Vanilla content was not recorded before the achievements were set up; leaving their requirements as they are.");
				return;
			}
			foreach (AchievementList achievementList in Achievements.m_instance.m_achievementLists)
			{
				foreach (Achievement achievement in achievementList.m_achievements)
				{
					if (!achievement.m_isDynamicallyPopulated)
					{
						continue;
					}
					int num;
					int count;
					switch (achievement.m_id)
					{
					case "AllWeaponCraft":
					case "AllItemCraft":
					case "AllFoodCooked":
						num = RemoveNonVanilla(achievement, achievement.m_itemCraftTriggers, (Achievement.DictStatRequirement r) => r.m_stat, s_itemNames);
						count = achievement.m_itemCraftTriggers.Count;
						break;
					case "AllFoodEaten":
						num = RemoveNonVanilla(achievement, achievement.m_foodEatenTriggers, (Achievement.DictStatRequirement r) => r.m_stat, s_itemNames);
						count = achievement.m_foodEatenTriggers.Count;
						break;
					case "FindAllTrophies":
						num = RemoveNonVanilla(achievement, achievement.m_itemPickupTriggers, (Achievement.DictStatRequirement r) => r.m_stat, s_itemNames);
						count = achievement.m_itemPickupTriggers.Count;
						break;
					case "AllBuildPieces":
						num = RemoveNonVanilla(achievement, achievement.m_piecePlacedTriggers, (Achievement.DictStatRequirement r) => r.m_stat, s_pieceNames);
						count = achievement.m_piecePlacedTriggers.Count;
						break;
					case "KillAllCreatures":
					case "KillAllCreaturesHard":
						num = RemoveNonVanilla(achievement, achievement.m_enemyStatsTriggers, (Achievement.EnemyStatRequirement r) => r.m_stat, s_creatureNames);
						count = achievement.m_enemyStatsTriggers.Count;
						break;
					default:
						continue;
					}
					Logger.LogDebug($"{achievement.m_id}: dropped {num} non-vanilla requirements ({count} left).");
					if (num > 0 && !achievement.m_unlocked && achievement.CheckUnlocked())
					{
						Achievements.AchievementEvent(achievement, synchronize: false, showPopup: false);
						Logger.LogInfo(achievement.m_id + " is complete with only vanilla requirements; unlocked it.");
					}
				}
			}
		}

		private static int RemoveNonVanilla<T>(Achievement achievement, List<T> requirements, Func<T, string> stat, HashSet<string> vanilla)
		{
			List<string> dropped = null;
			int result = requirements.RemoveAll(delegate(T r)
			{
				string text = stat(r);
				if (text == null || vanilla.Contains(text))
				{
					return false;
				}
				(dropped ?? (dropped = new List<string>())).Add(text);
				return true;
			});
			if (dropped != null)
			{
				Logger.LogDebug(achievement.m_id + ": dropped " + string.Join(", ", dropped));
			}
			return result;
		}
	}

	private const BindingFlags AnyInstance = BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

	private const BindingFlags AnyStatic = BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

	private static readonly MethodInfo Initialize = typeof(Achievements).GetMethod("Initialize", BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);

	private static readonly FieldInfo PlatformInitialized = typeof(Achievements).GetField("m_platformInitialized", BindingFlags.DeclaredOnly | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

	private static HashSet<string> s_itemNames;

	private static HashSet<string> s_pieceNames;

	private static HashSet<string> s_creatureNames;

	public static void Reapply(object sender, EventArgs e)
	{
		if (!(Initialize == null) && !(Achievements.m_instance == null) && !(Game.instance == null) && (!(PlatformInitialized != null) || (bool)PlatformInitialized.GetValue(null)))
		{
			Initialize.Invoke(Achievements.m_instance, null);
		}
	}

	private static void RecordItems(List<GameObject> items)
	{
		if (s_itemNames != null || items == null || items.Count == 0)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>();
		HashSet<string> hashSet2 = new HashSet<string>();
		foreach (GameObject item in items)
		{
			ItemDrop itemDrop = (item ? item.GetComponent<ItemDrop>() : null);
			ItemDrop.ItemData.SharedData sharedData = ((!itemDrop) ? null : itemDrop.m_itemData?.m_shared);
			if (sharedData == null)
			{
				continue;
			}
			if (!string.IsNullOrEmpty(sharedData.m_name))
			{
				hashSet.Add(sharedData.m_name);
			}
			if (!sharedData.m_buildPieces)
			{
				continue;
			}
			foreach (GameObject piece2 in sharedData.m_buildPieces.m_pieces)
			{
				Piece piece = (piece2 ? piece2.GetComponent<Piece>() : null);
				if (piece != null && !string.IsNullOrEmpty(piece.m_name))
				{
					hashSet2.Add(piece.m_name);
				}
			}
		}
		s_itemNames = hashSet;
		s_pieceNames = hashSet2;
		Logger.LogInfo($"Recorded {hashSet.Count} vanilla items and {hashSet2.Count} vanilla build pieces.");
	}

	private static void RecordCreatures(List<GameObject> prefabs)
	{
		if (s_creatureNames != null || prefabs == null || prefabs.Count == 0)
		{
			return;
		}
		HashSet<string> hashSet = new HashSet<string>();
		foreach (GameObject prefab in prefabs)
		{
			Character character = (prefab ? prefab.GetComponent<Character>() : null);
			if (character != null && !string.IsNullOrEmpty(character.m_name))
			{
				hashSet.Add(character.m_name);
			}
		}
		s_creatureNames = hashSet;
		Logger.LogInfo($"Recorded {hashSet.Count} vanilla creatures.");
	}
}
