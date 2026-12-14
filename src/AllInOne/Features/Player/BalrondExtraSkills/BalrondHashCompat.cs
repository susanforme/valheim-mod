public static class BalrondHashCompat
{
	public static int StableHash(string value)
	{
		return value?.GetStableHashCode() ?? 0;
	}
}
