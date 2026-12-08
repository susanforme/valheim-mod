using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Reflection;
using BepInEx;
using BepInEx.Bootstrap;
using UnityEngine;

namespace ValheimCN;

internal static class OfficialKeyBridge
{
	private static readonly Dictionary<string, HashSet<string>> _perMod = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, HashSet<string>> _usedTokens = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> _tokenToDisplay = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly HashSet<string> _displayIndex = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static bool _collected;

	private static int _probeCount;

	private static readonly object _lock = new object();

	private const int ProbeCap = 4000;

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

	public static void EnsureCollected()
	{
		if (_collected)
		{
			return;
		}
		lock (_lock)
		{
			if (!_collected)
			{
				try
				{
					Collect();
				}
				catch (Exception ex)
				{
					ValheimCNPlugin.Warn("[OfficialKeyBridge] 采集失败：" + ex.Message);
				}
				_collected = true;
			}
		}
	}

	private static void Collect()
	{
		GameResourceBridge.EnsureBuilt();
		BuildTokenToDisplay();
		foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
		{
			string key = pluginInfo.Key;
			if (string.Equals(key, ValheimCNPlugin.GUID, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			if (_usedTokens.TryGetValue(key, out var value))
			{
				foreach (string item in value)
				{
					if (_tokenToDisplay.TryGetValue(item, out var value2) && !string.IsNullOrEmpty(value2))
					{
						hashSet.Add(value2);
					}
				}
			}
			_perMod[key] = hashSet;
		}
	}

	internal static bool IsOfficial(string s)
	{
		if (GameResourceBridge.TryBridge(s, out var cn) && !string.IsNullOrEmpty(cn))
		{
			return true;
		}
		if (OfficialKeysBridge.BiomeToken.ContainsKey(s))
		{
			return true;
		}
		if (_tokenToDisplay.ContainsKey(s))
		{
			return true;
		}
		if (_displayIndex.Contains(s))
		{
			return true;
		}
		return false;
	}

	private static void BuildTokenToDisplay()
	{
		try
		{
			if (ObjectDB.instance != null && GetField(ObjectDB.instance, "m_items") is IEnumerable enumerable)
			{
				foreach (object item in enumerable)
				{
					GameObject gameObject = item as GameObject;
					if (gameObject == null)
					{
						continue;
					}
					ItemDrop component = gameObject.GetComponent<ItemDrop>();
					if (component == null)
					{
						continue;
					}
					object field = GetField(component, "m_itemData");
					if (field == null)
					{
						continue;
					}
					object field2 = GetField(field, "m_shared");
					if (field2 != null)
					{
						string text = GetField(field2, "m_name") as string;
						if (!string.IsNullOrEmpty(text) && text.StartsWith("$") && !string.IsNullOrEmpty(gameObject.name))
						{
							_tokenToDisplay[text] = gameObject.name;
							_displayIndex.Add(gameObject.name);
						}
					}
				}
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("[OfficialKeyBridge] 物品 token 反推失败：" + ex.Message);
		}
		try
		{
			if (ZoneSystem.instance != null && GetField(ZoneSystem.instance, "m_locations") is IEnumerable enumerable2)
			{
				foreach (object item2 in enumerable2)
				{
					if (item2 != null)
					{
						string text2 = GetField(item2, "m_prefabName") as string;
						string text3 = GetField(item2, "m_name") as string;
						if (!string.IsNullOrEmpty(text2) && text2.StartsWith("$") && !string.IsNullOrEmpty(text3))
						{
							_tokenToDisplay[text2] = text3;
							_displayIndex.Add(text3);
						}
					}
				}
			}
		}
		catch (Exception ex2)
		{
			ValheimCNPlugin.Warn("[OfficialKeyBridge] 地点 token 反推失败：" + ex2.Message);
		}
		foreach (KeyValuePair<string, string> item3 in OfficialKeysBridge.BiomeToken)
		{
			_tokenToDisplay[item3.Value] = item3.Key;
			_displayIndex.Add(item3.Key);
		}
	}

	internal static bool TryBridgeOfficialToken(string token, out string zh)
	{
		zh = null;
		try
		{
			if (string.IsNullOrEmpty(token) || token[0] != '$')
			{
				return false;
			}
			EnsureCollected();
			if (!_tokenToDisplay.ContainsKey(token))
			{
				return false;
			}
			Localization instance = Localization.instance;
			if (instance == null)
			{
				return false;
			}
			FieldInfo field = typeof(Localization).GetField("m_translations", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
			Dictionary<string, string> dictionary = ((field != null) ? (field.GetValue(instance) as Dictionary<string, string>) : null);
			if (dictionary == null || !dictionary.TryGetValue(token, out zh))
			{
				return false;
			}
			if (string.IsNullOrEmpty(zh) || !LocalizeCapture.ContainsCJK(zh))
			{
				zh = null;
				return false;
			}
			return true;
		}
		catch
		{
			zh = null;
			return false;
		}
	}

	public static string Resolve(string guid, string text)
	{
		if (!Enabled || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(guid))
		{
			return null;
		}
		ModDictionary modDictionary = LocEngine.Get(guid);
		if (modDictionary == null || !modDictionary.Active)
		{
			return null;
		}
		return OfficialKeysBridge.Resolve(modDictionary, text);
	}

	public static string ResolveWholeString(string guid, string text)
	{
		if (!Enabled || string.IsNullOrEmpty(text) || string.IsNullOrEmpty(guid))
		{
			return null;
		}
		ModDictionary modDictionary = LocEngine.Get(guid);
		if (modDictionary == null || !modDictionary.Active)
		{
			return null;
		}
		return OfficialKeysBridge.ResolveWholeString(modDictionary, text);
	}

	internal static IEnumerable<string> CollectedOfficialKeys(string guid)
	{
		EnsureCollected();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		if (_usedTokens.TryGetValue(guid, out var value))
		{
			foreach (string item in value)
			{
				hashSet.Add(item);
			}
		}
		if (_perMod.TryGetValue(guid, out var value2))
		{
			foreach (string item2 in value2)
			{
				hashSet.Add(item2);
			}
		}
		return hashSet;
	}

	internal static void RecordLocalize(string text)
	{
		if (_collected || !Enabled || string.IsNullOrEmpty(text) || text[0] != '$')
		{
			return;
		}
		lock (_lock)
		{
			if (_collected || _probeCount >= 4000)
			{
				return;
			}
			_probeCount++;
		}
		try
		{
			StackFrame[] frames = new StackTrace(1, fNeedFileInfo: false).GetFrames();
			for (int i = 0; i < frames.Length; i++)
			{
				MethodBase method = frames[i].GetMethod();
				if (method == null)
				{
					continue;
				}
				Assembly assembly = method.DeclaringType?.Assembly;
				if (assembly == null || assembly == typeof(OfficialKeyBridge).Assembly || assembly == typeof(LocEngine).Assembly)
				{
					continue;
				}
				string text2 = LocEngine.PluginAssemblyGuid(assembly);
				if (text2 != null && !string.Equals(text2, ValheimCNPlugin.GUID, StringComparison.OrdinalIgnoreCase))
				{
					if (!_usedTokens.TryGetValue(text2, out var value))
					{
						value = new HashSet<string>(StringComparer.Ordinal);
						_usedTokens[text2] = value;
					}
					value.Add(text);
					break;
				}
			}
		}
		catch
		{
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
}
