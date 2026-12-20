namespace EpicLoot.QuickConfig;

internal sealed class CostEntry
{
	internal string Item = "";

	internal int Amount = 1;

	internal CostEntry Clone()
	{
		return new CostEntry
		{
			Item = Item,
			Amount = Amount
		};
	}
}
