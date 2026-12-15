using System;
using System.Collections.Generic;
internal static class SSU_Whitelist
{
	private static readonly string[] _names;
	internal static readonly HashSet<string> Names;
	internal static readonly HashSet<int> NameHashes;
	static SSU_Whitelist()
	{
		_names = new string[5] { "SlingshotWood_DO", "SlingshotCorewood_DO", "SlingshotElderbark_DO", "SlingshotBlackmetal_DO", "SlingshotFlametal_DO" };
		Names = new HashSet<string>(StringComparer.Ordinal);
		NameHashes = new HashSet<int>();
		string[] names = _names;
		foreach (string text in names)
		{
			Names.Add(text);
			NameHashes.Add(text.GetStableHashCode());
		}
	}

	public static bool Match(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return false;
		}
		if (Names.Contains(prefabName))
		{
			return true;
		}
		return NameHashes.Contains(prefabName.GetStableHashCode());
	}
}
