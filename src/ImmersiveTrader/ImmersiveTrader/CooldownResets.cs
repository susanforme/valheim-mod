using System.Collections.Generic;
using System.Globalization;
using HypnoCode;
using ImmersiveTrader.Quests;
using UnityEngine;

namespace ImmersiveTrader;

internal static class CooldownResets
{
	internal struct Marks
	{
		internal double Contract;

		internal double Dungeon;

		internal int DungeonDay;
	}

	internal const string Contract = "contract";

	internal const string Dungeon = "dungeon";

	private const long Everybody = 0L;

	private static readonly object Sync = new object();

	private static ZNet? asked;

	private static float nextAsk;

	private static bool answered;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-cooldown-resets.txt");

	private static string KeyIn(string world, long playerId, string kind)
	{
		return MultiplayerPlayerState.KeyIn(world, playerId, "reset", kind);
	}

	private static string Key(long playerId, string kind)
	{
		return KeyIn(WorldScope.Id(), playerId, kind);
	}

	private static bool Find(Dictionary<string, (double Stamp, int Day)> all, long playerId, string kind, out (double Stamp, int Day) mark)
	{
		return WorldScopeRules.Find(WorldScope.ReadIds(), (string id) => new KeyValuePair<bool, (double, int)>(all.TryGetValue(KeyIn(id, playerId, kind), out (double, int) value), value), out mark);
	}

	private static Dictionary<string, (double Stamp, int Day)> Read()
	{
		Dictionary<string, (double, int)> dictionary = new Dictionary<string, (double, int)>();
		string[] array = StateFile.ReadLines(FilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length == 3 && double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && int.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
			{
				dictionary[array2[0]] = (result, result2);
			}
		}
		return dictionary;
	}

	internal static void Mark(long? playerId, string kind)
	{
		MultiplayerAuthority.RequireServer("cooldown reset");
		lock (Sync)
		{
			string text = Key(playerId.GetValueOrDefault(), kind);
			double num = ZNet.instance.GetTimeSeconds();
			if (Find(Read(), playerId.GetValueOrDefault(), kind, out (double, int) mark) && num <= mark.Item1)
			{
				num = mark.Item1 + 0.001;
			}
			int num2 = ((EnvMan.instance != null) ? EnvMan.instance.GetDay(ZNet.instance.GetTimeSeconds()) : ((int)(ZNet.instance.GetTimeSeconds() / 1800.0)));
			StateFile.Append(FilePath, text + "\t" + num.ToString("R", CultureInfo.InvariantCulture) + "\t" + num2.ToString(CultureInfo.InvariantCulture));
		}
	}

	internal static Marks For(long playerId)
	{
		Marks result = new Marks
		{
			DungeonDay = -1
		};
		if (ZNet.instance == null || !ZNet.instance.IsServer())
		{
			return result;
		}
		lock (Sync)
		{
			Dictionary<string, (double, int)> all = Read();
			long[] array = new long[2] { 0L, playerId };
			foreach (long playerId2 in array)
			{
				if (Find(all, playerId2, "contract", out (double, int) mark) && mark.Item1 > result.Contract)
				{
					(result.Contract, _) = mark;
				}
				if (Find(all, playerId2, "dungeon", out (double, int) mark2) && mark2.Item1 > result.Dungeon)
				{
					(result.Dungeon, result.DungeonDay) = mark2;
				}
			}
			return result;
		}
	}

	internal static void Tick(Player player)
	{
		if ((bool)player && !(ZNet.instance == null))
		{
			if (asked != ZNet.instance)
			{
				asked = ZNet.instance;
				answered = false;
				nextAsk = 0f;
			}
			if (!answered && !(Time.unscaledTime < nextAsk))
			{
				nextAsk = Time.unscaledTime + 10f;
				MultiplayerNetwork.AskCooldownResets(player);
			}
		}
	}

	internal static void AskAgain()
	{
		answered = false;
		nextAsk = 0f;
	}

	private static string Applied(string kind)
	{
		return "it.reset." + QuestProgress.Tag + "." + kind;
	}

	private static bool Newer(Player player, string kind, double stamp)
	{
		if (stamp <= 0.0)
		{
			return false;
		}
		if (player.m_customData.TryGetValue(Applied(kind), out var value) && double.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return !(result >= stamp);
		}
		return true;
	}

	internal static void Apply(Player player, Marks marks)
	{
		if ((bool)player)
		{
			answered = true;
			if (Newer(player, "contract", marks.Contract))
			{
				int num = SeaContracts.EndCooldowns(player, marks.Contract);
				player.m_customData[Applied("contract")] = marks.Contract.ToString("R", CultureInfo.InvariantCulture);
				Plugin.Log.LogInfo("Contract cooldowns reset by an administrator: " + num + " ended.");
			}
			if (Newer(player, "dungeon", marks.Dungeon))
			{
				int num2 = TraderDungeonApi.EndCooldowns(player, marks.DungeonDay);
				player.m_customData[Applied("dungeon")] = marks.Dungeon.ToString("R", CultureInfo.InvariantCulture);
				Plugin.Log.LogInfo("Dungeon cooldowns reset by an administrator: " + num2 + " ended.");
			}
		}
	}
}
