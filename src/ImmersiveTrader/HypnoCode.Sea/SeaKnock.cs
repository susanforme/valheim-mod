using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaKnock
{
	internal const float Seconds = 0.5f;

	internal const float MaxUp = 3f;

	private static readonly Dictionary<Character, float> Until = new Dictionary<Character, float>();

	internal static void Mark(Character c)
	{
		if (c == null || PirateShip.All.Count == 0)
		{
			return;
		}
		DeckPost deckPost = DeckPost.Of(c);
		if (!(deckPost == null) || !(c.GetStandingOnShip() == null))
		{
			if (Until.Count > 64)
			{
				Until.Clear();
			}
			Until[c] = Time.time + 0.5f;
			if (deckPost != null)
			{
				deckPost.Knock();
			}
		}
	}

	internal static bool Is(Character c)
	{
		if (Until.Count > 0 && c != null && Until.TryGetValue(c, out var value))
		{
			return Time.time < value;
		}
		return false;
	}
}
