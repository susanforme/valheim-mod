using System.Collections.Generic;

namespace ImmersiveTrader.Roots;

internal static class PlantShortNames
{
	private static readonly Dictionary<string, string> Short = new Dictionary<string, string> {
	{
		"Rowan Bush",
		Tr.N("Rowan plant")
	} };

	internal static string Of(string name)
	{
		if (name == null || !Short.TryGetValue(name, out var value))
		{
			return null;
		}
		string text = Tr.T(value);
		if (!(value == "Rowan plant") || !(text == value))
		{
			return text;
		}
		return "Rowan";
	}
}
