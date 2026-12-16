using UnityEngine;

namespace ImmersiveTrader;

public sealed class TraderQuestContext
{
	public Player Player { get; }

	public TraderInfo Trader { get; }

	public Transform Transform { get; }

	public TraderQuestContext(Player player, TraderInfo trader, Transform transform)
	{
		Player = player;
		Trader = trader;
		Transform = transform;
	}
}
