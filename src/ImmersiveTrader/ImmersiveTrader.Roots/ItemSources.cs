namespace ImmersiveTrader.Roots;

internal static class ItemSources
{
	private static ItemSource Mode
	{
		get
		{
			if (RootsModule.ItemSourceSetting == null)
			{
				return ItemSource.Quests;
			}
			return RootsModule.ItemSourceSetting.Value;
		}
	}

	internal static bool QuestRewards
	{
		get
		{
			if (Mode != ItemSource.Quests)
			{
				return Mode == ItemSource.Both;
			}
			return true;
		}
	}

	internal static bool WorldItems
	{
		get
		{
			if (Mode != ItemSource.World)
			{
				return Mode == ItemSource.Both;
			}
			return true;
		}
	}
}
