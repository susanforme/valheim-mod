namespace EpicLoot;

public static class TooltipAnchor
{
	public const string AfterHeader = "AfterHeader";

	public const string AfterStats = "AfterStats";

	public const string AfterEffects = "AfterEffects";

	public const string AfterSet = "AfterSet";

	public const string End = "End";

	internal static bool IsKnown(string anchor)
	{
		switch (anchor)
		{
		default:
			return anchor == "End";
		case "AfterHeader":
		case "AfterStats":
		case "AfterEffects":
		case "AfterSet":
			return true;
		}
	}
}
