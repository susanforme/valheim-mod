using System;

namespace ImmersiveTrader;

internal static class OrderWorld
{
	internal enum Fate
	{
		Keep,
		PutAway,
		Dead
	}

	internal enum Waiting
	{
		Stay,
		Return,
		Gone
	}

	private const string TagPrefix = "w-";

	private static bool IsTag(string? id)
	{
		if (!string.IsNullOrEmpty(id))
		{
			return id.StartsWith("w-", StringComparison.Ordinal);
		}
		return false;
	}

	internal static bool Here(string entryWorld, string? tag, string stateId)
	{
		if (IsTag(entryWorld))
		{
			if (tag != null)
			{
				return entryWorld == tag;
			}
			return false;
		}
		return entryWorld == stateId;
	}

	internal static Fate Carried(string itemTag, string here, bool listed, bool listKnown)
	{
		if (!listKnown | listed)
		{
			return Fate.Keep;
		}
		if (!IsTag(itemTag))
		{
			return Fate.Dead;
		}
		if (!IsTag(here))
		{
			return Fate.Keep;
		}
		if (!(itemTag == here))
		{
			return Fate.PutAway;
		}
		return Fate.Dead;
	}

	internal static Waiting Stashed(string itemTag, string here, bool listed, bool listKnown)
	{
		if (!listKnown)
		{
			return Waiting.Stay;
		}
		if (listed)
		{
			return Waiting.Return;
		}
		if (!IsTag(here))
		{
			return Waiting.Stay;
		}
		if (!(itemTag == here))
		{
			return Waiting.Stay;
		}
		return Waiting.Gone;
	}

	internal static bool OldCooldownRuns(double issued, double now, double cooldownSeconds)
	{
		if (issued <= now)
		{
			return now - issued < cooldownSeconds;
		}
		return false;
	}
}
