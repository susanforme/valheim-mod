using System;
using System.Collections.Generic;

namespace EpicLoot.Adventure.Feature;

[Serializable]
public class BountyLedger
{
	public long WorldID;

	public int Version;

	public bool ConvertedGlobalKeys;

	private const int MaxKillLogsPerPlayer = 500;

	public Dictionary<long, List<BountyKillLog>> KillLogsPerPlayer = new Dictionary<long, List<BountyKillLog>>();

	public List<BountyKillLog> GetAllKillLogs(long playerID)
	{
		KillLogsPerPlayer.TryGetValue(playerID, out var value);
		return value;
	}

	public void RemoveKillLogsForPlayer(long playerID)
	{
		KillLogsPerPlayer.Remove(playerID);
	}

	public void AddKillLog(long playerID, string bountyID, string monsterID, bool isAdd)
	{
		if (!KillLogsPerPlayer.TryGetValue(playerID, out var value))
		{
			value = new List<BountyKillLog>();
			KillLogsPerPlayer.Add(playerID, value);
		}
		if (value.Count < 500)
		{
			value.Add(new BountyKillLog
			{
				BountyID = bountyID,
				MonsterID = monsterID,
				IsAdd = isAdd
			});
		}
	}
}
