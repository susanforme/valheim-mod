using System;

namespace EpicLoot.Adventure;

[Serializable]
public class AdventureDataConfig
{
	public float FulingCoinDropScale = 1f;

	public SecretStashConfig SecretStash;

	public GambleConfig Gamble;

	public TreasureMapConfig TreasureMap;

	public BountiesConfig Bounties;

	public TemperingConfig Tempering;
}
