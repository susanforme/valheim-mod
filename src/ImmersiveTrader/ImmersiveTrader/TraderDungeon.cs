using System;
using UnityEngine;

namespace ImmersiveTrader;

public sealed class TraderDungeon
{
	public string Id = "";

	public string TraderId = "";

	public string Name = "";

	public string Description = "";

	public string Boss = "";

	public string Reward = "";

	public int DurationMinutes = 30;

	public int Difficulty = 1;

	public int RequiredReputation;

	public int[]? LevelReputation;

	public Func<int, string>? RewardAt;

	public int CooldownDays = 14;

	internal Func<int>? ConfiguredCooldown;

	public string CooldownGroup = "";

	public Func<Player, Transform?, bool>? Start;

	public Func<Player, Transform?, int, bool>? StartAt;

	internal int CurrentCooldownDays => ConfiguredCooldown?.Invoke() ?? CooldownDays;
}
