using UnityEngine;

namespace ImmersiveTrader;

public static class TroldadDialogue
{
	private static readonly string[] Promises = new string[6]
	{
		Tr.N("deer hides"),
		Tr.N("fine wood"),
		Tr.N("honey"),
		Tr.N("meat"),
		Tr.N("resin"),
		Tr.N("feathers")
	};

	private static readonly string[] Excuses = new string[5]
	{
		Tr.N("...well. I ran out of that."),
		Tr.N("Don't look at me like that. It's practically the same thing."),
		Tr.N("I may have had a drink when I packed it."),
		Tr.N("...wait. Was that mine?"),
		Tr.N("No refunds. Especially not today.")
	};

	public static string GetLie(string actualItem, int actualAmount)
	{
		string text;
		do
		{
			text = Promises[Random.Range(0, Promises.Length)];
		}
		while (actualItem.ToLowerInvariant().Contains(text.Replace(" ", "").ToLowerInvariant()));
		string english = Excuses[Random.Range(0, Excuses.Length)];
		return Tr.F("Troldad: I promised you {0}. {1}\nReceived: {2} {3}", Tr.T(text), Tr.T(english), actualAmount, actualItem);
	}
}
