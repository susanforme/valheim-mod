using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ValheimCN;

internal static class GameResourceBridge
{
	private static readonly Dictionary<string, string> _map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static bool _built;

	private static string _langAtBuild;

	private static readonly Dictionary<string, string> _biomeToken = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
	{
		{ "Meadows", "$biome_meadows" },
		{ "Black Forest", "$biome_blackforest" },
		{ "Swamp", "$biome_swamp" },
		{ "Mountain", "$biome_mountain" },
		{ "Plains", "$biome_plains" },
		{ "Mistlands", "$biome_mistlands" },
		{ "Ashlands", "$biome_ashlands" },
		{ "Deep North", "$biome_deepnorth" },
		{ "Ocean", "$biome_ocean" }
	};

	internal static bool Built
	{
		get
		{
			if (_built)
			{
				return _map.Count > 0;
			}
			return false;
		}
	}

	internal static bool BridgeActive
	{
		get
		{
			if (!Enabled)
			{
				return false;
			}
			EnsureBuilt();
			if (_built)
			{
				return _map.Count > 0;
			}
			return false;
		}
	}

	public static bool Enabled
	{
		get
		{
			if (ValheimCNPlugin.CfgBridgeGameResources != null)
			{
				return ValheimCNPlugin.CfgBridgeGameResources.Value;
			}
			return false;
		}
	}

	public static void EnsureBuilt()
	{
		string text = SafeLang();
		if (!_built || !(_langAtBuild == text) || (_map.Count <= 0 && HasDataSource()))
		{
			Build();
			_built = true;
			_langAtBuild = text;
		}
	}

	private static bool HasDataSource()
	{
		try
		{
			if (ObjectDB.instance != null && GetField(ObjectDB.instance, "m_items") is IEnumerable enumerable)
			{
				{
					IEnumerator enumerator = enumerable.GetEnumerator();
					try
					{
						if (enumerator.MoveNext())
						{
							_ = enumerator.Current;
							return true;
						}
					}
					finally
					{
						IDisposable disposable = enumerator as IDisposable;
						if (disposable != null)
						{
							disposable.Dispose();
						}
					}
				}
			}
		}
		catch
		{
		}
		try
		{
			if (ZoneSystem.instance != null && GetField(ZoneSystem.instance, "m_locations") is IEnumerable enumerable2)
			{
				{
					IEnumerator enumerator = enumerable2.GetEnumerator();
					try
					{
						if (enumerator.MoveNext())
						{
							_ = enumerator.Current;
							return true;
						}
					}
					finally
					{
						IDisposable disposable2 = enumerator as IDisposable;
						if (disposable2 != null)
						{
							disposable2.Dispose();
						}
					}
				}
			}
		}
		catch
		{
		}
		return false;
	}

	private static string SafeLang()
	{
		try
		{
			return (Localization.instance != null) ? Localization.instance.GetSelectedLanguage() : "?";
		}
		catch
		{
			return "?";
		}
	}

	private static void Build()
	{
		_map.Clear();
		try
		{
			ScanPrefabs();
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("[GameResourceBridge] prefabs scan failed: " + ex.Message);
		}
		try
		{
			ScanLocations();
		}
		catch (Exception ex2)
		{
			ValheimCNPlugin.Warn("[GameResourceBridge] locations scan failed: " + ex2.Message);
		}
		try
		{
			ScanBiomes();
		}
		catch (Exception ex3)
		{
			ValheimCNPlugin.Warn("[GameResourceBridge] biomes scan failed: " + ex3.Message);
		}
	}

	private static void ScanBiomes()
	{
		foreach (KeyValuePair<string, string> item in _biomeToken)
		{
			string text = LocalizeSafe(item.Value);
			if (!string.IsNullOrEmpty(text))
			{
				Add(Norm(item.Key), text);
			}
		}
	}

	private static void ScanPrefabs()
	{
		ObjectDB instance = ObjectDB.instance;
		if (instance == null || !(GetField(instance, "m_items") is IEnumerable enumerable))
		{
			return;
		}
		foreach (object item in enumerable)
		{
			GameObject gameObject = item as GameObject;
			if (!(gameObject == null))
			{
				string text = PrefabChinese(gameObject);
				if (!string.IsNullOrEmpty(text))
				{
					Add(Norm(gameObject.name), text);
				}
			}
		}
	}

	private static string PrefabChinese(GameObject go)
	{
		ItemDrop component = go.GetComponent<ItemDrop>();
		if (component == null)
		{
			return null;
		}
		object field = GetField(component, "m_itemData");
		if (field == null)
		{
			return null;
		}
		object field2 = GetField(field, "m_shared");
		if (field2 == null)
		{
			return null;
		}
		string text = GetField(field2, "m_name") as string;
		if (string.IsNullOrEmpty(text) || !text.StartsWith("$"))
		{
			return null;
		}
		return LocalizeSafe(text);
	}

	private static void ScanLocations()
	{
		ZoneSystem instance = ZoneSystem.instance;
		if (instance == null || !(GetField(instance, "m_locations") is IEnumerable enumerable))
		{
			return;
		}
		foreach (object item in enumerable)
		{
			if (item == null)
			{
				continue;
			}
			string text = GetField(item, "m_name") as string;
			string text2 = null;
			string text3 = GetField(item, "m_prefabName") as string;
			if (!string.IsNullOrEmpty(text3))
			{
				text2 = Lookup(Norm(text3));
			}
			if (text2 == null)
			{
				object field = GetField(item, "m_prefab");
				string text4 = ((field != null) ? (GetProp(field, "Name") as string) : null);
				if (!string.IsNullOrEmpty(text4))
				{
					text2 = Lookup(Norm(text4));
				}
			}
			if (!string.IsNullOrEmpty(text2) && !string.IsNullOrEmpty(text))
			{
				Add(Norm(text), text2);
			}
		}
	}

	private static string Lookup(string k)
	{
		if (!_map.TryGetValue(k, out var value))
		{
			return null;
		}
		return value;
	}

	private static void Add(string key, string cn)
	{
		if (!string.IsNullOrEmpty(key) && !_map.ContainsKey(key))
		{
			_map[key] = cn;
		}
	}

	public static bool TryBridge(string text, out string cn)
	{
		cn = null;
		if (!Enabled)
		{
			return false;
		}
		EnsureBuilt();
		if (string.IsNullOrEmpty(text))
		{
			return false;
		}
		return _map.TryGetValue(Norm(text), out cn);
	}

	private static string Norm(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		return Regex.Replace(s, "[\\s_\\-]", "").ToLowerInvariant();
	}

	private static string LocalizeSafe(string tok)
	{
		try
		{
			if (Localization.instance == null)
			{
				return null;
			}
			string text = Localization.instance.Localize(tok);
			return (text == tok) ? null : text;
		}
		catch
		{
			return null;
		}
	}

	private static object GetField(object obj, string name)
	{
		if (obj == null)
		{
			return null;
		}
		FieldInfo field = obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field == null)
		{
			return null;
		}
		try
		{
			return field.GetValue(obj);
		}
		catch
		{
			return null;
		}
	}

	private static object GetProp(object obj, string name)
	{
		if (obj == null)
		{
			return null;
		}
		PropertyInfo property = obj.GetType().GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property == null)
		{
			return null;
		}
		try
		{
			return property.GetValue(obj);
		}
		catch
		{
			return null;
		}
	}
}
