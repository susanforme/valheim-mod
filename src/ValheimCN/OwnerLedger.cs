using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ValheimCN;

internal static class OwnerLedger
{
	private static readonly Dictionary<string, string> _prefab = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> _token = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> _cfg = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> _text = new Dictionary<string, string>(StringComparer.Ordinal);

	private const int TextCap = 32768;

	private static readonly object _lock = new object();

	private static readonly Dictionary<string, Dictionary<string, string>> _word = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

	private const int LedgerTextMaxLen = 8192;

	private static Type _tItemDrop;

	private static bool _resolved;

	public static int WordCount
	{
		get
		{
			lock (_lock)
			{
				int num = 0;
				foreach (Dictionary<string, string> value in _word.Values)
				{
					num += value.Count;
				}
				return num;
			}
		}
	}

	public static void NotePrefab(string guid, string prefabName)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(prefabName))
		{
			return;
		}
		lock (_lock)
		{
			if (!_prefab.ContainsKey(prefabName))
			{
				_prefab[prefabName] = guid;
			}
		}
	}

	public static void NoteToken(string guid, string token)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(token))
		{
			return;
		}
		lock (_lock)
		{
			if (!_token.ContainsKey(token))
			{
				_token[token] = guid;
			}
		}
	}

	public static void NoteWord(string guid, string token, string value)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(value))
		{
			return;
		}
		lock (_lock)
		{
			if (!_word.TryGetValue(guid, out var value2))
			{
				value2 = (_word[guid] = new Dictionary<string, string>(StringComparer.Ordinal));
			}
			if (value2.Count < 20000)
			{
				value2[token] = value;
			}
		}
	}

	public static List<KeyValuePair<string, string>> WordsFor(string guid)
	{
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		if (string.IsNullOrEmpty(guid))
		{
			return list;
		}
		lock (_lock)
		{
			if (_word.TryGetValue(guid, out var value))
			{
				foreach (KeyValuePair<string, string> item in value)
				{
					list.Add(item);
				}
			}
		}
		return list;
	}

	public static void NoteCfg(string guid, string section, string key)
	{
		if (string.IsNullOrEmpty(guid))
		{
			return;
		}
		string key2 = section + "\u0001" + key;
		lock (_lock)
		{
			if (!_cfg.ContainsKey(key2))
			{
				_cfg[key2] = guid;
			}
		}
	}

	public static void NoteText(string guid, string text)
	{
		if (string.IsNullOrEmpty(guid) || string.IsNullOrEmpty(text) || text.Length > 8192)
		{
			return;
		}
		lock (_lock)
		{
			if (_text.Count >= 32768)
			{
				_text.Clear();
			}
			if (!_text.ContainsKey(text))
			{
				_text[text] = guid;
			}
		}
	}

	public static string OwnerOfText(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		lock (_lock)
		{
			string value;
			return _text.TryGetValue(text, out value) ? value : null;
		}
	}

	public static string OwnerOfPrefab(string prefabName)
	{
		if (string.IsNullOrEmpty(prefabName))
		{
			return null;
		}
		lock (_lock)
		{
			string value;
			return _prefab.TryGetValue(prefabName, out value) ? value : null;
		}
	}

	public static string OwnerOfToken(string token)
	{
		if (string.IsNullOrEmpty(token))
		{
			return null;
		}
		lock (_lock)
		{
			string value;
			return _token.TryGetValue(token, out value) ? value : null;
		}
	}

	public static string OwnerOfCfg(string section, string key)
	{
		lock (_lock)
		{
			if (_cfg.TryGetValue(section + "\u0001" + key, out var value))
			{
				return value;
			}
			if (_cfg.TryGetValue(section + "\u0001", out value))
			{
				return value;
			}
			return null;
		}
	}

	public static string PrefabNameOf(Component host)
	{
		if (host == null || host.transform == null)
		{
			return null;
		}
		try
		{
			Type type = ResolveItemDropType();
			if (type == null)
			{
				return null;
			}
			Transform transform = host.transform;
			for (int i = 0; i < 10; i++)
			{
				if (!(transform != null))
				{
					break;
				}
				Component component = transform.gameObject.GetComponent(type);
				if (component != null)
				{
					string text = AsName(ReadField(component, "m_dropPrefab"));
					if (!string.IsNullOrEmpty(text))
					{
						return text;
					}
					text = AsName(ReadField(ReadField(component, "m_itemData"), "m_dropPrefab"));
					if (!string.IsNullOrEmpty(text))
					{
						return text;
					}
				}
				transform = transform.parent;
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static Type ResolveItemDropType()
	{
		if (_resolved)
		{
			return _tItemDrop;
		}
		_resolved = true;
		_tItemDrop = GameTypes.Find("ItemDrop");
		return _tItemDrop;
	}

	private static object ReadField(object o, string field)
	{
		if (o == null)
		{
			return null;
		}
		try
		{
			FieldInfo field2 = o.GetType().GetField(field, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			return (field2 != null) ? field2.GetValue(o) : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string AsName(object o)
	{
		if (o == null)
		{
			return null;
		}
		if (o is string result)
		{
			return result;
		}
		GameObject gameObject = o as GameObject;
		if (!(gameObject != null))
		{
			return null;
		}
		return gameObject.name;
	}

	public static string GuidOfHost(Component host)
	{
		if (host == null || host.transform == null)
		{
			return null;
		}
		try
		{
			string text = PrefabNameOf(host);
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = OwnerOfPrefab(text);
				if (text2 != null)
				{
					return text2;
				}
			}
		}
		catch (Exception)
		{
		}
		try
		{
			string text3 = ((host.gameObject != null) ? host.gameObject.name : null);
			if (!string.IsNullOrEmpty(text3))
			{
				string text4 = OwnerOfPrefab(text3);
				if (text4 != null)
				{
					return text4;
				}
			}
		}
		catch (Exception)
		{
		}
		try
		{
			Type type = ResolveItemDropType();
			if (type != null)
			{
				Transform transform = host.transform;
				for (int i = 0; i < 10; i++)
				{
					if (!(transform != null))
					{
						break;
					}
					Component component = transform.gameObject.GetComponent(type);
					if (component != null)
					{
						string text5 = ((ReadField(ReadField(component, "m_itemData"), "m_shared") != null) ? AsName(ReadField(ReadField(ReadField(component, "m_itemData"), "m_shared"), "m_name")) : null);
						if (!string.IsNullOrEmpty(text5))
						{
							string text6 = OwnerOfToken(text5);
							if (text6 != null)
							{
								return text6;
							}
						}
					}
					transform = transform.parent;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	public static string GuidOfProducer(object producer)
	{
		if (producer == null)
		{
			return null;
		}
		Component component = producer as Component;
		if (component != null)
		{
			return GuidOfHost(component);
		}
		try
		{
			string text = AsName(ReadField(producer, "m_dropPrefab"));
			if (!string.IsNullOrEmpty(text))
			{
				string text2 = OwnerOfPrefab(text);
				if (text2 != null)
				{
					return text2;
				}
			}
			object obj = ReadField(producer, "m_shared");
			string text3 = ((obj != null) ? AsName(ReadField(obj, "m_name")) : null);
			if (string.IsNullOrEmpty(text3))
			{
				text3 = AsName(ReadField(producer, "m_name"));
			}
			if (!string.IsNullOrEmpty(text3))
			{
				string text4 = OwnerOfToken(text3);
				if (text4 != null)
				{
					return text4;
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	public static void Clear()
	{
		lock (_lock)
		{
			_prefab.Clear();
			_token.Clear();
			_cfg.Clear();
			_text.Clear();
		}
	}

	public static string Summary()
	{
		lock (_lock)
		{
			return "prefab=" + _prefab.Count + " token=" + _token.Count + " cfg=" + _cfg.Count + " 产出串=" + _text.Count;
		}
	}
}
