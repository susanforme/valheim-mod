namespace ValheimCN;

internal static class LocalizeCapture
{
	internal static bool ContainsCJK(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		foreach (char c in s)
		{
			if (c >= '⺀' && c <= '鿿')
			{
				return true;
			}
		}
		return false;
	}

	internal static void Guarded(string s)
	{
	}
}
