namespace AllInOne.TerrainTools;

internal static class RampText
{
	public static string Get(string token, params object[] args)
	{
		string text = ((Localization.instance != null) ? Localization.instance.Localize("$" + token) : token);
		if (args.Length != 0)
		{
			return string.Format(text, args);
		}
		return text;
	}
}
