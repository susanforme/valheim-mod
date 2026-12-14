namespace AllInOne.SkillFeatures;

internal static class SkillLocalization
{
	internal static string Text(string token) => Loc.T("token." + token.TrimStart('$'));
	internal static string Format(string token, params object[] args) => Loc.T("token." + token.TrimStart('$'), args);
	internal static string English(string token, string fallback) => Loc.EnglishId("token." + token.TrimStart('$'), fallback);
}
