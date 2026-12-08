using System;
using System.Collections.Generic;

namespace ValheimCN;

internal static class VertexIndex
{
	private static readonly Dictionary<string, string> _uniq = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly HashSet<string> _amb = new HashSet<string>(StringComparer.Ordinal);

	private static int _stamp = -1;

	private static int _sourceDicts;

	private const int MaxKeyLen = 400;

	internal static string Info
	{
		get
		{
			EnsureFresh();
			return "顶点内索引：唯一译 " + _uniq.Count + " 条 / 多义弃权 " + _amb.Count + " 条（源词典 " + _sourceDicts + " 份）";
		}
	}

	internal static string Lookup(string text)
	{
		if (string.IsNullOrEmpty(text) || text.Length < 2 || text.Length > 400)
		{
			return null;
		}
		EnsureFresh();
		if (!_uniq.TryGetValue(text, out var value))
		{
			return null;
		}
		return value;
	}

	private static void EnsureFresh()
	{
		int activationStamp = LocEngine.ActivationStamp;
		if (activationStamp != _stamp)
		{
			_stamp = activationStamp;
			Rebuild();
		}
	}

	private static void Rebuild()
	{
		_uniq.Clear();
		_amb.Clear();
		_sourceDicts = 0;
		IList<ModDictionary> allDicts = LocEngine.AllDicts;
		for (int i = 0; i < allDicts.Count; i++)
		{
			ModDictionary modDictionary = allDicts[i];
			if (modDictionary == null || !modDictionary.Active)
			{
				continue;
			}
			_sourceDicts++;
			Dictionary<string, string> globalExact = modDictionary.GlobalExact;
			if (globalExact == null || globalExact.Count == 0)
			{
				continue;
			}
			foreach (KeyValuePair<string, string> item in globalExact)
			{
				string key = item.Key;
				string value = item.Value;
				if (string.IsNullOrEmpty(key) || key.Length < 2 || key.Length > 400 || string.IsNullOrEmpty(value) || string.Equals(value, key, StringComparison.Ordinal) || !ExportFilters.HasCjk(value))
				{
					continue;
				}
				if (_uniq.TryGetValue(key, out var value2))
				{
					if (!string.Equals(value2, value, StringComparison.Ordinal))
					{
						_uniq.Remove(key);
						_amb.Add(key);
					}
				}
				else if (!_amb.Contains(key))
				{
					_uniq[key] = value;
				}
			}
		}
	}
}
