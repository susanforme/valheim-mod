using System;
using System.Collections.Generic;

namespace ValheimCN;

internal static class FaceIndex
{
	private static readonly Dictionary<string, Dictionary<string, string>> _byFace = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _faces = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly object _lock = new object();

	private static volatile int _builtForCount = -1;

	public static long Hits;

	public static long Looks;

	internal const string ApiPrefix = "api:";

	internal static void EnsureBuilt(IList<ModDictionary> dicts)
	{
		if (dicts != null && dicts.Count != _builtForCount)
		{
			Rebuild(dicts);
		}
	}

	internal static void Rebuild(IList<ModDictionary> dicts)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, Dictionary<string, string>> dictionary = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
		if (dicts != null)
		{
			for (int i = 0; i < dicts.Count; i++)
			{
				ModDictionary modDictionary = dicts[i];
				if (modDictionary == null || !modDictionary.Active)
				{
					continue;
				}
				string text = FirstGuid(modDictionary);
				if (text == null)
				{
					continue;
				}
				Dictionary<string, string[]> facesByText = modDictionary.FacesByText;
				if (facesByText != null && facesByText.Count > 0)
				{
					foreach (KeyValuePair<string, string[]> item in facesByText)
					{
						string[] value = item.Value;
						if (value != null && value.Length != 0)
						{
							for (int j = 0; j < value.Length; j++)
							{
								Add(dictionary, hashSet, value[j], item.Key, text);
							}
						}
					}
				}
				List<RegexRule> globalRegexes = modDictionary.GlobalRegexes;
				if (globalRegexes != null)
				{
					for (int k = 0; k < globalRegexes.Count; k++)
					{
						string[] array = ((globalRegexes[k] != null) ? globalRegexes[k].Faces : null);
						if (array == null)
						{
							continue;
						}
						for (int l = 0; l < array.Length; l++)
						{
							if (!string.IsNullOrEmpty(array[l]))
							{
								hashSet.Add(array[l]);
							}
						}
					}
				}
				globalRegexes = modDictionary.LocalRegexes;
				if (globalRegexes == null)
				{
					continue;
				}
				for (int m = 0; m < globalRegexes.Count; m++)
				{
					string[] array2 = ((globalRegexes[m] != null) ? globalRegexes[m].Faces : null);
					if (array2 == null)
					{
						continue;
					}
					for (int n = 0; n < array2.Length; n++)
					{
						if (!string.IsNullOrEmpty(array2[n]))
						{
							hashSet.Add(array2[n]);
						}
					}
				}
			}
		}
		lock (_lock)
		{
			_byFace.Clear();
			foreach (KeyValuePair<string, Dictionary<string, string>> item2 in dictionary)
			{
				_byFace[item2.Key] = item2.Value;
			}
			_faces.Clear();
			foreach (string item3 in hashSet)
			{
				_faces.Add(item3);
			}
			_builtForCount = dicts?.Count ?? 0;
		}
	}

	private static void Add(Dictionary<string, Dictionary<string, string>> build, HashSet<string> faces, string face, string text, string guid)
	{
		if (!string.IsNullOrEmpty(face) && !string.IsNullOrEmpty(text))
		{
			faces.Add(face);
			if (!build.TryGetValue(face, out var value))
			{
				value = (build[face] = new Dictionary<string, string>(StringComparer.Ordinal));
			}
			if (!value.ContainsKey(text))
			{
				value[text] = guid;
			}
		}
	}

	internal static string Lookup(string face, string text)
	{
		if (string.IsNullOrEmpty(face) || string.IsNullOrEmpty(text))
		{
			return null;
		}
		Looks++;
		Dictionary<string, string> value;
		lock (_lock)
		{
			if (!_byFace.TryGetValue(face, out value))
			{
				return null;
			}
		}
		if (value.TryGetValue(text, out var value2))
		{
			Hits++;
			return value2;
		}
		return null;
	}

	internal static List<string> AllFaces()
	{
		lock (_lock)
		{
			return new List<string>(_faces);
		}
	}

	internal static string Summary()
	{
		int count;
		int num;
		lock (_lock)
		{
			count = _faces.Count;
			num = 0;
			foreach (KeyValuePair<string, Dictionary<string, string>> item in _byFace)
			{
				num += item.Value.Count;
			}
		}
		return "面 " + count + " 个 / 面内可查串 " + num + " 条（查 " + Looks + " / 命中 " + Hits + "）";
	}

	private static string FirstGuid(ModDictionary d)
	{
		if (!string.IsNullOrEmpty(d.TargetGuid))
		{
			return d.TargetGuid;
		}
		if (d.TargetGuids != null && d.TargetGuids.Length != 0)
		{
			return d.TargetGuids[0];
		}
		return null;
	}

	internal static void Clear()
	{
		lock (_lock)
		{
			_byFace.Clear();
			_faces.Clear();
			_builtForCount = -1;
		}
	}
}
