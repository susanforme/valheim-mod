namespace AllInOne.SkillFeatures;

internal static class SkillHash
{
	public static int StableHash(string value)
	{
		return value?.GetStableHashCode() ?? 0;
	}
}
