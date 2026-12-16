namespace ImmersiveTrader;

internal readonly struct PassportEntry
{
	internal readonly string Trader;

	internal readonly int Points;

	internal readonly int Epoch;

	internal PassportEntry(string trader, int points, int epoch)
	{
		Trader = trader;
		Points = points;
		Epoch = epoch;
	}
}
