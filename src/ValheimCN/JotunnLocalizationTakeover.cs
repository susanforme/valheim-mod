using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx;
using HarmonyLib;
using Newtonsoft.Json.Linq;

namespace ValheimCN;

internal static class JotunnLocalizationTakeover
{
	private static Type _tCustomLoc;

	private static PropertyInfo _pSourceMod;

	private static PropertyInfo _pMap;

	private static MethodInfo _mGetTranslations;

	private static MethodInfo _mGetLanguages;

	private static MethodInfo _mAddJsonFile;

	private static bool _probed;

	private static bool _installed;

	private static bool _hookedAddJsonFile;

	private static bool _hookedLmPrefix;

	private static bool _hookedTryTranslate;

	private static Type _tLM;

	private static FieldInfo _fLocalizations;

	private static FieldInfo _fTranslations;

	private static readonly List<object> Registered = new List<object>();

	private static readonly HashSet<string> OfficialTokens = new HashSet<string>(StringComparer.Ordinal);

	private static bool _officialSnapshotted;

	private static bool _snapshotClean;

	private static bool _dirty;

	private static int _retries;

	private static int _probeTries;

	private static int _installTries;

	private static readonly HashSet<string> Done = new HashSet<string>(StringComparer.Ordinal);

	private const int MaxRetries = 3600;

	private static readonly Dictionary<string, string> ChainZhCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> _tokenOwner = new Dictionary<string, string>(StringComparer.Ordinal);

	private static int _tokenOwnerStamp = -1;

	private static readonly Dictionary<string, string> _tokenEn = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly HashSet<string> _tokenAmbiguous = new HashSet<string>(StringComparer.Ordinal);

	private static readonly Regex SlotRe = new Regex("\\{(\\d+)\\}", RegexOptions.Compiled);

	internal static bool HasCleanOfficialSnapshot => _snapshotClean;

	internal static string StatusLine
	{
		get
		{
			if (_tCustomLoc == null)
			{
				if (_installTries <= 0)
				{
					return "未探测（插件未走到 Install）";
				}
				return "未探测到 Jötunn（已重试 " + _installTries + " 次；该整合包未装 Jötunn 属正常）";
			}
			if (!_installed)
			{
				return "已探测到 Jötunn 但挂载未完成（见启动日志的告警）";
			}
			return "AddJsonFile=" + (_hookedAddJsonFile ? "已挂" : "未找到") + " | LoadAndSetupModLanguages=" + (_hookedLmPrefix ? "已挂" : "未找到") + " | TryTranslate链修复=" + (_hookedTryTranslate ? "已挂" : "未找到") + " | 干净官方快照=" + (_snapshotClean ? "有" : (_officialSnapshotted ? "有但非干净（兜底取的）" : "从未取到")) + " | 已登记语言表实例=" + Registered.Count;
		}
	}

	internal static int TokenOwnerCount
	{
		get
		{
			try
			{
				RebuildTokenOwners();
			}
			catch (Exception)
			{
			}
			return _tokenOwner.Count;
		}
	}

	internal static void Install(Harmony harmony, bool quiet)
	{
		if (_installed)
		{
			return;
		}
		if (!Probe())
		{
			_probeTries++;
			if (!quiet && _probeTries == 1)
			{
				ValheimCNPlugin.Log("尚未发现 Jotunn，先跳过「Jotunn 语言表接管」并继续重试（Jotunn 可能尚未加载完；确实未装 Jotunn 的整合包属正常现象）。");
			}
			return;
		}
		try
		{
			_mAddJsonFile = AccessTools.Method(_tCustomLoc, "AddJsonFile", new Type[2]
			{
				typeof(string),
				typeof(string)
			});
			if (_mAddJsonFile != null)
			{
				harmony.Patch(_mAddJsonFile, null, new HarmonyMethod(AccessTools.Method(typeof(JotunnLocalizationTakeover), "AddJsonFilePostfix")));
				_hookedAddJsonFile = true;
			}
			Type type = (_tLM = AccessTools.TypeByName("Jotunn.Managers.LocalizationManager"));
			MethodInfo methodInfo = ((type != null) ? AccessTools.Method(type, "LoadAndSetupModLanguages") : null);
			if (methodInfo != null)
			{
				harmony.Patch(methodInfo, new HarmonyMethod(AccessTools.Method(typeof(JotunnLocalizationTakeover), "LoadAndSetupModLanguagesPrefix")));
				_hookedLmPrefix = true;
			}
			MethodInfo methodInfo2 = AccessTools.Method(_tCustomLoc, "TryTranslate", new Type[1] { typeof(string) });
			if (methodInfo2 != null)
			{
				harmony.Patch(methodInfo2, null, new HarmonyMethod(AccessTools.Method(typeof(JotunnLocalizationTakeover), "TryTranslatePostfix")));
				_hookedTryTranslate = true;
			}
			_installed = true;
			ValheimCNPlugin.Log("Jotunn 语言表接管已挂载" + ((_mAddJsonFile != null) ? "" : "（⚠ AddJsonFile 未找到，接管不会生效）") + ((methodInfo != null) ? "" : "（⚠ 未找到 LoadAndSetupModLanguages，官方 token 快照将退化）") + (_hookedTryTranslate ? "" : "（⚠ 未找到 CustomLocalization.TryTranslate，查找链修复不生效）") + "。");
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("Jotunn 语言表接管挂载失败：" + ex.Message);
		}
	}

	private static bool Probe()
	{
		if (_tCustomLoc != null)
		{
			return true;
		}
		try
		{
			_tCustomLoc = GameTypes.FindQualified("Jotunn.Entities.CustomLocalization");
			if (_tCustomLoc == null)
			{
				return false;
			}
			_pSourceMod = AccessTools.Property(_tCustomLoc, "SourceMod");
			_pMap = AccessTools.Property(_tCustomLoc, "Map");
			_mGetLanguages = AccessTools.Method(_tCustomLoc, "GetLanguages");
			_mGetTranslations = AccessTools.Method(_tCustomLoc, "GetTranslations", new Type[1] { typeof(string).MakeByRefType() }) ?? AccessTools.Method(_tCustomLoc, "GetTranslations");
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("探测 Jotunn CustomLocalization 失败：" + ex.Message);
			_tCustomLoc = null;
		}
		_probed = _tCustomLoc != null;
		return _tCustomLoc != null;
	}

	private static void AddJsonFilePostfix(object __instance)
	{
		try
		{
			if (__instance == null)
			{
				return;
			}
			for (int i = 0; i < Registered.Count; i++)
			{
				if (Registered[i] == __instance)
				{
					_dirty = true;
					return;
				}
			}
			Registered.Add(__instance);
			_dirty = true;
		}
		catch
		{
		}
	}

	private static void LoadAndSetupModLanguagesPrefix(object __0)
	{
		try
		{
			SnapshotOfficial(__0 as Localization, clean: true);
		}
		catch
		{
		}
	}

	internal static HashSet<string> AllModTokenKeys()
	{
		if (_tCustomLoc == null)
		{
			return null;
		}
		try
		{
			Type type = _tLM ?? AccessTools.TypeByName("Jotunn.Managers.LocalizationManager");
			if (type == null)
			{
				return null;
			}
			object obj = null;
			try
			{
				PropertyInfo propertyInfo = AccessTools.Property(type, "Instance");
				if (propertyInfo != null)
				{
					obj = propertyInfo.GetValue(null, null);
				}
			}
			catch
			{
			}
			if (obj == null)
			{
				return null;
			}
			if (_fLocalizations == null)
			{
				_fLocalizations = AccessTools.Field(type, "Localizations");
			}
			if (_fLocalizations == null)
			{
				return null;
			}
			if (!(_fLocalizations.GetValue(obj) is IEnumerable enumerable))
			{
				return null;
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				object obj3 = item;
				Type type2 = item.GetType();
				PropertyInfo propertyInfo2 = (type2.IsGenericType ? type2.GetProperty("Value") : null);
				if (propertyInfo2 != null)
				{
					obj3 = propertyInfo2.GetValue(item, null);
				}
				if (obj3 == null)
				{
					continue;
				}
				Dictionary<string, string> dictionary = Table(obj3, "English");
				if (dictionary == null)
				{
					foreach (string item2 in LanguagesOf(obj3))
					{
						dictionary = Table(obj3, item2);
						if (dictionary != null)
						{
							break;
						}
					}
				}
				if (dictionary == null)
				{
					continue;
				}
				foreach (KeyValuePair<string, string> item3 in dictionary)
				{
					if (!string.IsNullOrEmpty(item3.Key))
					{
						hashSet.Add(item3.Key);
					}
				}
			}
			return hashSet;
		}
		catch
		{
			return null;
		}
	}

	internal static bool IsOfficialToken(string key)
	{
		if (_snapshotClean && !string.IsNullOrEmpty(key))
		{
			return OfficialTokens.Contains(key);
		}
		return false;
	}

	internal static void Tick()
	{
		if (!_installed)
		{
			if (_installTries < 3600)
			{
				_installTries++;
				Install(ValheimCNPlugin.HarmonyInstance, quiet: true);
			}
			else if (_installTries == 3600)
			{
				_installTries++;
				ValheimCNPlugin.Log("Jotunn 等待超过 " + 60 + " 秒仍未出现，放弃「Jotunn 语言表接管」（本次会话 adapter.tokens 将为空）");
			}
			if (!_installed)
			{
				return;
			}
		}
		SweepLocalizations();
		if (!_dirty)
		{
			return;
		}
		if (ValheimCNPlugin.CfgJotunnTakeover == null || !ValheimCNPlugin.CfgJotunnTakeover.Value)
		{
			_dirty = false;
			return;
		}
		try
		{
			Flush();
		}
		catch (Exception ex)
		{
			_dirty = false;
			ValheimCNPlugin.Warn("Jotunn 语言表接管执行失败：" + ex.Message);
		}
	}

	private static void Flush()
	{
		_dirty = false;
		SweepLocalizations();
		if (Registered.Count == 0)
		{
			return;
		}
		Localization instance = Localization.instance;
		if (instance == null)
		{
			_dirty = true;
			return;
		}
		if (_fTranslations == null)
		{
			_fTranslations = AccessTools.Field(typeof(Localization), "m_translations");
		}
		if (_fTranslations == null)
		{
			ValheimCNPlugin.Warn("Jotunn 语言表接管：未找到 Localization.m_translations，接管停用。");
			return;
		}
		if (!(_fTranslations.GetValue(instance) is Dictionary<string, string> dictionary))
		{
			_dirty = true;
			return;
		}
		if (!_officialSnapshotted)
		{
			SnapshotOfficial(instance, clean: false);
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		bool flag = false;
		for (int i = 0; i < Registered.Count; i++)
		{
			object obj = Registered[i];
			if (obj == null)
			{
				continue;
			}
			string text = GuidOf(obj);
			if (string.IsNullOrEmpty(text))
			{
				continue;
			}
			ModDictionary modDictionary = LocEngine.Get(text);
			if (modDictionary == null)
			{
				continue;
			}
			if (!modDictionary.Active)
			{
				flag = true;
				continue;
			}
			Dictionary<string, string> dictionary2 = Table(obj, "English");
			Dictionary<string, string> dictionary3 = ChineseTable(obj);
			if (dictionary2 != null)
			{
				foreach (KeyValuePair<string, string> item in dictionary2)
				{
					OfficialTokens.Remove(item.Key);
				}
			}
			if (dictionary3 != null)
			{
				foreach (KeyValuePair<string, string> item2 in dictionary3)
				{
					OfficialTokens.Remove(item2.Key);
				}
			}
			num++;
			if (dictionary2 != null)
			{
				foreach (KeyValuePair<string, string> item3 in dictionary2)
				{
					string key = item3.Key;
					string value = item3.Value;
					if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(value) || IsMetaToken(key) || OfficialTokens.Contains(key) || Done.Contains(text + "\0" + key))
					{
						continue;
					}
					string text2 = OurTranslate(modDictionary, value);
					if (text2 != null && !string.Equals(text2, value, StringComparison.Ordinal))
					{
						if (!SlotsSafe(value, text2))
						{
							Done.Add(text + "\0" + key);
							num4++;
						}
						else
						{
							dictionary[key] = text2;
							Done.Add(text + "\0" + key);
							num2++;
						}
					}
				}
			}
			if ((ValheimCNPlugin.CfgJotunnOfficialFill != null && !ValheimCNPlugin.CfgJotunnOfficialFill.Value) || dictionary3 == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, string> item4 in dictionary3)
			{
				string key2 = item4.Key;
				string value2 = item4.Value;
				if (!string.IsNullOrEmpty(key2) && !string.IsNullOrEmpty(value2) && !IsMetaToken(key2) && !OfficialTokens.Contains(key2) && !Done.Contains(text + "\0" + key2))
				{
					string value3 = null;
					dictionary2?.TryGetValue(key2, out value3);
					if (!string.IsNullOrEmpty(value3) && !SlotsSafe(value3, value2))
					{
						Done.Add(text + "\0" + key2);
						num4++;
					}
					else
					{
						dictionary[key2] = value2;
						Done.Add(text + "\0" + key2);
						num3++;
					}
				}
			}
		}
		if (flag)
		{
			if (++_retries < 3600)
			{
				_dirty = true;
			}
			else
			{
				ValheimCNPlugin.Warn("Jotunn 语言表接管：仍有词典未激活，已停止重试。");
			}
		}
		else
		{
			_retries = 0;
		}
		if (num2 + num3 > 0 || num4 > 0)
		{
			ValheimCNPlugin.Log("Jotunn 语言表接管：" + num + " 个 MOD，写入 " + (num2 + num3) + " 条（本插件译文 " + num2 + " / MOD 自带中文 " + num3 + "）" + ((num4 > 0) ? ("，跳过占位符不安全 " + num4 + " 条") : "") + "。");
		}
	}

	private static void SweepLocalizations()
	{
		try
		{
			Type type = _tLM ?? AccessTools.TypeByName("Jotunn.Managers.LocalizationManager");
			if (type == null)
			{
				return;
			}
			if (_fLocalizations == null)
			{
				_fLocalizations = AccessTools.Field(type, "Localizations");
			}
			if (_fLocalizations == null)
			{
				return;
			}
			object obj = null;
			try
			{
				PropertyInfo propertyInfo = AccessTools.Property(type, "Instance");
				if (propertyInfo != null)
				{
					obj = propertyInfo.GetValue(null, null);
				}
			}
			catch
			{
			}
			if (obj == null || !(_fLocalizations.GetValue(obj) is IEnumerable enumerable))
			{
				return;
			}
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				object obj3 = item;
				Type type2 = item.GetType();
				PropertyInfo propertyInfo2 = (type2.IsGenericType ? type2.GetProperty("Value") : null);
				if (propertyInfo2 != null)
				{
					obj3 = propertyInfo2.GetValue(item, null);
				}
				if (obj3 == null)
				{
					continue;
				}
				bool flag = false;
				for (int i = 0; i < Registered.Count; i++)
				{
					if (Registered[i] == obj3)
					{
						flag = true;
						break;
					}
				}
				if (!flag)
				{
					Registered.Add(obj3);
					_dirty = true;
				}
			}
		}
		catch
		{
		}
	}

	private static void TryTranslatePostfix(object __instance, string __0, ref string __result)
	{
		try
		{
			if (string.IsNullOrEmpty(__result) || HasCjk(__result) || (ValheimCNPlugin.CfgJotunnTakeover != null && !ValheimCNPlugin.CfgJotunnTakeover.Value))
			{
				return;
			}
			string text = ((__0 != null && __0.Length > 0 && __0[0] == '$') ? __0.Substring(1) : __0);
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			if (ChainZhCache.TryGetValue(text, out var value))
			{
				if (!string.IsNullOrEmpty(value))
				{
					__result = value;
				}
				return;
			}
			value = ResolveChainZh(__instance, text, __result, out var dictReady);
			if (dictReady)
			{
				ChainZhCache[text] = value;
			}
			if (!string.IsNullOrEmpty(value))
			{
				__result = value;
			}
		}
		catch
		{
		}
	}

	private static string ResolveChainZh(object inst, string token, string english, out bool dictReady)
	{
		dictReady = false;
		try
		{
			if (IsMetaToken(token))
			{
				dictReady = true;
				return null;
			}
			string text = GuidOf(inst);
			ModDictionary modDictionary = ((text != null) ? LocEngine.Get(text) : null);
			if (modDictionary == null)
			{
				return null;
			}
			if (!modDictionary.Active)
			{
				return null;
			}
			dictReady = true;
			if (modDictionary.DeclaredTokens.TryGetValue(token, out var value) && !string.IsNullOrEmpty(value) && !string.Equals(value, token, StringComparison.Ordinal))
			{
				return value;
			}
			if (string.IsNullOrEmpty(english))
			{
				return null;
			}
			value = OurTranslate(modDictionary, english);
			if (string.IsNullOrEmpty(value) || string.Equals(value, english, StringComparison.Ordinal))
			{
				return null;
			}
			if (!SlotsSafe(english, value))
			{
				return null;
			}
			return value;
		}
		catch
		{
			return null;
		}
	}

	private static bool HasCjk(string s)
	{
		foreach (char c in s)
		{
			if (c >= '一' && c <= '鿿')
			{
				return true;
			}
		}
		return false;
	}

	internal static JObject CaptureTokensFor(string guid)
	{
		try
		{
			if (_tCustomLoc == null || string.IsNullOrEmpty(guid))
			{
				return null;
			}
			JObject jObject = new JObject();
			SweepLocalizations();
			for (int i = 0; i < Registered.Count; i++)
			{
				object obj = Registered[i];
				if (obj == null || !string.Equals(GuidOf(obj), guid, StringComparison.Ordinal))
				{
					continue;
				}
				Dictionary<string, string> dictionary = Table(obj, "English");
				if (dictionary == null)
				{
					continue;
				}
				foreach (KeyValuePair<string, string> item in dictionary)
				{
					string key = item.Key;
					string value = item.Value;
					if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(value) && !IsMetaToken(key) && jObject[key] == null)
					{
						jObject[key] = new JObject
						{
							["src"] = value,
							["zh"] = ""
						};
					}
				}
			}
			return jObject;
		}
		catch
		{
			return null;
		}
	}

	internal static string OwnerOfToken(string token)
	{
		if (string.IsNullOrEmpty(token))
		{
			return null;
		}
		try
		{
			RebuildTokenOwners();
			string value;
			return _tokenOwner.TryGetValue(token, out value) ? value : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static void RebuildTokenOwners()
	{
		if (_tokenOwnerStamp == Registered.Count)
		{
			return;
		}
		_tokenOwnerStamp = Registered.Count;
		_tokenOwner.Clear();
		_tokenEn.Clear();
		_tokenAmbiguous.Clear();
		for (int i = 0; i < Registered.Count; i++)
		{
			object obj = Registered[i];
			if (obj == null)
			{
				continue;
			}
			string value = GuidOf(obj);
			if (string.IsNullOrEmpty(value))
			{
				continue;
			}
			Dictionary<string, string> dictionary = Table(obj, "English");
			if (dictionary == null)
			{
				continue;
			}
			foreach (KeyValuePair<string, string> item in dictionary)
			{
				if (!string.IsNullOrEmpty(item.Key))
				{
					if (!_tokenOwner.ContainsKey(item.Key))
					{
						_tokenOwner[item.Key] = value;
						_tokenEn[item.Key] = item.Value ?? "";
					}
					else
					{
						_tokenAmbiguous.Add(item.Key);
					}
				}
			}
		}
	}

	internal static bool TryBridgeModToken(string token, out string guid, out string english)
	{
		guid = null;
		english = null;
		if (string.IsNullOrEmpty(token))
		{
			return false;
		}
		try
		{
			RebuildTokenOwners();
			if (_tokenAmbiguous.Contains(token))
			{
				return false;
			}
			if (!_tokenOwner.TryGetValue(token, out guid))
			{
				return false;
			}
			if (!_tokenEn.TryGetValue(token, out english) || string.IsNullOrEmpty(english))
			{
				return false;
			}
			return true;
		}
		catch
		{
			guid = null;
			english = null;
			return false;
		}
	}

	private static string GuidOf(object inst)
	{
		try
		{
			if (_pSourceMod == null)
			{
				return null;
			}
			return (_pSourceMod.GetValue(inst, null) as BepInPlugin)?.GUID;
		}
		catch
		{
			return null;
		}
	}

	private static Dictionary<string, Dictionary<string, string>> MapOf(object inst)
	{
		if (_pMap == null)
		{
			return null;
		}
		try
		{
			return _pMap.GetValue(inst, null) as Dictionary<string, Dictionary<string, string>>;
		}
		catch
		{
			return null;
		}
	}

	private static List<string> LanguagesOf(object inst)
	{
		Dictionary<string, Dictionary<string, string>> dictionary = MapOf(inst);
		if (dictionary != null && dictionary.Count > 0)
		{
			return new List<string>(dictionary.Keys);
		}
		List<string> list = new List<string>();
		if (_mGetLanguages == null)
		{
			return list;
		}
		try
		{
			if (_mGetLanguages.Invoke(inst, null) is IEnumerable<string> enumerable)
			{
				foreach (string item in enumerable)
				{
					list.Add(item);
				}
			}
		}
		catch
		{
		}
		return list;
	}

	private static Dictionary<string, string> Table(object inst, string language)
	{
		if (string.IsNullOrEmpty(language))
		{
			return null;
		}
		Dictionary<string, Dictionary<string, string>> dictionary = MapOf(inst);
		if (dictionary != null && dictionary.TryGetValue(language, out var value) && value != null && value.Count > 0)
		{
			return value;
		}
		if (_mGetTranslations == null)
		{
			return null;
		}
		try
		{
			if (!(_mGetTranslations.Invoke(inst, new object[1] { language }) is IReadOnlyDictionary<string, string> { Count: not 0 } readOnlyDictionary))
			{
				return null;
			}
			if (readOnlyDictionary is Dictionary<string, string> result)
			{
				return result;
			}
			Dictionary<string, string> dictionary2 = new Dictionary<string, string>(readOnlyDictionary.Count, StringComparer.Ordinal);
			foreach (KeyValuePair<string, string> item in readOnlyDictionary)
			{
				dictionary2[item.Key] = item.Value;
			}
			return dictionary2;
		}
		catch
		{
			return null;
		}
	}

	private static Dictionary<string, string> ChineseTable(object inst)
	{
		foreach (string item in LanguagesOf(inst))
		{
			if (string.IsNullOrEmpty(item))
			{
				continue;
			}
			string text = item.ToLowerInvariant();
			if (text.IndexOf("chin", StringComparison.Ordinal) >= 0 || text.IndexOf("zh", StringComparison.Ordinal) == 0)
			{
				Dictionary<string, string> dictionary = Table(inst, item);
				if (dictionary != null && dictionary.Count > 0)
				{
					return dictionary;
				}
			}
		}
		return null;
	}

	private static string OurTranslate(ModDictionary d, string src)
	{
		try
		{
			string text = d.TranslateGlobal(src);
			if (!string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		catch
		{
		}
		try
		{
			string text2 = d.TranslateWholeUnattributed(src);
			if (!string.IsNullOrEmpty(text2))
			{
				return text2;
			}
		}
		catch
		{
		}
		return null;
	}

	private static bool IsMetaToken(string token)
	{
		if (string.IsNullOrEmpty(token))
		{
			return true;
		}
		string text = token.ToLowerInvariant();
		switch (text)
		{
		case "localization_version":
		case "version":
		case "language":
			return true;
		default:
			if (text.EndsWith("_version", StringComparison.Ordinal))
			{
				return true;
			}
			if (text.EndsWith("_language", StringComparison.Ordinal))
			{
				return true;
			}
			return false;
		}
	}

	private static bool SlotsSafe(string src, string dst)
	{
		try
		{
			if (dst.IndexOf('{') < 0)
			{
				return true;
			}
			if (src.IndexOf('{') < 0)
			{
				return false;
			}
			foreach (Match item in SlotRe.Matches(dst))
			{
				if (src.IndexOf("{" + item.Groups[1].Value + "}", StringComparison.Ordinal) < 0)
				{
					return false;
				}
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void SnapshotOfficial(Localization loc, bool clean)
	{
		if (loc == null || _officialSnapshotted)
		{
			return;
		}
		_officialSnapshotted = true;
		_snapshotClean = clean;
		try
		{
			if (_fTranslations == null)
			{
				_fTranslations = AccessTools.Field(typeof(Localization), "m_translations");
			}
			if (!(_fTranslations?.GetValue(loc) is Dictionary<string, string> dictionary))
			{
				return;
			}
			OfficialTokens.Clear();
			foreach (string key in dictionary.Keys)
			{
				OfficialTokens.Add(key);
			}
		}
		catch
		{
		}
	}
}
