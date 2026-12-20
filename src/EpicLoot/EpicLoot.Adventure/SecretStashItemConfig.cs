using System;

namespace EpicLoot.Adventure;

[Serializable]
public class SecretStashItemConfig
{
	public string Item;

	public int CoinsCost;

	public int ForestTokenCost;

	public int IronBountyTokenCost;

	public int GoldBountyTokenCost;

	public Currencies GetCost()
	{
		return new Currencies
		{
			Coins = CoinsCost,
			ForestTokens = ForestTokenCost,
			IronBountyTokens = IronBountyTokenCost,
			GoldBountyTokens = GoldBountyTokenCost
		};
	}
}
