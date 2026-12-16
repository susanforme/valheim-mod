using System.Collections.Generic;

namespace ImmersiveTrader;

internal static class WorldScope
{
	internal static string? Own()
	{
		return TraderReputation.WorldOwn();
	}

	internal static string Id()
	{
		return Own() ?? MultiplayerPlayerState.WorldId();
	}

	internal static bool Keeps()
	{
		return TraderReputation.WorldKeeps();
	}

	internal static IReadOnlyCollection<string> ReadIds()
	{
		return TraderReputation.WorldReadIds();
	}

	internal static string Kind()
	{
		if (Own() != null)
		{
			if (!Keeps())
			{
				return "new";
			}
			return "kept";
		}
		return string.Empty;
	}
}
