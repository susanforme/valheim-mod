namespace EpicLoot.QuickConfig;

internal sealed class ItemByBossEntry
{
	internal string Boss = "none";

	internal string Item = "";

	internal ItemByBossEntry Clone()
	{
		return new ItemByBossEntry
		{
			Boss = Boss,
			Item = Item
		};
	}
}
