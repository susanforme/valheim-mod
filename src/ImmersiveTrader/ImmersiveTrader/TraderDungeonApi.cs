using System;
using System.Collections.Generic;
using System.Linq;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderDungeonApi
{
	public const int ApiVersion = 1;

	private const string KeyPrefix = "it_dungeon_";

	private static readonly List<TraderDungeon> dungeons = new List<TraderDungeon>();

	private static ZNet? synced;

	public static void Register(TraderDungeon dungeon)
	{
		if (dungeon != null && !string.IsNullOrEmpty(dungeon.Id))
		{
			dungeons.RemoveAll((TraderDungeon d) => d.Id == dungeon.Id);
			dungeons.Add(dungeon);
			Plugin.Log.LogDebug("TraderDungeonApi: dungeon '" + dungeon.Id + "' registered for trader '" + dungeon.TraderId + "'.");
		}
	}

	public static IReadOnlyList<TraderDungeon> ForTrader(string traderId)
	{
		return dungeons.Where((TraderDungeon d) => d.TraderId == traderId).ToList();
	}

	public static IReadOnlyList<TraderDungeon> All()
	{
		return dungeons.ToList();
	}

	private static string GroupOf(TraderDungeon dungeon)
	{
		if (!string.IsNullOrEmpty(dungeon.CooldownGroup))
		{
			return dungeon.CooldownGroup;
		}
		return dungeon.Id;
	}

	private static string WorldId()
	{
		if (ZNet.World == null)
		{
			return "0";
		}
		return ZNet.World.m_uid.ToString();
	}

	private static string KeyOf(TraderDungeon dungeon)
	{
		return "it_dungeon_" + GroupOf(dungeon) + "@" + WorldId();
	}

	private static bool TryStored(Player player, TraderDungeon dungeon, out string stored)
	{
		string key = KeyOf(dungeon);
		if (player.m_customData.TryGetValue(key, out stored))
		{
			return true;
		}
		string key2 = "it_dungeon_" + GroupOf(dungeon);
		if (CharacterScope.TakesOld && player.m_customData.TryGetValue(key2, out stored))
		{
			player.m_customData[key] = stored;
			player.m_customData.Remove(key2);
			return true;
		}
		return false;
	}

	public static void ResetCooldown(Player player, string dungeonId)
	{
		if (!player)
		{
			return;
		}
		TraderDungeon traderDungeon = dungeons.FirstOrDefault((TraderDungeon d) => d.Id == dungeonId);
		if (traderDungeon == null)
		{
			player.m_customData.Remove("it_dungeon_" + dungeonId);
			return;
		}
		player.m_customData.Remove(KeyOf(traderDungeon));
		if (CharacterScope.TakesOld)
		{
			player.m_customData.Remove("it_dungeon_" + GroupOf(traderDungeon));
		}
		MultiplayerNetwork.SetDungeonCooldown(player, GroupOf(traderDungeon), -1);
	}

	internal static int EndCooldowns(Player player, int uptoDay)
	{
		if (!player)
		{
			return 0;
		}
		int num = 0;
		foreach (string item in Groups())
		{
			string[] array = ((!CharacterScope.TakesOld) ? new string[1] { "it_dungeon_" + item + "@" + WorldId() } : new string[2]
			{
				"it_dungeon_" + item + "@" + WorldId(),
				"it_dungeon_" + item
			});
			foreach (string key in array)
			{
				if (player.m_customData.TryGetValue(key, out var value) && (!int.TryParse(value, out var result) || result <= uptoDay))
				{
					player.m_customData.Remove(key);
					num++;
				}
			}
		}
		return num;
	}

	internal static IEnumerable<string> Groups()
	{
		return dungeons.Select(GroupOf).Distinct().ToList();
	}

	internal static void Adopt(Player player, string group, int day)
	{
		if ((bool)player && Groups().Contains(group))
		{
			string key = "it_dungeon_" + group + "@" + WorldId();
			if (!player.m_customData.TryGetValue(key, out var value) || !int.TryParse(value, out var result) || result < day)
			{
				player.m_customData[key] = day.ToString();
			}
		}
	}

	private static void EnsureSynced(Player player)
	{
		if (!player || ZNet.instance == null || synced == ZNet.instance)
		{
			return;
		}
		synced = ZNet.instance;
		List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
		foreach (string item in Groups())
		{
			if (player.m_customData.TryGetValue("it_dungeon_" + item + "@" + WorldId(), out var value) && int.TryParse(value, out var result))
			{
				list.Add(new KeyValuePair<string, int>(item, result));
			}
		}
		try
		{
			MultiplayerNetwork.SyncDungeonCooldowns(player, list);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Dungeon cooldowns not synced: " + ex.Message);
		}
	}

	public static int Today()
	{
		if (!EnvMan.instance)
		{
			return 0;
		}
		return EnvMan.instance.GetDay();
	}

	public static int DaysLeft(Player player, TraderDungeon dungeon)
	{
		EnsureSynced(player);
		if (!player || dungeon == null || !TryStored(player, dungeon, out string stored) || !int.TryParse(stored, out var result))
		{
			return 0;
		}
		int currentCooldownDays = dungeon.CurrentCooldownDays;
		if (currentCooldownDays > 0)
		{
			return (int)Math.Min(2147483647L, Math.Max(0L, (long)result + (long)currentCooldownDays - Today()));
		}
		return 0;
	}

	public static bool Chooses(TraderDungeon dungeon)
	{
		if (dungeon.LevelReputation != null)
		{
			return dungeon.LevelReputation.Length != 0;
		}
		return false;
	}

	public static int NeededReputation(TraderDungeon dungeon, int level)
	{
		if (Chooses(dungeon))
		{
			return dungeon.LevelReputation[Mathf.Clamp(level, 1, dungeon.LevelReputation.Length) - 1];
		}
		if (dungeon.RequiredReputation <= 0)
		{
			return Mathf.Clamp(dungeon.Difficulty, 1, 4);
		}
		return dungeon.RequiredReputation;
	}

	public static bool Allowed(TraderDungeon dungeon, int level)
	{
		return QuestProgress.RepLevel(dungeon.TraderId) >= NeededReputation(dungeon, level);
	}

	public static int Highest(TraderDungeon dungeon)
	{
		if (!Chooses(dungeon))
		{
			if (!Allowed(dungeon, dungeon.Difficulty))
			{
				return 0;
			}
			return Mathf.Clamp(dungeon.Difficulty, 1, 4);
		}
		for (int num = dungeon.LevelReputation.Length; num >= 1; num--)
		{
			if (Allowed(dungeon, num))
			{
				return num;
			}
		}
		return 0;
	}

	public static bool Locked(TraderDungeon dungeon)
	{
		return Highest(dungeon) == 0;
	}

	public static string RewardAt(TraderDungeon dungeon, int level)
	{
		if (dungeon.RewardAt == null)
		{
			return dungeon.Reward;
		}
		return dungeon.RewardAt(level);
	}

	public static bool TryStart(Player player, TraderDungeon dungeon, Transform? trader, int level)
	{
		if (!player || dungeon == null || (dungeon.StartAt == null && dungeon.Start == null) || DaysLeft(player, dungeon) > 0 || !Allowed(dungeon, level))
		{
			return false;
		}
		bool flag = false;
		try
		{
			flag = ((dungeon.StartAt != null) ? dungeon.StartAt(player, trader, level) : dungeon.Start(player, trader));
		}
		catch (Exception arg)
		{
			Plugin.Log.LogError($"TraderDungeonApi: starting '{dungeon.Id}' failed: {arg}");
		}
		if (flag)
		{
			player.m_customData[KeyOf(dungeon)] = Today().ToString();
			MultiplayerNetwork.SetDungeonCooldown(player, GroupOf(dungeon), Today());
		}
		return flag;
	}
}
