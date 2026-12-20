using System;

namespace EpicLoot.Adventure;

[Serializable]
public class Currencies
{
	public int Coins;

	public int ForestTokens;

	public int IronBountyTokens;

	public int GoldBountyTokens;

	public Currencies(int init = 0)
	{
		Coins = init;
		ForestTokens = init;
		IronBountyTokens = init;
		GoldBountyTokens = init;
	}

	public Currencies Clone()
	{
		return new Currencies
		{
			Coins = Coins,
			ForestTokens = ForestTokens,
			IronBountyTokens = IronBountyTokens,
			GoldBountyTokens = GoldBountyTokens
		};
	}
}
