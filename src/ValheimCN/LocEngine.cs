using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using BepInEx.Logging;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ValheimCN;

internal static class LocEngine
{
	private static class Diagnostics
	{
		private static readonly Dictionary<string, int> Counts = new Dictionary<string, int>(StringComparer.Ordinal);

		private static readonly List<string> Details = new List<string>();

		private const int MaxDetailPerShape = 200;

		internal const string ShapeLiteralShort = "字面量不足";

		internal const string ShapeNarrowPass = "窄字面量放行";

		internal const string ShapeBadTemplate = "模板无效";

		internal const string ShapeBadRegex = "正则无效";

		internal const string ShapeEmptyReplacement = "待翻模板未填译";

		internal static void Note(string shape, string modName, string text)
		{
			Counts.TryGetValue(shape, out var value);
			Counts[shape] = value + 1;
			if (value < 200)
			{
				Details.Add(shape + "\t" + modName + "\t" + text);
			}
		}

		internal static void Reset()
		{
			Counts.Clear();
			Details.Clear();
		}

		internal static void Flush(string dictDir)
		{
			try
			{
				if (Counts.Count == 0)
				{
					return;
				}
				int num = 0;
				foreach (KeyValuePair<string, int> count in Counts)
				{
					num += count.Value;
				}
				List<string> list = new List<string>();
				string[] array = new string[4] { "字面量不足", "窄字面量放行", "模板无效", "正则无效" };
				foreach (string text in array)
				{
					if (Counts.TryGetValue(text, out var value) && value > 0)
					{
						list.Add(text + " " + value);
					}
				}
				LogInfo("[诊断] 插值规则体检：" + num + " 条（" + string.Join(" / ", list) + "）。逐条明细见 config/ValheimCN/_diagnostics.txt。 [引擎闸 e009-20261009: 整串通道改「最具体者先赢」运行序(非 chain 模板段内按最长字面量降序、并列按字面量骨架总长降序；chain/pattern 原位不动) —— 治「通用包裹模板抢跑」：SLS 宿敌描述被锚长 9 的 `{0} {1}, {2:0.#}% chance.` 抢在锚长 78 的专用整句之前 ｜ 承 e008：键片段通道(按词边界切 token → 整串相等查表：词典 globalExact 原样/归一化 + 官方资源桥) —— 治「动态 key 塞进静态胶水句」的拼接串（SLS 地点重置面板 133 个 prefab 名条条有官方中文却留英文） ｜ 承 e007：归一骨架收紧(捕获组仅在组体无 ASCII 字母时折叠 —— 治 (in X)/(not in X)、(bone)/(blood)、{n} {m:P0} 同形误并导致的译文消失/错译串位) ｜ 承 e006：patterns 并集三档(有家/纯正则/无家模板；全库 1,693 条已译不丢) + 点直取结账兜底(ReportAfterSec/候选计数) + ToString 拒挂 ｜ 承 e004：有家模板放宽片段闸(FragCapable→MinAnchorLen / minSpan→8) + 点直取 PointDirectBridge]");
				if (string.IsNullOrEmpty(dictDir))
				{
					return;
				}
				StringBuilder stringBuilder = new StringBuilder();
				stringBuilder.Append("# ValheimCN 加载期诊断（每次启动重写）\n");
				stringBuilder.Append("# 列：形态\t所属 MOD\t规则原文\n");
				foreach (string detail in Details)
				{
					stringBuilder.Append(detail).Append('\n');
				}
				File.WriteAllText(Path.Combine(dictDir, "_diagnostics.txt"), stringBuilder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
			}
			catch (Exception ex)
			{
				LogInfo("[诊断] 明细写入失败（已忽略）：" + ex.Message);
			}
		}
	}

	internal static string DictDir;

	private static ManualLogSource _logger;

	private static readonly List<ModDictionary> Dicts = new List<ModDictionary>();

	private static string _cachedLang;

	private static float _nextLangCheck = -1f;

	private static bool _hasInactive;

	private static float _nextActivationCheck;

	private static int _lastActiveCount = -1;

	private static float _startupUntil;

	private const float StartupWindow = 45f;

	private const float FastGap = 0.1f;

	private const float SlowGap = 5f;

	internal static int ActivationStamp;

	internal static readonly Dictionary<string, string> PluginNameOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, string> _pendingDictFiles = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

	private static readonly HashSet<string> _loadedDictBases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private static readonly Dictionary<string, ModDictionary> _byGuid = new Dictionary<string, ModDictionary>(StringComparer.OrdinalIgnoreCase);

	private const int I18nMaxTries = 40;

	private static string[] _debugSubstrings;

	private static string _debugSubstringsRaw;

	private static readonly HashSet<string> DebugLogged = new HashSet<string>(StringComparer.Ordinal);

	private static readonly string[] DebugBuiltinSubstrings = new string[10] { "Chestguard", "Skirt of Neck", "Lumberjack", "lc_worker", "Fehu", "Uruz", "Ansuz", "Tiwaz", "Sowilo", "msg_added" };

	private const int DebugMaxLogChars = 4000;

	private const int DebugMaxEscapeChars = 400;

	private static readonly string[] DebugLogMarkers = new string[6] { "[Info", "[Warning", "[Error", "[Debug", "[Unity Log]", "LogOutput.log" };

	private static string _lastHitSource = "miss";

	internal static long CntPoint;

	internal static long CntAttributed;

	internal static long CntFallback;

	internal static long CntMiss;

	internal static long CntFace;

	private static readonly ConcurrentDictionary<string, int> _silent = new ConcurrentDictionary<string, int>(StringComparer.Ordinal);

	private const int MaxTranslatableLength = 8192;

	private static readonly HashSet<string> OutletSeen = new HashSet<string>(StringComparer.Ordinal);

	private static readonly object OutletLock = new object();

	private const int OutletCap = 64;

	private static readonly HashSet<string> RichTags = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"color", "size", "b", "i", "u", "s", "mark", "sub", "sup", "align",
		"alpha", "cspace", "font", "indent", "line-height", "lineheight", "link", "margin", "mspace", "nobr",
		"page", "pos", "rotate", "sprite", "strikethrough", "style", "underline", "voffset", "width", "gradient",
		"material", "quad", "br"
	};

	private static readonly Regex TagRx = new Regex("</?([a-zA-Z][a-zA-Z0-9]*)[^>]*>", RegexOptions.Compiled);

	private static readonly Dictionary<string, string> UnattributedCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private static bool _unattributedOn = true;

	private static readonly Regex DecoratedNameTag = new Regex("^<color=[^>]*>(.*?)</color>$", RegexOptions.Compiled);

	private static readonly Regex TaggedPrefixName = new Regex("^(<color=[^>]*>)([^<>]{1,40})(</color>)[ \\t]+([^<>]{2,80})$", RegexOptions.Compiled);

	private static readonly Regex TaggedSuffixName = new Regex("^([^<>]{2,80})[ \\t]+(<color=[^>]*>)([^<>]{1,40})(</color>)$", RegexOptions.Compiled);

	private const int DecoratedMaxSide = 3;

	private const int DecoratedMinBase = 3;

	private static bool _tokenBridgeOn = true;

	internal static long CntFallbackObserved;

	internal static int VerbatimRejected;

	private static readonly HashSet<string> ObservedGap = new HashSet<string>(StringComparer.Ordinal);

	private static readonly object ObservedGapLock = new object();

	private const int ObservedGapCap = 50000;

	private static readonly HashSet<string> MissLogged = new HashSet<string>(StringComparer.Ordinal);

	private static readonly HashSet<string> AmbiguityLogged = new HashSet<string>(StringComparer.Ordinal);

	private static Dictionary<string, string> _declaredTokenMap;

	private static readonly HashSet<string> TokenBridgeLogged = new HashSet<string>(StringComparer.Ordinal);

	private const char SlotMask = '\ue000';

	private static readonly Regex IdentListPart = new Regex("^[A-Za-z][A-Za-z0-9_\\-]*$", RegexOptions.Compiled);

	private static readonly HashSet<string> IdentListLogged = new HashSet<string>(StringComparer.Ordinal);

	private static readonly Regex AsciiPhrase = new Regex("[A-Za-z][A-Za-z0-9'\\-\\.&]*(?: [A-Za-z0-9'\\-\\.&]+)*", RegexOptions.Compiled);

	private const int AsciiPhraseMinLen = 3;

	private const int AsciiPhraseMaxTokens = 6;

	private static readonly Regex CountLikeTag = new Regex("^[xX]?[\\d\\.,]+$", RegexOptions.Compiled);

	private static readonly Dictionary<string, string> GuiCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private static readonly Dictionary<string, string> CfgCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private const int CacheCap = 16384;

	internal static int CfgEpoch;

	private static readonly Dictionary<string, string> AnchorOwnerCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private const int AnchorOwnerCacheCap = 16384;

	private static Dictionary<Assembly, string> _pluginAsmToGuid;

	private static int _pluginMapCount = -1;

	internal static long CntVertexObserved;

	private static int vxObservedSamples;

	private static readonly ConcurrentQueue<string> VertexObserved = new ConcurrentQueue<string>();

	private static readonly HashSet<string> LineageSeen = new HashSet<string>(StringComparer.Ordinal);

	internal static long CntLineageObserved;

	private static readonly object LineageSeenLock = new object();

	private static readonly string[] ProxyLibraryNames = new string[11]
	{
		"BepInEx", "0Harmony", "HarmonyLib", "Harmony", "Jotunn", "ItemManager", "ServerSync", "Vapok.Common", "shudnal.Common", "ConditionalConfigSync",
		"NewtonsoftJsonDetector"
	};

	private static readonly Dictionary<Assembly, bool> _proxyLibCache = new Dictionary<Assembly, bool>();

	internal static int DictCount => Dicts.Count;

	internal static int PendingDictCount => _pendingDictFiles.Count;

	internal static IList<ModDictionary> AllDicts => Dicts;

	internal static int EntryCount
	{
		get
		{
			int num = 0;
			for (int i = 0; i < Dicts.Count; i++)
			{
				num += Dicts[i].Regexes.Count + Dicts[i].GlobalExact.Count + Dicts[i].GlobalRegexes.Count;
			}
			return num;
		}
	}

	internal static int ActiveCount
	{
		get
		{
			int num = 0;
			for (int i = 0; i < Dicts.Count; i++)
			{
				if (Dicts[i].Active)
				{
					num++;
				}
			}
			return num;
		}
	}

	internal static string LastHitSource => _lastHitSource;

	internal static IList<ModDictionary> Dictionaries => Dicts;

	internal static bool ConfigUiEnabled
	{
		get
		{
			if (ValheimCNPlugin.CfgConfigDescriptions == null || !ValheimCNPlugin.CfgConfigDescriptions.Value)
			{
				return false;
			}
			if (!ShouldTranslate())
			{
				return false;
			}
			RefreshActiveStateIfStale();
			return true;
		}
	}

	private static void LogInfo(string msg)
	{
		if (!ValheimCNPlugin.InfoMuted)
		{
			_logger?.LogInfo(msg);
		}
	}

	internal static void Initialize(string configPath, ManualLogSource logger)
	{
		_logger = logger;
		DictDir = Path.Combine(configPath, "ValheimCN");
		Directory.CreateDirectory(DictDir);
		Stopwatch stopwatch = Stopwatch.StartNew();
		Stopwatch stopwatch2 = Stopwatch.StartNew();
		SeedBundledDictionaries();
		try
		{
			EmbeddedAssets.SeedMissing(configPath);
		}
		catch (Exception ex)
		{
			_logger?.LogWarning("释放 DLL 内置配置失败：" + ex.Message);
		}
		long elapsedMilliseconds = stopwatch2.ElapsedMilliseconds;
		Stopwatch stopwatch3 = Stopwatch.StartNew();
		LoadAll();
		long elapsedMilliseconds2 = stopwatch3.ElapsedMilliseconds;
		Stopwatch stopwatch4 = Stopwatch.StartNew();
		RefreshActiveState();
		long elapsedMilliseconds3 = stopwatch4.ElapsedMilliseconds;
		stopwatch.Stop();
		int num = 0;
		for (int i = 0; i < Dicts.Count; i++)
		{
			if (Dicts[i].Active)
			{
				num++;
			}
		}
		LogInfo($"[ValheimCN] 初始化完成：总 {stopwatch.ElapsedMilliseconds} ms " + string.Format("（释放内置词典 {0} ms / 加载 {1} 条词典 {2} ms / 激活 {3} 条 {4} ms）", new object[5] { elapsedMilliseconds, Dicts.Count, elapsedMilliseconds2, num, elapsedMilliseconds3 }));
		try
		{
			LogInfo("[ValheimCN] 逻辑链自检 → 顶点插件 " + VertexScope.Count + " 个；" + VertexIndex.Info + "；API 种类表 " + ApiKinds.Info);
		}
		catch (Exception ex)
		{
			LogInfo("[ValheimCN] 逻辑链自检失败：" + ex.Message);
		}
	}

	private static void SeedBundledDictionaries()
	{
		try
		{
			string path = Path.Combine(Path.GetDirectoryName(typeof(LocEngine).Assembly.Location) ?? "", "Localization");
			if (!Directory.Exists(path))
			{
				return;
			}
			string[] files = Directory.GetFiles(path, "*.json", SearchOption.AllDirectories);
			foreach (string text in files)
			{
				string text2 = Path.Combine(DictDir, Path.GetFileName(text));
				if (!File.Exists(text2))
				{
					File.Copy(text, text2, overwrite: false);
					LogInfo("已释放词典 " + Path.GetFileName(text) + " 到 " + DictDir);
				}
			}
		}
		catch (Exception ex)
		{
			_logger?.LogWarning("释放内置词典失败：" + ex.Message);
		}
	}

	private static void LoadAll()
	{
		Dicts.Clear();
		_byGuid.Clear();
		_pendingDictFiles.Clear();
		_loadedDictBases.Clear();
		Diagnostics.Reset();
		string[] files;
		try
		{
			files = Directory.GetFiles(DictDir, "*.json", SearchOption.AllDirectories);
		}
		catch (Exception ex)
		{
			_logger?.LogWarning("读取词典目录失败：" + ex.Message);
			return;
		}
		for (int i = 0; i < files.Length; i++)
		{
			string text = DictFileBaseName(files[i]);
			if (text != null && !_pendingDictFiles.ContainsKey(text))
			{
				_pendingDictFiles[text] = files[i];
			}
		}
		int count = _pendingDictFiles.Count;
		SweepPending();
		Diagnostics.Flush(DictDir);
		LogInfo("[ValheimCN] 词典硬闸：目录 " + count + " 份，本次装载 " + _loadedDictBases.Count + " 份（其余待其目标 DLL 加载后懒装）。");
	}

	private static string DictFileBaseName(string file)
	{
		string fileName = Path.GetFileName(file);
		if (fileName.Length <= ".zh-cn.json".Length)
		{
			return null;
		}
		if (!fileName.EndsWith(".zh-cn.json", StringComparison.OrdinalIgnoreCase))
		{
			return null;
		}
		return fileName.Substring(0, fileName.Length - ".zh-cn.json".Length);
	}

	private static HashSet<string> LoadedPluginBases()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		try
		{
			foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
			{
				if (!string.IsNullOrEmpty(pluginInfo.Key))
				{
					hashSet.Add(pluginInfo.Key);
				}
				PluginInfo value = pluginInfo.Value;
				if (value == null)
				{
					continue;
				}
				try
				{
					string location = value.Location;
					if (!string.IsNullOrEmpty(location))
					{
						string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(location);
						if (!string.IsNullOrEmpty(fileNameWithoutExtension))
						{
							hashSet.Add(fileNameWithoutExtension);
						}
					}
				}
				catch (Exception)
				{
				}
			}
		}
		catch (Exception)
		{
		}
		return hashSet;
	}

	private static int SweepPending()
	{
		if (_pendingDictFiles.Count == 0)
		{
			return 0;
		}
		HashSet<string> hashSet = LoadedPluginBases();
		if (hashSet.Count == 0)
		{
			return 0;
		}
		List<KeyValuePair<string, string>> list = null;
		foreach (KeyValuePair<string, string> pendingDictFile in _pendingDictFiles)
		{
			if (hashSet.Contains(pendingDictFile.Key))
			{
				if (list == null)
				{
					list = new List<KeyValuePair<string, string>>();
				}
				list.Add(pendingDictFile);
			}
		}
		if (list == null)
		{
			return 0;
		}
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			_pendingDictFiles.Remove(list[i].Key);
			if (LoadOneDict(list[i].Value))
			{
				num++;
			}
		}
		if (num > 0)
		{
			LogInfo("[ValheimCN] 词典懒装：本次 +" + num + " 份（累计装载 " + Dicts.Count + " 份，尚待 " + _pendingDictFiles.Count + " 份）");
		}
		return num;
	}

	private static bool LoadOneDict(string file)
	{
		try
		{
			ModDictionary modDictionary = Parse(File.ReadAllText(file, Encoding.UTF8), file);
			if (modDictionary == null)
			{
				return false;
			}
			Dicts.Add(modDictionary);
			IndexByGuid(modDictionary);
			string text = DictFileBaseName(file);
			_loadedDictBases.Add(text ?? Path.GetFileName(file));
			if (!string.IsNullOrEmpty(modDictionary.MismatchNote))
			{
				LogInfo(Path.GetFileName(file) + "：" + modDictionary.MismatchNote);
			}
			return true;
		}
		catch (Exception ex)
		{
			_logger?.LogError("词典 " + Path.GetFileName(file) + " 解析失败：" + ex.Message);
			return false;
		}
	}

	private static void IndexByGuid(ModDictionary d)
	{
		if (d == null || d.TargetGuids == null)
		{
			return;
		}
		for (int i = 0; i < d.TargetGuids.Length; i++)
		{
			string text = d.TargetGuids[i];
			if (!string.IsNullOrEmpty(text) && !_byGuid.ContainsKey(text))
			{
				_byGuid[text] = d;
			}
		}
	}

	private static ModDictionary Parse(string json, string path)
	{
		JObject jObject = JObject.Parse(json);
		ModDictionary modDictionary = new ModDictionary
		{
			FilePath = path
		};
		JObject jObject2 = jObject["meta"] as JObject;
		if (jObject2 != null)
		{
			modDictionary.TargetGuid = ((string?)jObject2["targetGuid"]) ?? "";
			modDictionary.TargetGuids = SplitGuids(modDictionary.TargetGuid);
			modDictionary.TargetName = ((string?)jObject2["targetName"]) ?? "";
			modDictionary.TargetVersion = ((string?)jObject2["targetVersion"]) ?? "";
			modDictionary.DisplayName = ((string?)jObject2["displayName"]) ?? "";
			modDictionary.ExpectedMd5 = ((string?)jObject2["md5"]) ?? "";
			modDictionary.ExpectedSize = ((long?)jObject2["size"]).GetValueOrDefault();
		}
		if (string.IsNullOrEmpty(modDictionary.TargetName))
		{
			modDictionary.TargetName = Path.GetFileNameWithoutExtension(path);
		}
		int? num = (int?)jObject2["schema"];
		if (jObject2 == null || num != 4)
		{
			LogInfo(Path.GetFileName(path) + "：非 V4 词典（schema≠4）——旧格式已退役，请重导。");
			return null;
		}
		ParseDict(jObject, modDictionary);
		modDictionary.BuildAnchors();
		VerifyFingerprint(modDictionary);
		return modDictionary;
	}

	private static void ParseExtras(JObject root, ModDictionary d)
	{
		if (root["patterns"] is JArray arr)
		{
			ParseRegexArray(arr, d, d.GlobalRegexes);
		}
		if (root["tokens"] is JObject jObject)
		{
			foreach (KeyValuePair<string, JToken> item in jObject)
			{
				string text = ((item.Value is JObject jObject2) ? ((string?)jObject2["zh"]) : item.Value?.ToString());
				string text2 = ForwardTarget((item.Value is JObject jObject3) ? ((string?)jObject3["src"]) : null);
				if (!string.IsNullOrEmpty(item.Key) && (text2 != null || !string.IsNullOrEmpty(text)) && !string.Equals(text, item.Key, StringComparison.Ordinal))
				{
					d.DeclaredTokens[item.Key] = text2 ?? text;
				}
			}
		}
		if (!(root["officialKeys"] is JArray jArray))
		{
			return;
		}
		foreach (JToken item2 in jArray)
		{
			string text3 = (string?)item2;
			if (!string.IsNullOrEmpty(text3))
			{
				d.OfficialKeys.Add(text3);
			}
		}
	}

	private static void ParseDict(JObject root, ModDictionary d)
	{
		ParseObjects(root["objects"] as JObject, d);
		ParseExtras(root, d);
		CollapseStrings(root["strings"] as JObject, d);
		PropagateTables(root["tables"] as JObject, d);
	}

	private static void PropagateTables(JObject tables, ModDictionary d)
	{
		if (tables == null)
		{
			return;
		}
		int num = 0;
		foreach (KeyValuePair<string, JToken> table in tables)
		{
			if (!(table.Value is JObject jObject))
			{
				continue;
			}
			foreach (KeyValuePair<string, JToken> item in jObject)
			{
				string key = item.Key;
				string text = item.Value?.ToString();
				if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(text) && !string.Equals(key, text, StringComparison.Ordinal))
				{
					bool flag = d.GlobalExact.TryGetValue(text, out var value);
					bool flag2 = d.GlobalExact.TryGetValue(key, out var value2);
					if (flag && !flag2)
					{
						PutStringExact(d, key, value);
						num++;
					}
					else if (flag2 && !flag)
					{
						PutStringExact(d, text, value2);
						num++;
					}
				}
			}
		}
	}

	private static void ParseObjects(JObject groups, ModDictionary d)
	{
		if (groups == null)
		{
			return;
		}
		foreach (KeyValuePair<string, JToken> group in groups)
		{
			if (!(group.Value is JObject jObject))
			{
				continue;
			}
			string key = group.Key;
			foreach (KeyValuePair<string, JToken> item in jObject)
			{
				if (key == "config_section")
				{
					string text = ((item.Value is JValue jValue) ? jValue.ToString() : V4SectionZh(item.Value as JObject));
					if (!string.IsNullOrEmpty(item.Key) && !string.IsNullOrEmpty(text) && !string.Equals(text, item.Key, StringComparison.Ordinal))
					{
						d.ConfigSections[item.Key] = text;
					}
				}
				else
				{
					if (!(item.Value is JObject jObject2))
					{
						continue;
					}
					if (key == "config")
					{
						string key2 = item.Key;
						int num = key2.IndexOf("::", StringComparison.Ordinal);
						if (num <= 0)
						{
							CollapseV4Generic(jObject2, d, key2);
							continue;
						}
						string sec = key2.Substring(0, num);
						string text2 = key2.Substring(num + 2);
						foreach (KeyValuePair<string, JToken> item2 in jObject2)
						{
							if (item2.Key == "name")
							{
								string text3 = ((item2.Value is JValue jValue2) ? jValue2.ToString() : V4ObjZh(item2.Value as JObject));
								if (!string.IsNullOrEmpty(text3) && !string.Equals(text3, text2, StringComparison.Ordinal))
								{
									d.ConfigNames[text2] = text3;
									ModDictionary.PathTablePut(d.ConfigNamesByPath, sec, text2, text3);
									d.LocalExact[text2] = text3;
								}
							}
							else if (item2.Key == "desc")
							{
								if (item2.Value is JObject jObject3)
								{
									string text4 = (string?)jObject3["src"];
									string text5 = (string?)jObject3["zh"];
									if (!string.IsNullOrEmpty(text4) && !string.IsNullOrEmpty(text5) && !string.Equals(text4, text5, StringComparison.Ordinal))
									{
										d.ConfigDescriptions[text4] = text5;
										ModDictionary.PathTablePut(d.ConfigDescByPath, sec, text2, text5);
									}
								}
							}
							else if (item2.Key.StartsWith("value:", StringComparison.Ordinal))
							{
								string text6 = item2.Key.Substring(6);
								string text7 = ((item2.Value is JValue jValue3) ? jValue3.ToString() : V4ObjZh(item2.Value as JObject, text6));
								if (!string.IsNullOrEmpty(text6) && !string.IsNullOrEmpty(text7) && !string.Equals(text7, text6, StringComparison.Ordinal))
								{
									d.ConfigValues[text6] = text7;
								}
							}
							else if (item2.Value is JObject fe)
							{
								CollapseOne(fe, d, null, null, null);
							}
						}
					}
					else
					{
						CollapseV4Generic(jObject2, d, item.Key);
					}
				}
			}
		}
	}

	private static void CollapseV4Generic(JObject e, ModDictionary d, string entryKey)
	{
		if (e["fields"] is JObject jObject)
		{
			{
				foreach (KeyValuePair<string, JToken> item in jObject)
				{
					if (item.Value is JObject fe)
					{
						CollapseOne(fe, d, null, null, null);
					}
				}
				return;
			}
		}
		CollapseOne(e, d, null, null, entryKey);
	}

	private static string V4SectionZh(JObject e)
	{
		if (e == null)
		{
			return null;
		}
		if (e["name"] is JValue jValue)
		{
			return jValue.ToString();
		}
		if (e["name"] is JObject jObject)
		{
			return (string?)jObject["zh"];
		}
		return null;
	}

	private static string V4ObjZh(JObject o, string objSrc = null)
	{
		if (o != null)
		{
			return (string?)o["zh"];
		}
		return null;
	}

	private static void PutStringExact(ModDictionary d, string src, string zh)
	{
		if (src.Length < 2)
		{
			d.LocalExact[src] = zh;
		}
		else
		{
			d.GlobalExact[src] = zh;
		}
	}

	private static void CollapseStrings(JObject container, ModDictionary d)
	{
		if (container == null)
		{
			return;
		}
		HashSet<string> tokenSuffixes = null;
		foreach (KeyValuePair<string, JToken> item in container)
		{
			if (item.Value is JValue jValue)
			{
				string key = item.Key;
				string text = jValue.ToString();
				if (!string.IsNullOrEmpty(key) && !string.IsNullOrEmpty(text) && !string.Equals(key, text, StringComparison.Ordinal))
				{
					PutStringExact(d, key, text);
				}
			}
			else if (item.Value is JObject jObject)
			{
				CollapseOne(jObject, d, null, null, item.Key);
				RegisterKeyAsToken(d, item.Key, jObject, ref tokenSuffixes);
			}
		}
	}

	private static void RegisterKeyAsToken(ModDictionary d, string key, JObject e, ref HashSet<string> tokenSuffixes)
	{
		if (d == null || e == null || string.IsNullOrEmpty(key))
		{
			return;
		}
		int num = key.IndexOf('_');
		if (num < 0)
		{
			return;
		}
		foreach (char c in key)
		{
			switch (c)
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case '_':
				continue;
			}
			if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z'))
			{
				return;
			}
		}
		if (key.LastIndexOf('_') == num)
		{
			bool flag = true;
			for (int j = num + 1; j < key.Length; j++)
			{
				if (key[j] < '0' || key[j] > '9')
				{
					flag = false;
					break;
				}
			}
			if (flag)
			{
				return;
			}
		}
		string text = (string?)e["ty"];
		if (text == "binding" || text == "storage")
		{
			return;
		}
		string text2 = (string?)e["zh"];
		string text3 = (string?)e["src"];
		if (string.IsNullOrEmpty(text3))
		{
			text3 = key;
		}
		string text4 = ForwardTarget(text3);
		if ((!string.IsNullOrEmpty(text2) || text4 != null) && !string.Equals(text2, text3, StringComparison.Ordinal) && !d.DeclaredTokens.ContainsKey(key))
		{
			if (tokenSuffixes == null)
			{
				tokenSuffixes = BuildTokenSuffixes(d);
			}
			if (!tokenSuffixes.Contains(key))
			{
				d.DeclaredTokens[key] = text4 ?? text2;
			}
		}
	}

	private static string ForwardTarget(string src)
	{
		if (string.IsNullOrEmpty(src) || src.Length < 3 || src[0] != '$')
		{
			return null;
		}
		for (int i = 1; i < src.Length; i++)
		{
			char c = src[i];
			switch (c)
			{
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case '_':
				continue;
			}
			if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z'))
			{
				return null;
			}
		}
		return src;
	}

	private static HashSet<string> BuildTokenSuffixes(ModDictionary d)
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (string key in d.DeclaredTokens.Keys)
		{
			for (int i = 0; i < key.Length - 1; i++)
			{
				if (key[i] == '_')
				{
					hashSet.Add(key.Substring(i + 1));
				}
			}
		}
		return hashSet;
	}

	private static void CollapseOne(JObject fe, ModDictionary d, string objKey, string fieldName, string entryKey)
	{
		string text = (string?)fe["src"];
		if (string.IsNullOrEmpty(text) && objKey == null && !string.IsNullOrEmpty(entryKey))
		{
			text = entryKey;
		}
		string text2 = (string?)fe["zh"];
		if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2) || string.Equals(text, text2, StringComparison.Ordinal))
		{
			return;
		}
		string text3 = (string?)fe["ty"];
		if (text3 == "binding" || text3 == "storage")
		{
			return;
		}
		if (!d.FacesByText.ContainsKey(text))
		{
			string[] array = FacesOf(fe);
			if (array != null)
			{
				d.FacesByText[text] = array;
			}
		}
		if (fieldName != null && objKey != null && objKey.StartsWith("cfgsec:", StringComparison.Ordinal))
		{
			d.ConfigSections[text] = text2;
			return;
		}
		if (fieldName != null && objKey != null && objKey.StartsWith("cfg:", StringComparison.Ordinal))
		{
			string text4 = objKey.Substring(4);
			int num = text4.IndexOf("::", StringComparison.Ordinal);
			if (num > 0)
			{
				string sec = text4.Substring(0, num);
				string key = text4.Substring(num + 2);
				switch (fieldName)
				{
				case "name":
					d.ConfigNames[key] = text2;
					ModDictionary.PathTablePut(d.ConfigNamesByPath, sec, key, text2);
					d.LocalExact[text] = text2;
					return;
				case "desc":
					d.ConfigDescriptions[text] = text2;
					ModDictionary.PathTablePut(d.ConfigDescByPath, sec, key, text2);
					return;
				default:
					if (!fieldName.StartsWith("value:", StringComparison.Ordinal))
					{
						break;
					}
					goto case "value";
				case "value":
					d.ConfigValues[text] = text2;
					return;
				}
			}
		}
		PutStringExact(d, text, text2);
	}

	private static string[] FacesOf(JToken entry)
	{
		if (!(entry is JObject jObject))
		{
			return null;
		}
		List<string> list = null;
		if (jObject["faces"] is JArray jArray)
		{
			for (int i = 0; i < jArray.Count; i++)
			{
				string text = (string?)jArray[i];
				if (!string.IsNullOrEmpty(text))
				{
					if (list == null)
					{
						list = new List<string>();
					}
					if (!list.Contains(text))
					{
						list.Add(text);
					}
				}
			}
		}
		if (jObject["homes"] is JArray jArray2)
		{
			for (int j = 0; j < jArray2.Count; j++)
			{
				string text2 = (string?)jArray2[j];
				if (!string.IsNullOrEmpty(text2) && text2.StartsWith("api:", StringComparison.Ordinal))
				{
					if (list == null)
					{
						list = new List<string>();
					}
					if (!list.Contains(text2))
					{
						list.Add(text2);
					}
				}
			}
		}
		return list?.ToArray();
	}

	private static void ParseRegexArray(JArray arr, ModDictionary d, List<RegexRule> target)
	{
		int num = 0;
		foreach (JToken item in arr)
		{
			bool flag = string.Equals((string?)item["scope"], "local", StringComparison.Ordinal);
			string text = (string?)item["pattern"];
			string text2 = (string?)item["replacement"];
			bool valueOrDefault = (bool?)item["chain"] == true;
			if (string.IsNullOrEmpty(text2))
			{
				num++;
				continue;
			}
			if (string.IsNullOrEmpty(text))
			{
				string text3 = (string?)item["template"];
				if (string.IsNullOrEmpty(text3))
				{
					continue;
				}
				try
				{
					string[] array = null;
					if (item["homes"] is JArray { Count: >0 } jArray)
					{
						array = new string[jArray.Count];
						for (int i = 0; i < jArray.Count; i++)
						{
							array[i] = (string?)jArray[i];
						}
					}
					RegexRule regexRule = new RegexRule
					{
						Template = text3,
						Replacement = text2,
						Owner = d,
						Chain = valueOrDefault,
						Homes = array,
						Faces = FacesOf(item)
					};
					if (item["slotSrc"] is JArray { Count: >0 } jArray2)
					{
						List<string> list = new List<string>(jArray2.Count);
						for (int j = 0; j < jArray2.Count; j++)
						{
							string text4 = (string?)jArray2[j];
							list.Add(string.IsNullOrEmpty(text4) ? "" : text4);
						}
						regexRule.SlotSrc = list;
					}
					regexRule.CompileTemplate();
					if (regexRule.Verbatim && !regexRule.VerbatimIdentityOk())
					{
						VerbatimRejected++;
						Diagnostics.Note("模板无效", d.TargetName, "整块槽装饰签名不符（已拒）：" + text3);
						continue;
					}
					(flag ? d.LocalRegexes : target).Add(regexRule);
					if (!regexRule.SubCapable)
					{
						Diagnostics.Note("字面量不足", d.TargetName, text3);
					}
					else if (regexRule.SubSkeletonQualified)
					{
						Diagnostics.Note("窄字面量放行", d.TargetName, text3);
					}
				}
				catch (Exception ex)
				{
					Diagnostics.Note("模板无效", d.TargetName, text3 + "（" + ex.Message + "）");
				}
				continue;
			}
			try
			{
				string[] array2 = null;
				if (item["homes"] is JArray { Count: >0 } jArray3)
				{
					array2 = new string[jArray3.Count];
					for (int k = 0; k < jArray3.Count; k++)
					{
						array2[k] = (string?)jArray3[k];
					}
				}
				(flag ? d.LocalRegexes : target).Add(new RegexRule
				{
					Re = new Regex(text, RegexOptions.Compiled),
					Replacement = text2,
					Owner = d,
					Chain = valueOrDefault,
					Homes = array2,
					Faces = FacesOf(item)
				});
			}
			catch (Exception ex2)
			{
				Diagnostics.Note("正则无效", d.TargetName, text + "（" + ex2.Message + "）");
			}
		}
		if (num > 0)
		{
			Diagnostics.Note("待翻模板未填译", d.TargetName, num + " 条");
		}
	}

	private static void VerifyFingerprint(ModDictionary d)
	{
		if (string.IsNullOrEmpty(d.ExpectedMd5) || string.IsNullOrEmpty(d.TargetName) || (!string.IsNullOrEmpty(d.TargetGuid) && !d.AnyPluginLoaded()))
		{
			return;
		}
		try
		{
			string text = LocateTargetDll(d);
			if (text != null && !string.Equals(Md5Of(text), d.ExpectedMd5, StringComparison.OrdinalIgnoreCase))
			{
				d.MismatchNote = "原版 MOD 有新版（词典按 v" + d.TargetVersion + " 制作，当前 v" + CurrentFileVersion(text) + "）。已汉化的文字照常生效；建议到「导出」页点「更新导出」补齐新文案。";
			}
		}
		catch (Exception ex)
		{
			LogInfo("指纹校验跳过：" + ex.Message);
		}
	}

	private static string LocateTargetDll(ModDictionary d)
	{
		try
		{
			if (d.TargetGuids.Length != 0)
			{
				string text = null;
				for (int i = 0; i < d.TargetGuids.Length; i++)
				{
					if (text != null)
					{
						break;
					}
					if (Chainloader.PluginInfos.TryGetValue(d.TargetGuids[i], out var value) && !string.IsNullOrEmpty(value?.Location) && File.Exists(value.Location))
					{
						text = value.Location;
					}
				}
				if (text != null)
				{
					return text;
				}
			}
		}
		catch (Exception)
		{
		}
		try
		{
			string[] files = Directory.GetFiles(Path.Combine(Paths.GameRootPath, "BepInEx", "plugins"), d.TargetName + ".dll", SearchOption.AllDirectories);
			return (files.Length != 0) ? files[0] : null;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static string CurrentFileVersion(string path)
	{
		try
		{
			string text = FileVersionInfo.GetVersionInfo(path)?.FileVersion;
			return string.IsNullOrEmpty(text) ? "未知版本" : text;
		}
		catch (Exception)
		{
			return "未知版本";
		}
	}

	internal static string Md5Of(string path)
	{
		using MD5 mD = MD5.Create();
		using FileStream inputStream = File.OpenRead(path);
		byte[] array = mD.ComputeHash(inputStream);
		StringBuilder stringBuilder = new StringBuilder(32);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2"));
		}
		return stringBuilder.ToString();
	}

	internal static void RefreshActiveState()
	{
		if (SweepPending() > 0)
		{
			ClearCaches();
		}
		bool flag = false;
		PluginNameOverrides.Clear();
		foreach (ModDictionary dict in Dicts)
		{
			if (string.IsNullOrEmpty(dict.TargetGuid))
			{
				if (!dict.NoGuidWarned)
				{
					dict.NoGuidWarned = true;
					_logger?.LogWarning("[ValheimCN] 词典 " + dict.TargetName + " 未写 meta.targetGuid ⇒ 不激活（目标 MOD 身份是硬闸，缺失即拒）。");
				}
				dict.Active = false;
				continue;
			}
			bool flag2 = dict.ActiveChecked && dict.Active;
			bool flag3 = (dict.Active = dict.AnyPluginLoaded());
			dict.ActiveChecked = true;
			if (flag3)
			{
				ApplyI18n(dict);
			}
			if (flag3 && !flag2)
			{
				ConfigLocalizer.RequestFor(dict);
				VerifyFingerprint(dict);
				ClearCaches();
			}
			if (flag3 && !string.IsNullOrEmpty(dict.DisplayName))
			{
				for (int i = 0; i < dict.TargetGuids.Length; i++)
				{
					PluginNameOverrides[dict.TargetGuids[i]] = dict.DisplayName;
				}
			}
			if (!flag3)
			{
				flag = true;
				dict.MismatchNote = null;
				if (!dict.NotifiedInactive)
				{
					dict.NotifiedInactive = true;
					if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
					{
						LogInfo(Path.GetFileName(dict.FilePath) + "：未检测到插件 " + dict.TargetGuid + "，词典停用。");
					}
					if (flag2)
					{
						ClearCaches();
					}
				}
			}
			else if (dict.NotifiedInactive)
			{
				dict.NotifiedInactive = false;
				if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
				{
					LogInfo(Path.GetFileName(dict.FilePath) + "：检测到插件 " + dict.TargetGuid + "，词典已启用。");
				}
			}
		}
		_hasInactive = flag || _pendingDictFiles.Count > 0;
		try
		{
			FaceIndex.Rebuild(Dicts);
		}
		catch (Exception)
		{
			NoteSilent("LocEngine.FaceIndexRebuild");
		}
		int num = 0;
		for (int j = 0; j < Dicts.Count; j++)
		{
			if (Dicts[j].Active)
			{
				num++;
			}
		}
		bool flag4 = num != _lastActiveCount;
		_lastActiveCount = num;
		if (_startupUntil <= 0f)
		{
			_startupUntil = Time.realtimeSinceStartup + 45f;
		}
		bool flag5 = flag4 || Time.realtimeSinceStartup < _startupUntil;
		_nextActivationCheck = Time.realtimeSinceStartup + (flag5 ? 0.1f : 5f);
		ActivationStamp++;
	}

	private static void ApplyI18n(ModDictionary d)
	{
		if (d?.I18n == null || d.I18nDone || d.I18nMap.Count == 0 || d.I18nTries >= 40)
		{
			return;
		}
		d.I18nTries++;
		try
		{
			Type type = FindI18nType(d.I18n);
			if (!(type == null))
			{
				FieldInfo field = type.GetField(d.I18n.Field, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				if (field == null)
				{
					d.I18nDone = true;
					d.I18nNote = "类型 " + d.I18n.TypeName + " 里没有字段 " + d.I18n.Field + "（MOD 可能更新了）";
					_logger?.LogWarning("[ValheimCN] adapter.i18n 注入失败：" + d.I18nNote);
				}
				else if (!(field.GetValue(null) is Dictionary<string, Dictionary<string, string>> dictionary))
				{
					d.I18nDone = true;
					d.I18nNote = "字段 " + d.I18n.Field + " 不是 Dictionary<string, Dictionary<string,string>>";
					_logger?.LogWarning("[ValheimCN] adapter.i18n 注入失败：" + d.I18nNote);
				}
				else
				{
					dictionary[d.I18n.Language] = new Dictionary<string, string>(d.I18nMap, StringComparer.Ordinal);
					d.I18nDone = true;
					d.I18nNote = $"{d.I18n.Language} {d.I18nMap.Count} 条";
					LogInfo("[ValheimCN] adapter.i18n：已向 " + d.I18n.TypeName + "." + d.I18n.Field + " " + $"写入 {d.I18n.Language} 文案 {d.I18nMap.Count} 条（{Path.GetFileName(d.FilePath)}）");
				}
			}
		}
		catch (Exception ex)
		{
			if (d.I18nTries >= 40)
			{
				d.I18nNote = ex.Message;
				_logger?.LogWarning("[ValheimCN] adapter.i18n 注入异常：" + ex.Message);
			}
		}
	}

	private static Type FindI18nType(ModDictionary.I18nInject spec)
	{
		Assembly[] assemblies;
		if (!string.IsNullOrEmpty(spec.Assembly))
		{
			assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				if (string.Equals(assembly.GetName().Name, spec.Assembly, StringComparison.OrdinalIgnoreCase))
				{
					return assembly.GetType(spec.TypeName, throwOnError: false);
				}
			}
			return null;
		}
		assemblies = AppDomain.CurrentDomain.GetAssemblies();
		foreach (Assembly assembly2 in assemblies)
		{
			Type type;
			try
			{
				type = assembly2.GetType(spec.TypeName, throwOnError: false);
			}
			catch (Exception)
			{
				continue;
			}
			if (type != null)
			{
				return type;
			}
		}
		return null;
	}

	internal static void Tick()
	{
		if (_hasInactive && !(Time.realtimeSinceStartup < _nextActivationCheck))
		{
			RefreshActiveState();
		}
	}

	private static void RefreshActiveStateIfStale()
	{
		if (_hasInactive && !(Time.realtimeSinceStartup < _nextActivationCheck))
		{
			RefreshActiveState();
		}
	}

	internal static void RefreshActiveStateNow()
	{
		if (_hasInactive)
		{
			RefreshActiveState();
		}
	}

	internal static bool IsPluginLoaded(string guid)
	{
		try
		{
			return Chainloader.PluginInfos.ContainsKey(guid);
		}
		catch (Exception)
		{
			return false;
		}
	}

	internal static bool IsEnglishGame()
	{
		RefreshLanguageIfNeeded();
		return string.Equals(_cachedLang, "English", StringComparison.OrdinalIgnoreCase);
	}

	internal static string CurrentLanguage()
	{
		RefreshLanguageIfNeeded();
		return _cachedLang;
	}

	private static void RefreshLanguageIfNeeded()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (_cachedLang != null && realtimeSinceStartup < _nextLangCheck)
		{
			return;
		}
		_nextLangCheck = realtimeSinceStartup + 2f;
		try
		{
			Localization instance = Localization.instance;
			if (instance == null)
			{
				_cachedLang = "";
			}
			else
			{
				_cachedLang = instance.GetSelectedLanguage() ?? "";
			}
		}
		catch (Exception)
		{
			_cachedLang = "";
		}
	}

	internal static bool ShouldTranslate()
	{
		if (ValheimCNPlugin.Instance == null)
		{
			return false;
		}
		if (ValheimCNPlugin.CfgEnabled == null || !ValheimCNPlugin.CfgEnabled.Value)
		{
			return false;
		}
		return !IsEnglishGame();
	}

	private static string[] DebugSubstrings()
	{
		ConfigEntry<string> cfgDebugStrings = ValheimCNPlugin.CfgDebugStrings;
		string text = ((cfgDebugStrings != null) ? (cfgDebugStrings.Value ?? "") : "");
		if (text == _debugSubstringsRaw)
		{
			return _debugSubstrings;
		}
		_debugSubstringsRaw = text;
		_debugSubstrings = (from s in text.Split(new char[1] { ',' }, StringSplitOptions.RemoveEmptyEntries)
			select s.Trim() into s
			where s.Length > 0
			select s).Concat(DebugBuiltinSubstrings).ToArray();
		return _debugSubstrings;
	}

	private static bool DebugMatch(string text)
	{
		string[] array = DebugSubstrings();
		if (array.Length == 0 || string.IsNullOrEmpty(text))
		{
			return false;
		}
		if (text.Length > 4000)
		{
			return false;
		}
		string[] debugLogMarkers = DebugLogMarkers;
		foreach (string value in debugLogMarkers)
		{
			if (text.IndexOf(value, StringComparison.Ordinal) >= 0)
			{
				return false;
			}
		}
		debugLogMarkers = array;
		foreach (string value2 in debugLogMarkers)
		{
			if (text.IndexOf(value2, StringComparison.Ordinal) >= 0)
			{
				return true;
			}
		}
		return false;
	}

	private static string DebugEscape(string s)
	{
		if (s == null)
		{
			return "(null)";
		}
		StringBuilder stringBuilder = new StringBuilder(Math.Min(s.Length, 400) + 16);
		for (int i = 0; i < s.Length; i++)
		{
			if (stringBuilder.Length >= 400)
			{
				break;
			}
			char c = s[i];
			switch (c)
			{
			case '\n':
				stringBuilder.Append("\\n");
				continue;
			case '\r':
				stringBuilder.Append("\\r");
				continue;
			case '\t':
				stringBuilder.Append("\\t");
				continue;
			case '\u00a0':
				stringBuilder.Append("<nbsp>");
				continue;
			case '\u200b':
				stringBuilder.Append("<zwsp>");
				continue;
			}
			if (char.IsControl(c))
			{
				stringBuilder.Append($"\\u{(int)c:x4}");
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		if (s.Length > 400)
		{
			stringBuilder.Append($"…(+{s.Length - 400})");
		}
		return $"[{s.Length}]\"{stringBuilder}\"";
	}

	private static void CountHitSource()
	{
		switch (_lastHitSource)
		{
		case "point":
			Interlocked.Increment(ref CntPoint);
			break;
		case "attributed":
			Interlocked.Increment(ref CntAttributed);
			break;
		case "fallback":
			Interlocked.Increment(ref CntFallback);
			break;
		case "face":
			Interlocked.Increment(ref CntFace);
			break;
		default:
			Interlocked.Increment(ref CntMiss);
			break;
		}
	}

	internal static void NoteSilent(string where)
	{
		_silent.AddOrUpdate(where, 1, (string k, int v) => v + 1);
	}

	internal static string SilentSummary()
	{
		if (_silent.IsEmpty)
		{
			return "(无)";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, int> item in _silent)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(", ");
			}
			stringBuilder.Append(item.Key).Append('=').Append(item.Value);
		}
		return stringBuilder.ToString();
	}

	internal static string HitSourceSummary()
	{
		return "point=" + Interlocked.Read(ref CntPoint) + " attributed=" + Interlocked.Read(ref CntAttributed) + " face=" + Interlocked.Read(ref CntFace) + " fallback=" + Interlocked.Read(ref CntFallback) + " miss=" + Interlocked.Read(ref CntMiss);
	}

	internal static string AttributionSummary()
	{
		return "血缘(已观测不落笔)=" + Interlocked.Read(ref CntLineageObserved) + " 顶点跨词典(已观测不落笔)=" + Interlocked.Read(ref CntVertexObserved) + " 无归属兜底(已观测不落笔)=" + Interlocked.Read(ref CntFallbackObserved) + " ｜ " + FaceIndex.Summary() + " ｜ 台账 " + OwnerLedger.Summary();
	}

	internal static string TranslateViaFace(string text, Component host, string face)
	{
		string source;
		return TranslateViaFaceTracked(text, host, face, out source);
	}

	internal static string TranslateViaFaceTracked(string text, Component host, string face, out string source)
	{
		if (string.IsNullOrEmpty(text))
		{
			source = "miss";
			return text;
		}
		if (!string.IsNullOrEmpty(face))
		{
			FaceIndex.EnsureBuilt(Dicts);
			string text2 = FaceIndex.Lookup(face, text);
			if (text2 != null)
			{
				ModDictionary modDictionary = Get(text2);
				if (modDictionary != null && modDictionary.Active)
				{
					string text3 = null;
					try
					{
						text3 = modDictionary.Translate(text);
						if (string.IsNullOrEmpty(text3) || text3 == text)
						{
							text3 = modDictionary.TranslateWholeConfigMaps(text);
						}
					}
					catch (Exception)
					{
						NoteSilent("LocEngine.TranslateViaFace");
					}
					if (!string.IsNullOrEmpty(text3) && text3 != text)
					{
						_lastHitSource = "face";
						CountHitSource();
						source = "face";
						return text3;
					}
				}
			}
		}
		return TranslateTracked(text, host, out source);
	}

	internal static string Translate(string text, Component host)
	{
		long now = PerfMeter.Now;
		try
		{
			return TranslateInner(text, host);
		}
		finally
		{
			PerfMeter.AddTranslate(now, 0);
			CountHitSource();
		}
	}

	internal static string TranslateTracked(string text, Component host, out string source)
	{
		try
		{
			return TranslateInner(text, host);
		}
		finally
		{
			source = _lastHitSource;
			CountHitSource();
		}
	}

	private static string TranslateInner(string text, Component host)
	{
		HangWatchdog.Note("Translate", text);
		if (!DebugMatch(text))
		{
			return TranslateCore(text, host);
		}
		string text2 = ((host != null && host.gameObject != null) ? host.gameObject.name : "(global)");
		if (DebugLogged.Add("in|" + text + "|" + text2))
		{
			if (DebugLogged.Count > 2000)
			{
				DebugLogged.Clear();
			}
			LogInfo("[ValheimCN][调试] 进入 " + DebugEscape(text) + " @" + text2);
		}
		string text3 = TranslateCore(text, host);
		if (DebugLogged.Add("out|" + text + " => " + text3))
		{
			if (DebugLogged.Count > 2000)
			{
				DebugLogged.Clear();
			}
			LogInfo("[ValheimCN][调试] 返回 " + DebugEscape(text3) + " @" + text2);
		}
		return text3;
	}

	private static string TranslateCore(string text, Component host)
	{
		_lastHitSource = "miss";
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (text.Length > 8192)
		{
			return text;
		}
		if (!ShouldTranslate())
		{
			return text;
		}
		text = ResolveOfficialTokens(text) ?? text;
		RefreshActiveStateIfStale();
		try
		{
			string text2 = TryAttributedTier(text, host);
			if (text2 != null)
			{
				_lastHitSource = "attributed";
				return text2;
			}
		}
		catch (Exception)
		{
			NoteSilent("LocEngine.TryAttributedTier");
		}
		try
		{
			string text3 = TryUnattributedGlobalExact(text, host);
			if (text3 != null)
			{
				_lastHitSource = "fallback";
				if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
				{
					string text4 = ((host != null && host.gameObject != null) ? host.gameObject.name : "(global)");
					LogInfo("[ValheimCN] (无归属兜底) " + text4 + ": \"" + text + "\" -> \"" + text3 + "\"");
				}
				return text3;
			}
		}
		catch (Exception)
		{
			NoteSilent("LocEngine.TryUnattributedGlobalExact");
		}
		LogMissIfVerbose(text, host);
		return text;
	}

	internal static void ObserveOutlet(Component host, string face)
	{
		if (host == null)
		{
			return;
		}
		try
		{
			string item = host.GetType().FullName + "|" + face;
			lock (OutletLock)
			{
				if (OutletSeen.Count >= 64 || !OutletSeen.Add(item))
				{
					return;
				}
			}
			string text = "未知";
			try
			{
				Type type = host.GetType();
				PropertyInfo propertyInfo = type.GetProperty("richText", BindingFlags.Instance | BindingFlags.Public) ?? type.GetProperty("supportRichText", BindingFlags.Instance | BindingFlags.Public);
				if (propertyInfo != null && propertyInfo.PropertyType == typeof(bool))
				{
					text = propertyInfo.GetValue(host, null).ToString();
				}
				else
				{
					FieldInfo fieldInfo = type.GetField("m_richText", BindingFlags.Instance | BindingFlags.NonPublic) ?? type.GetField("m_supportRichText", BindingFlags.Instance | BindingFlags.NonPublic);
					if (fieldInfo != null && fieldInfo.FieldType == typeof(bool))
					{
						text = fieldInfo.GetValue(host).ToString();
					}
				}
			}
			catch (Exception)
			{
			}
			LogInfo("[ValheimCN] 出口取证：" + host.GetType().Name + "（" + face + "）富文本=" + text + "（false ⇒ 该出口把 <color=…> 当普通文本显示，非词典问题）");
		}
		catch (Exception)
		{
		}
	}

	internal static string SanitizeOutput(string s)
	{
		return SanitizeOutput(null, s);
	}

	internal static string SanitizeOutput(string original, string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		s = StripInjectedTags(original, s);
		if (s.IndexOf("</", StringComparison.Ordinal) < 0)
		{
			return s;
		}
		try
		{
			Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			List<KeyValuePair<int, int>> list = new List<KeyValuePair<int, int>>();
			List<KeyValuePair<int, string>> list2 = new List<KeyValuePair<int, string>>();
			foreach (Match item in TagRx.Matches(s))
			{
				string value = item.Value;
				bool flag = value.Length > 2 && value[1] == '/';
				int num = ((!flag) ? 1 : 2);
				int i;
				for (i = num; i < value.Length && ((value[i] >= 'a' && value[i] <= 'z') || (value[i] >= 'A' && value[i] <= 'Z')); i++)
				{
				}
				if (i != num)
				{
					string text = value.Substring(num, i - num);
					if (flag)
					{
						dictionary2[text] = ((!dictionary2.TryGetValue(text, out var value2)) ? 1 : (value2 + 1));
						list.Add(new KeyValuePair<int, int>(item.Index, item.Length));
					}
					else
					{
						dictionary[text] = ((!dictionary.TryGetValue(text, out var value3)) ? 1 : (value3 + 1));
						list2.Add(new KeyValuePair<int, string>(item.Index, item.Length + "\u0001" + text));
					}
				}
			}
			if (list.Count == 0 && list2.Count == 0)
			{
				return s;
			}
			Dictionary<string, int> dictionary3 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			bool flag2 = false;
			foreach (KeyValuePair<string, int> item2 in dictionary2)
			{
				if (!dictionary.TryGetValue(item2.Key, out var value4))
				{
					value4 = 0;
				}
				if (item2.Value > value4)
				{
					dictionary3[item2.Key] = item2.Value - value4;
					flag2 = true;
				}
			}
			Dictionary<string, int> dictionary4 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
			foreach (KeyValuePair<string, int> item3 in dictionary)
			{
				if (!dictionary2.TryGetValue(item3.Key, out var value5))
				{
					value5 = 0;
				}
				if (item3.Value > value5)
				{
					dictionary4[item3.Key] = item3.Value - value5;
					flag2 = true;
				}
			}
			if (!flag2)
			{
				return s;
			}
			if (!string.IsNullOrEmpty(original))
			{
				Dictionary<string, int> dictionary5 = CountSurplusTags(original);
				Dictionary<string, int> dictionary6 = CountSurplusOpeners(original);
				flag2 = false;
				foreach (string item4 in new List<string>(dictionary3.Keys))
				{
					if (dictionary5.TryGetValue(item4, out var value6))
					{
						dictionary3[item4] -= value6;
					}
					if (dictionary3[item4] > 0)
					{
						flag2 = true;
					}
					else
					{
						dictionary3.Remove(item4);
					}
				}
				foreach (string item5 in new List<string>(dictionary4.Keys))
				{
					if (dictionary6.TryGetValue(item5, out var value7))
					{
						dictionary4[item5] -= value7;
					}
					if (dictionary4[item5] > 0)
					{
						flag2 = true;
					}
					else
					{
						dictionary4.Remove(item5);
					}
				}
				if (!flag2)
				{
					return s;
				}
			}
			StringBuilder stringBuilder = new StringBuilder(s);
			for (int num2 = list.Count - 1; num2 >= 0; num2--)
			{
				int key = list[num2].Key;
				int value8 = list[num2].Value;
				string text2 = s.Substring(key, value8);
				int j;
				for (j = 2; j < text2.Length && ((text2[j] >= 'a' && text2[j] <= 'z') || (text2[j] >= 'A' && text2[j] <= 'Z')); j++)
				{
				}
				string key2 = text2.Substring(2, j - 2);
				if (dictionary3.TryGetValue(key2, out var value9) && value9 > 0)
				{
					dictionary3[key2] = value9 - 1;
					stringBuilder.Remove(key, value8);
				}
			}
			for (int num3 = list2.Count - 1; num3 >= 0; num3--)
			{
				int key3 = list2[num3].Key;
				string value10 = list2[num3].Value;
				int num4 = value10.IndexOf('\u0001');
				int length = int.Parse(value10.Substring(0, num4));
				string key4 = value10.Substring(num4 + 1);
				if (dictionary4.TryGetValue(key4, out var value11) && value11 > 0)
				{
					dictionary4[key4] = value11 - 1;
					stringBuilder.Remove(key3, length);
				}
			}
			return stringBuilder.ToString();
		}
		catch (Exception)
		{
			return s;
		}
	}

	private static string StripInjectedTags(string original, string s)
	{
		if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0)
		{
			return s;
		}
		if (string.IsNullOrEmpty(original))
		{
			return s;
		}
		List<KeyValuePair<int, int>> list = null;
		foreach (Match item in TagRx.Matches(s))
		{
			string value = item.Value;
			int num = ((value.Length <= 1 || value[1] != '/') ? 1 : 2);
			int i;
			for (i = num; i < value.Length && ((value[i] >= 'a' && value[i] <= 'z') || (value[i] >= 'A' && value[i] <= 'Z') || value[i] == '-'); i++)
			{
			}
			if (i != num && RichTags.Contains(value.Substring(num, i - num)) && original.IndexOf(item.Value, StringComparison.Ordinal) < 0)
			{
				if (list == null)
				{
					list = new List<KeyValuePair<int, int>>(4);
				}
				list.Add(new KeyValuePair<int, int>(item.Index, item.Length));
			}
		}
		if (list == null)
		{
			return s;
		}
		StringBuilder stringBuilder = new StringBuilder(s);
		for (int num2 = list.Count - 1; num2 >= 0; num2--)
		{
			stringBuilder.Remove(list[num2].Key, list[num2].Value);
		}
		return stringBuilder.ToString();
	}

	internal static string StripRichTags(string s)
	{
		if (string.IsNullOrEmpty(s) || s.IndexOf('<') < 0)
		{
			return s;
		}
		try
		{
			List<KeyValuePair<int, int>> list = null;
			foreach (Match item in TagRx.Matches(s))
			{
				string value = item.Value;
				int num = ((value.Length <= 1 || value[1] != '/') ? 1 : 2);
				int i;
				for (i = num; i < value.Length && ((value[i] >= 'a' && value[i] <= 'z') || (value[i] >= 'A' && value[i] <= 'Z') || value[i] == '-'); i++)
				{
				}
				if (i != num && RichTags.Contains(value.Substring(num, i - num)))
				{
					if (list == null)
					{
						list = new List<KeyValuePair<int, int>>(4);
					}
					list.Add(new KeyValuePair<int, int>(item.Index, item.Length));
				}
			}
			if (list == null)
			{
				return s;
			}
			StringBuilder stringBuilder = new StringBuilder(s);
			for (int num2 = list.Count - 1; num2 >= 0; num2--)
			{
				stringBuilder.Remove(list[num2].Key, list[num2].Value);
			}
			return stringBuilder.ToString();
		}
		catch (Exception)
		{
			return s;
		}
	}

	private static Dictionary<string, int> CountSurplusOpeners(string text)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (Match item in TagRx.Matches(text ?? ""))
		{
			string value = item.Value;
			bool flag = value.Length > 2 && value[1] == '/';
			int num = ((!flag) ? 1 : 2);
			int i;
			for (i = num; i < value.Length && ((value[i] >= 'a' && value[i] <= 'z') || (value[i] >= 'A' && value[i] <= 'Z')); i++)
			{
			}
			if (i != num)
			{
				string key = value.Substring(num, i - num);
				Dictionary<string, int> dictionary3 = (flag ? dictionary2 : dictionary);
				dictionary3[key] = ((!dictionary3.TryGetValue(key, out var value2)) ? 1 : (value2 + 1));
			}
		}
		Dictionary<string, int> dictionary4 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, int> item2 in dictionary)
		{
			if (!dictionary2.TryGetValue(item2.Key, out var value3))
			{
				value3 = 0;
			}
			if (item2.Value > value3)
			{
				dictionary4[item2.Key] = item2.Value - value3;
			}
		}
		return dictionary4;
	}

	private static Dictionary<string, int> CountSurplusTags(string text)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> dictionary2 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (Match item in TagRx.Matches(text ?? ""))
		{
			string value = item.Value;
			bool flag = value.Length > 2 && value[1] == '/';
			int num = ((!flag) ? 1 : 2);
			int i;
			for (i = num; i < value.Length && ((value[i] >= 'a' && value[i] <= 'z') || (value[i] >= 'A' && value[i] <= 'Z')); i++)
			{
			}
			if (i != num)
			{
				string key = value.Substring(num, i - num);
				Dictionary<string, int> dictionary3 = (flag ? dictionary2 : dictionary);
				dictionary3[key] = ((!dictionary3.TryGetValue(key, out var value2)) ? 1 : (value2 + 1));
			}
		}
		Dictionary<string, int> dictionary4 = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		foreach (KeyValuePair<string, int> item2 in dictionary2)
		{
			if (!dictionary.TryGetValue(item2.Key, out var value3))
			{
				value3 = 0;
			}
			if (item2.Value > value3)
			{
				dictionary4[item2.Key] = item2.Value - value3;
			}
		}
		return dictionary4;
	}

	private static string TryUnattributedGlobalExact(string text)
	{
		return TryUnattributedGlobalExact(text, null);
	}

	private static string TryUnattributedGlobalExact(string text, Component host)
	{
		bool flag = ValheimCNPlugin.CfgUnattributedFallback != null && ValheimCNPlugin.CfgUnattributedFallback.Value;
		if (flag != _unattributedOn)
		{
			_unattributedOn = flag;
			UnattributedCache.Clear();
		}
		if (text.Length < 2)
		{
			return null;
		}
		if (!flag)
		{
			try
			{
				ObserveUnattributed(text, host);
			}
			catch (Exception)
			{
				NoteSilent("LocEngine.ObserveUnattributed");
			}
			return null;
		}
		if (text.IndexOf('\n') >= 0)
		{
			string text2 = text;
			bool flag2 = false;
			string text3 = TryUnattributedOne(text);
			if (text3 != null)
			{
				text2 = text3;
				flag2 = true;
			}
			string[] array = text2.Split(new char[1] { '\n' });
			if (array.Length >= 2 && array.Length <= 64)
			{
				bool flag3 = true;
				int num = 0;
				while (flag3 && num++ < 8)
				{
					flag3 = false;
					for (int i = 2; i <= 3; i++)
					{
						if (flag3)
						{
							break;
						}
						for (int j = 0; j + i <= array.Length; j++)
						{
							if (flag3)
							{
								break;
							}
							int num2 = 0;
							for (int k = j; k < j + i; k++)
							{
								num2 += array[k].Length + 1;
							}
							if (num2 > 600)
							{
								continue;
							}
							string text4 = TryUnattributedOne(string.Join("\n", array, j, i));
							if (text4 == null)
							{
								continue;
							}
							string[] array2 = text4.Split(new char[1] { '\n' });
							if (array2.Length != i || !(array2[0] == array[j]))
							{
								string[] array3 = new string[array.Length - i + array2.Length];
								for (int l = 0; l < j; l++)
								{
									array3[l] = array[l];
								}
								for (int m = 0; m < array2.Length; m++)
								{
									array3[j + m] = array2[m];
								}
								for (int n = j + i; n < array.Length; n++)
								{
									array3[n - i + array2.Length] = array[n];
								}
								array = array3;
								flag3 = (flag2 = true);
							}
						}
					}
				}
			}
			List<string> list = new List<string>(4);
			for (int num3 = 0; num3 < array.Length; num3++)
			{
				string text5 = TryUnattributedOne(array[num3]);
				if (text5 != null)
				{
					array[num3] = text5;
					flag2 = true;
					continue;
				}
				StringCapturer.Record(array[num3], host);
				if (ModDictionary.IsExpectedTranslatableLine(array[num3]))
				{
					list.Add(array[num3]);
				}
			}
			if (flag2 && list.Count > 0)
			{
				return null;
			}
			if (!flag2)
			{
				return null;
			}
			return string.Join("\n", array);
		}
		return TryUnattributedOne(text);
	}

	private static string TryUnattributedOne(string text)
	{
		if (string.IsNullOrEmpty(text) || text.Length < 2)
		{
			return null;
		}
		if (UnattributedCache.TryGetValue(text, out var value))
		{
			if (value.Length != 0)
			{
				return value;
			}
			return null;
		}
		string text2 = TryUnattributedProbe(text);
		if (text2 == null)
		{
			text2 = TrySplitDecoratedName(text);
		}
		if (text2 == null)
		{
			text2 = TrySplitTaggedName(text);
		}
		if (text.Length <= 8192)
		{
			CachePut(UnattributedCache, text, text2 ?? string.Empty);
		}
		return text2;
	}

	private static string TrySplitTaggedName(string text)
	{
		if (string.IsNullOrEmpty(text) || text.Length < 8)
		{
			return null;
		}
		if (text.IndexOf('<') < 0 || text.IndexOf('>') < 0)
		{
			return null;
		}
		Match match = TaggedPrefixName.Match(text);
		if (match.Success)
		{
			string text2 = TryUnattributedOne(match.Groups[2].Value);
			if (text2 == null)
			{
				return null;
			}
			string text3 = TryUnattributedOne(match.Groups[4].Value);
			if (text3 == null)
			{
				return null;
			}
			return match.Groups[1].Value + text2 + match.Groups[3].Value + " " + text3;
		}
		match = TaggedSuffixName.Match(text);
		if (match.Success)
		{
			string text4 = TryUnattributedOne(match.Groups[3].Value);
			if (text4 == null)
			{
				return null;
			}
			string text5 = TryUnattributedOne(match.Groups[1].Value);
			if (text5 == null)
			{
				return null;
			}
			return text5 + " " + match.Groups[2].Value + text4 + match.Groups[4].Value;
		}
		return null;
	}

	private static string TrySplitDecoratedName(string text)
	{
		if (string.IsNullOrEmpty(text) || text.Length < 6)
		{
			return null;
		}
		Match match = DecoratedNameTag.Match(text);
		if (!match.Success)
		{
			return null;
		}
		Group obj = match.Groups[1];
		if (obj.Value.IndexOf(' ') < 0)
		{
			return null;
		}
		string value = text.Substring(0, obj.Index);
		string value2 = text.Substring(obj.Index + obj.Length);
		string[] array = obj.Value.Split(new char[1] { ' ' });
		int num = array.Length;
		if (num < 2 || num > 8)
		{
			return null;
		}
		for (int i = 0; i <= 3 && i <= num - 1; i++)
		{
			for (int j = 0; j <= 3 && i + j <= num - 1; j++)
			{
				if (i == 0 && j == 0)
				{
					continue;
				}
				string text2 = string.Join(" ", array, i, num - i - j);
				if (text2.Length < 3)
				{
					continue;
				}
				string text3 = TryUnattributedOne(text2);
				if (text3 == null)
				{
					continue;
				}
				string text4 = null;
				if (i > 0)
				{
					text4 = TryUnattributedOne(string.Join(" ", array, 0, i));
					if (text4 == null)
					{
						continue;
					}
				}
				string text5 = null;
				if (j > 0)
				{
					text5 = TryUnattributedOne(string.Join(" ", array, num - j, j));
					if (text5 == null)
					{
						continue;
					}
				}
				StringBuilder stringBuilder = new StringBuilder(text.Length + 8);
				stringBuilder.Append(value);
				if (i > 0)
				{
					stringBuilder.Append(text4);
					stringBuilder.Append(' ');
				}
				stringBuilder.Append(text3);
				if (j > 0)
				{
					stringBuilder.Append(' ');
					stringBuilder.Append(text5);
				}
				stringBuilder.Append(value2);
				return stringBuilder.ToString();
			}
		}
		return null;
	}

	private static string TryUnattributedProbe(string text)
	{
		string ownerGuid;
		return TryUnattributedProbe(text, out ownerGuid);
	}

	private static bool FallbackEnabled()
	{
		bool flag = ValheimCNPlugin.CfgUnattributedFallback != null && ValheimCNPlugin.CfgUnattributedFallback.Value;
		if (flag != _unattributedOn)
		{
			_unattributedOn = flag;
			UnattributedCache.Clear();
		}
		return flag;
	}

	internal static bool TokenBridgeEnabled()
	{
		bool flag = ValheimCNPlugin.CfgTokenBridge != null && ValheimCNPlugin.CfgTokenBridge.Value;
		if (flag != _tokenBridgeOn)
		{
			_tokenBridgeOn = flag;
			_declaredTokenMap = null;
		}
		return flag;
	}

	private static string TryUnattributedProbe(string text, out string ownerGuid)
	{
		if (!FallbackEnabled())
		{
			ownerGuid = null;
			try
			{
				ObserveUnattributed(text, null);
			}
			catch (Exception)
			{
				NoteSilent("LocEngine.ObserveUnattributed");
			}
			return null;
		}
		return ProbeUnique(text, out ownerGuid);
	}

	private static string ProbeUnique(string text, out string ownerGuid)
	{
		ownerGuid = null;
		string text2 = null;
		for (int i = 0; i < Dicts.Count; i++)
		{
			ModDictionary modDictionary = Dicts[i];
			if (!modDictionary.Active)
			{
				continue;
			}
			string text3 = modDictionary.TranslateWholeUnattributed(text);
			if (string.IsNullOrEmpty(text3) || text3 == text)
			{
				text3 = modDictionary.TranslateWholeConfigMaps(text);
			}
			if (string.IsNullOrEmpty(text3) || text3 == text)
			{
				text3 = OfficialKeyBridge.ResolveWholeString(modDictionary.TargetGuid, text);
			}
			if (string.IsNullOrEmpty(text3) || text3 == text)
			{
				continue;
			}
			if (text2 == null)
			{
				text2 = text3;
				ownerGuid = modDictionary.TargetGuid;
			}
			else
			{
				if (string.Equals(text2, text3, StringComparison.Ordinal))
				{
					continue;
				}
				if (AmbiguityLogged.Add(text))
				{
					if (AmbiguityLogged.Count > 2000)
					{
						AmbiguityLogged.Clear();
					}
					LogInfo("[ValheimCN] (无归属多义，保持英文) \"" + text + "\"：\"" + text2 + "\" vs \"" + text3 + "\"（" + Path.GetFileName(modDictionary.FilePath) + "）——删掉冗余的那条即可");
				}
				ownerGuid = null;
				return null;
			}
		}
		return text2;
	}

	private static void ObserveUnattributed(string text, Component host)
	{
		if (string.IsNullOrEmpty(text) || text.Length < 2 || text.Length > 8192)
		{
			return;
		}
		lock (ObservedGapLock)
		{
			if (ObservedGap.Contains(text))
			{
				return;
			}
			if (ObservedGap.Count >= 50000)
			{
				ObservedGap.Clear();
			}
			if (text.Length <= 1024)
			{
				ObservedGap.Add(text);
			}
		}
		string ownerGuid3;
		if (text.IndexOf('\n') >= 0)
		{
			if (ProbeUnique(text, out var ownerGuid) != null)
			{
				ReportFallbackGap(text, host, ownerGuid);
				return;
			}
			string[] array = text.Split(new char[1] { '\n' });
			for (int i = 0; i < array.Length; i++)
			{
				if (ProbeUnique(array[i], out var ownerGuid2) != null)
				{
					ReportFallbackGap(array[i], host, ownerGuid2);
				}
			}
		}
		else if (ProbeUnique(text, out ownerGuid3) != null)
		{
			ReportFallbackGap(text, host, ownerGuid3);
		}
	}

	private static void ReportFallbackGap(string text, Component host, string ownerGuid)
	{
		Interlocked.Increment(ref CntFallbackObserved);
		if (!string.IsNullOrEmpty(ownerGuid))
		{
			OwnerLedger.NoteText(ownerGuid, text);
		}
		StringCapturer.Record(text, host, "fallback-observed", ownerGuid);
	}

	internal static string ProbeUnattributedForCm(string text)
	{
		return TryUnattributedProbe(text);
	}

	private static bool HasAsciiLetter(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		foreach (char c in s)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				return true;
			}
		}
		return false;
	}

	private static void LogMissIfVerbose(string text, Component host)
	{
		if (ValheimCNPlugin.CfgVerbose == null || !ValheimCNPlugin.CfgVerbose.Value || text.Length < 3 || text.Length > 160)
		{
			return;
		}
		bool flag = false;
		foreach (char c in text)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				flag = true;
				break;
			}
		}
		if (flag && MissLogged.Add(text))
		{
			if (MissLogged.Count > 4000)
			{
				MissLogged.Clear();
			}
			string text2 = ((host != null && host.gameObject != null) ? host.gameObject.name : "(global)");
			LogInfo("[ValheimCN] (未命中) \"" + text + "\" @" + text2);
		}
	}

	private static string ResolveOfficialTokens(string text)
	{
		try
		{
			if (text.IndexOf('$') < 0)
			{
				return null;
			}
			Localization instance = Localization.instance;
			if (instance == null)
			{
				return null;
			}
			StringBuilder stringBuilder = null;
			int num = 0;
			int num2 = 0;
			while (num2 < text.Length)
			{
				int num3 = text.IndexOf('$', num2);
				if (num3 < 0)
				{
					break;
				}
				int i;
				for (i = num3 + 1; i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'); i++)
				{
				}
				if (i == num3 + 1)
				{
					num2 = num3 + 1;
					continue;
				}
				string text2 = text.Substring(num3, i - num3);
				string text3 = null;
				try
				{
					text3 = instance.Localize(text2);
				}
				catch (Exception)
				{
				}
				if (!string.IsNullOrEmpty(text3) && !string.Equals(text3, text2, StringComparison.Ordinal) && !string.Equals(text3, "[" + text2.Substring(1) + "]", StringComparison.Ordinal) && text3.IndexOf("MISSING ", StringComparison.Ordinal) < 0)
				{
					if (stringBuilder == null)
					{
						stringBuilder = new StringBuilder(text.Length + 16);
					}
					stringBuilder.Append(text, num, num3 - num);
					stringBuilder.Append(text3);
					num = i;
				}
				num2 = i;
			}
			if (stringBuilder == null)
			{
				return null;
			}
			stringBuilder.Append(text, num, text.Length - num);
			string text4 = stringBuilder.ToString();
			return string.Equals(text4, text, StringComparison.Ordinal) ? null : text4;
		}
		catch (Exception)
		{
			return null;
		}
	}

	private static Dictionary<string, string> DeclaredTokenMap()
	{
		if (_declaredTokenMap != null)
		{
			return _declaredTokenMap;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < Dicts.Count; i++)
		{
			ModDictionary modDictionary = Dicts[i];
			if (!modDictionary.Active || modDictionary.DeclaredTokens.Count == 0)
			{
				continue;
			}
			foreach (KeyValuePair<string, string> declaredToken in modDictionary.DeclaredTokens)
			{
				if (string.IsNullOrEmpty(declaredToken.Key) || string.IsNullOrEmpty(declaredToken.Value) || string.Equals(declaredToken.Value, declaredToken.Key, StringComparison.Ordinal) || hashSet.Contains(declaredToken.Key))
				{
					continue;
				}
				if (dictionary.TryGetValue(declaredToken.Key, out var value))
				{
					if (!string.Equals(value, declaredToken.Value, StringComparison.Ordinal))
					{
						hashSet.Add(declaredToken.Key);
						dictionary.Remove(declaredToken.Key);
					}
				}
				else
				{
					dictionary[declaredToken.Key] = declaredToken.Value;
				}
			}
		}
		if (dictionary.Count > 0)
		{
			_declaredTokenMap = dictionary;
		}
		return dictionary;
	}

	internal static string MaskDollarSlots(string s)
	{
		if (string.IsNullOrEmpty(s) || s.IndexOf('$') < 0)
		{
			return s;
		}
		StringBuilder stringBuilder = null;
		for (int i = 0; i + 1 < s.Length; i++)
		{
			if (s[i] == '$' && char.IsDigit(s[i + 1]))
			{
				if (stringBuilder == null)
				{
					stringBuilder = new StringBuilder(s);
				}
				stringBuilder[i] = '\ue000';
			}
		}
		if (stringBuilder != null)
		{
			return stringBuilder.ToString();
		}
		return s;
	}

	internal static string UnmaskDollarSlots(string s)
	{
		if (string.IsNullOrEmpty(s) || s.IndexOf('\ue000') < 0)
		{
			return s;
		}
		return s.Replace('\ue000', '$');
	}

	internal static string ReplaceDeclaredTokens(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		if (text.IndexOf('$') < 0)
		{
			return text;
		}
		if (!ShouldTranslate())
		{
			return text;
		}
		if (!TokenBridgeEnabled())
		{
			return text;
		}
		Dictionary<string, string> dictionary = DeclaredTokenMap();
		if (dictionary.Count == 0)
		{
			return text;
		}
		StringBuilder stringBuilder = null;
		int num = 0;
		int num2 = 0;
		while (num2 < text.Length)
		{
			int num3 = text.IndexOf('$', num2);
			if (num3 < 0)
			{
				break;
			}
			if (num3 + 1 < text.Length && char.IsDigit(text[num3 + 1]))
			{
				num2 = num3 + 1;
				continue;
			}
			int i;
			for (i = num3 + 1; i < text.Length && (char.IsLetterOrDigit(text[i]) || text[i] == '_'); i++)
			{
			}
			if (i == num3 + 1)
			{
				num2 = num3 + 1;
				continue;
			}
			string text2 = text.Substring(num3 + 1, i - num3 - 1);
			if (dictionary.TryGetValue(text2, out var value))
			{
				if (stringBuilder == null)
				{
					stringBuilder = new StringBuilder(text.Length + 16);
				}
				stringBuilder.Append(text, num, num3 - num);
				stringBuilder.Append(MaskDollarSlots(value));
				num = i;
				if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value && TokenBridgeLogged.Count < 200 && TokenBridgeLogged.Add(text2))
				{
					LogInfo("[ValheimCN] (token 桥接) $" + text2 + " -> \"" + value + "\"");
				}
			}
			num2 = i;
		}
		if (stringBuilder == null)
		{
			return text;
		}
		stringBuilder.Append(text, num, text.Length - num);
		return stringBuilder.ToString();
	}

	internal static string TranslateGlobalOnly(string text)
	{
		long now = PerfMeter.Now;
		try
		{
			return TranslateGlobalOnlyInner(text);
		}
		finally
		{
			PerfMeter.AddTranslate(now, 1);
		}
	}

	private static string TranslateGlobalOnlyInner(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		HangWatchdog.Note("GlobalOnly", text);
		if (!ShouldTranslate())
		{
			return text;
		}
		string text2 = EmittingModGuid(text, null);
		string key = text2 + "\n" + text;
		if (GuiCache.TryGetValue(key, out var value))
		{
			return value;
		}
		RefreshActiveStateIfStale();
		string text3 = text;
		bool reserved = false;
		try
		{
			string text4 = TryAttributedTier(text, null, out reserved);
			if (text4 != null)
			{
				text3 = text4;
				if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
				{
					LogInfo("[ValheimCN] (imgui:" + text2 + "): \"" + text + "\" -> \"" + text3 + "\"");
				}
			}
		}
		catch (Exception)
		{
		}
		if (text3 == text && !reserved)
		{
			try
			{
				string text5 = TryUnattributedGlobalExact(text);
				if (text5 != null)
				{
					text3 = text5;
				}
			}
			catch (Exception)
			{
			}
		}
		GuiCachePut(key, text2 ?? "", text3);
		return text3;
	}

	internal static string TranslateAttributedOnly(string text)
	{
		long now = PerfMeter.Now;
		try
		{
			return TranslateAttributedOnlyInner(text);
		}
		finally
		{
			PerfMeter.AddTranslate(now, 2);
		}
	}

	private static string TranslateAttributedOnlyInner(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		HangWatchdog.Note("AttrOnly", text);
		if (!ShouldTranslate())
		{
			return text;
		}
		string text2 = EmittingModGuid(text, null);
		string key = "A|\n" + text2 + "\n" + text;
		if (GuiCache.TryGetValue(key, out var value))
		{
			return value;
		}
		RefreshActiveStateIfStale();
		string text3 = text;
		try
		{
			string text4 = TryAttributedTier(text);
			if (text4 != null)
			{
				text3 = text4;
				if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)
				{
					LogInfo("[ValheimCN] (值作用域:" + text2 + "): \"" + text + "\" -> \"" + text3 + "\"");
				}
			}
		}
		catch (Exception)
		{
		}
		GuiCachePut(key, "A|" + text2, text3);
		return text3;
	}

	internal static string TranslateLocalizeOutput(string rawInput, string result)
	{
		HangWatchdog.Note("LocalizeOut", rawInput);
		if (string.IsNullOrEmpty(result))
		{
			return result;
		}
		bool flag = DebugMatch(rawInput) || DebugMatch(result);
		if (flag && DebugLogged.Add("lin|" + rawInput))
		{
			if (DebugLogged.Count > 2000)
			{
				DebugLogged.Clear();
			}
			LogInfo("[ValheimCN][调试][Localize] 入 " + DebugEscape(rawInput) + " 展开后 " + DebugEscape(result));
		}
		if (rawInput != null && rawInput.StartsWith("$") && !HasParamSlot(result) && LocalizeCapture.ContainsCJK(result) && !HasAsciiLetter(result))
		{
			return result;
		}
		string text = TranslateGlobalOnly(result);
		if (text == result && rawInput != null && rawInput.StartsWith("$") && LocalizeCapture.ContainsCJK(result) && HasAsciiLetter(result))
		{
			text = TranslateAsciiFragments(result);
		}
		if (flag && text != result && DebugLogged.Add("lout|" + result))
		{
			if (DebugLogged.Count > 2000)
			{
				DebugLogged.Clear();
			}
			LogInfo("[ValheimCN][调试][Localize] 出 " + DebugEscape(result) + " -> " + DebugEscape(text));
		}
		if (text == result && HasAsciiLetter(result) && (flag || (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value)) && MissLogged.Add("lout|" + result))
		{
			if (MissLogged.Count > 4000)
			{
				MissLogged.Clear();
			}
			string text2 = EmittingModGuid(result, null) ?? "(无归属)";
			LogInfo("[ValheimCN][调试][Localize] 未命中 " + DebugEscape(result) + " 归属=" + text2);
		}
		return text;
	}

	private static bool HasIdentGlue(string s)
	{
		char c = '\0';
		for (int num = 0; num < s.Length; num++)
		{
			char c2 = s[num];
			switch (c2)
			{
			case '-':
			case '0':
			case '1':
			case '2':
			case '3':
			case '4':
			case '5':
			case '6':
			case '7':
			case '8':
			case '9':
			case '_':
				return true;
			}
			if (c2 >= 'A' && c2 <= 'Z' && num > 0 && c != '_' && c != '-')
			{
				return true;
			}
			c = c2;
		}
		return false;
	}

	internal static string TranslateJoinedIdentList(string arg)
	{
		if (string.IsNullOrEmpty(arg))
		{
			return null;
		}
		if (arg.IndexOf(", ", StringComparison.Ordinal) < 0)
		{
			return null;
		}
		if (!ShouldTranslate())
		{
			return null;
		}
		if (!FallbackEnabled())
		{
			return null;
		}
		string[] array = arg.Split(new string[1] { ", " }, StringSplitOptions.None);
		if (array.Length < 2 || array.Length > 64)
		{
			return null;
		}
		bool flag = false;
		foreach (string text in array)
		{
			if (text.Length < 2 || text.Length > 64 || !IdentListPart.IsMatch(text))
			{
				return null;
			}
			if (HasIdentGlue(text))
			{
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		string text2 = null;
		for (int j = 0; j < Dicts.Count; j++)
		{
			ModDictionary modDictionary = Dicts[j];
			if (!modDictionary.Active)
			{
				continue;
			}
			string[] array2 = new string[array.Length];
			bool flag2 = true;
			for (int k = 0; k < array.Length; k++)
			{
				if ((!modDictionary.GlobalExact.TryGetValue(array[k], out var value) || string.IsNullOrEmpty(value)) && (!modDictionary.LocalExact.TryGetValue(array[k], out value) || string.IsNullOrEmpty(value)))
				{
					flag2 = false;
					break;
				}
				if (string.Equals(value, array[k], StringComparison.Ordinal))
				{
					flag2 = false;
					break;
				}
				array2[k] = value;
			}
			if (!flag2)
			{
				continue;
			}
			string text3 = string.Join(", ", array2);
			if (text2 != null)
			{
				if (!string.Equals(text2, text3, StringComparison.Ordinal))
				{
					return null;
				}
			}
			else
			{
				text2 = text3;
			}
		}
		if (text2 == null)
		{
			return null;
		}
		if (ValheimCNPlugin.CfgVerbose != null && ValheimCNPlugin.CfgVerbose.Value && IdentListLogged.Count < 200 && IdentListLogged.Add(arg))
		{
			LogInfo("[ValheimCN] (参数名单) \"" + arg + "\" -> \"" + text2 + "\"");
		}
		return text2;
	}

	private static bool IsCjkChar(char c)
	{
		if (c >= '⺀')
		{
			return c <= '鿿';
		}
		return false;
	}

	private static string TranslateAsciiFragments(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return text;
		}
		MatchCollection matchCollection = AsciiPhrase.Matches(text);
		if (matchCollection.Count == 0)
		{
			return text;
		}
		StringBuilder stringBuilder = null;
		int num = 0;
		foreach (Match item in matchCollection)
		{
			if (item.Length < 3)
			{
				continue;
			}
			int index = item.Index;
			int num2 = item.Index + item.Length;
			if ((index > 0 && IsCjkChar(text[index - 1])) || (num2 < text.Length && IsCjkChar(text[num2])))
			{
				continue;
			}
			string text2 = TranslateAsciiRegion(item.Value);
			if (text2 != null)
			{
				if (stringBuilder == null)
				{
					stringBuilder = new StringBuilder(text.Length + 16);
				}
				stringBuilder.Append(text, num, index - num);
				stringBuilder.Append(text2);
				num = num2;
			}
		}
		if (stringBuilder == null)
		{
			return text;
		}
		stringBuilder.Append(text, num, text.Length - num);
		return stringBuilder.ToString();
	}

	private static string TranslateAsciiRegion(string region)
	{
		string[] array = region.Split(new char[1] { ' ' });
		if (array.Length == 0)
		{
			return null;
		}
		string[] array2 = new string[array.Length];
		bool flag = false;
		int num = 0;
		while (num < array.Length)
		{
			int num2 = 0;
			for (int num3 = Math.Min(6, array.Length - num); num3 >= 1; num3--)
			{
				string text = ((num3 == 1) ? array[num] : string.Join(" ", array, num, num3));
				if (text.Length >= 3)
				{
					string text2 = TryUnattributedOne(text);
					if (text2 != null)
					{
						array2[num] = text2;
						num2 = num3;
						break;
					}
				}
			}
			if (num2 == 0)
			{
				if (!CountLikeTag.IsMatch(array[num]))
				{
					return null;
				}
				array2[num] = array[num];
				num++;
			}
			else
			{
				for (int i = num + 1; i < num + num2; i++)
				{
					array2[i] = null;
				}
				num += num2;
				flag = true;
			}
		}
		if (!flag)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(region.Length + 16);
		for (int j = 0; j < array.Length; j++)
		{
			if (array2[j] != null)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(' ');
				}
				stringBuilder.Append(array2[j]);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool HasParamSlot(string s)
	{
		for (int i = 0; i + 1 < s.Length; i++)
		{
			if (s[i] == '$' && s[i + 1] >= '1' && s[i + 1] <= '9')
			{
				return true;
			}
		}
		return false;
	}

	private static void CachePut(Dictionary<string, string> cache, string key, string value)
	{
		if (cache.Count >= 16384)
		{
			cache.Clear();
		}
		cache[key] = value;
	}

	private static void GuiCachePut(string key, string bucket, string value)
	{
		if (GuiCache.Count < 16384)
		{
			GuiCache[key] = value;
			return;
		}
		if (!EvictByPrefix(GuiCache, bucket + "\n"))
		{
			GuiCache.Clear();
		}
		GuiCache[key] = value;
	}

	private static bool EvictByPrefix(Dictionary<string, string> cache, string prefix)
	{
		if (string.IsNullOrEmpty(prefix))
		{
			return false;
		}
		List<string> list = null;
		foreach (string key in cache.Keys)
		{
			if (key.Length > prefix.Length && key.StartsWith(prefix, StringComparison.Ordinal))
			{
				(list ?? (list = new List<string>())).Add(key);
			}
		}
		if (list == null)
		{
			return false;
		}
		for (int i = 0; i < list.Count; i++)
		{
			cache.Remove(list[i]);
		}
		return true;
	}

	private static void CfgCachePut(string key, string value)
	{
		if (CfgCache.Count < 16384)
		{
			CfgCache[key] = value;
			return;
		}
		int num = key.IndexOf('\n');
		if (num >= 0)
		{
			num = key.IndexOf('\n', num + 1);
		}
		if (num < 0 || !EvictByPrefix(CfgCache, key.Substring(0, num)))
		{
			CfgCache.Clear();
		}
		CfgCache[key] = value;
	}

	private static void ClearCaches()
	{
		GuiCache.Clear();
		CfgCache.Clear();
		UnattributedCache.Clear();
		AnchorOwnerCache.Clear();
		TextSetTextPatch.ClearLastTextCache();
		_declaredTokenMap = null;
		FaceIndex.Clear();
		lock (ObservedGapLock)
		{
			ObservedGap.Clear();
		}
		CfgEpoch++;
	}

	internal static void DrainPending()
	{
	}

	private static string TryAttributedTier(string text)
	{
		bool reserved;
		return TryAttributedTier(text, null, out reserved);
	}

	private static string TryAttributedTier(string text, Component host)
	{
		bool reserved;
		return TryAttributedTier(text, host, out reserved);
	}

	private static string TryAttributedTier(string text, Component host, out bool reserved)
	{
		reserved = false;
		string text2 = EmittingModGuid(text, host);
		if (text2 == null)
		{
			return null;
		}
		ModDictionary modDictionary = Get(text2);
		if (modDictionary == null || !modDictionary.Active)
		{
			return null;
		}
		if (modDictionary.Reserved.Count > 0 && modDictionary.Reserved.Contains(text))
		{
			reserved = true;
			return text;
		}
		for (int i = 0; i < modDictionary.ReservedPatterns.Count; i++)
		{
			Regex regex = modDictionary.ReservedPatterns[i];
			Match match;
			try
			{
				match = regex.Match(text);
			}
			catch (Exception)
			{
				continue;
			}
			if (match.Success && match.Index == 0 && match.Length == text.Length)
			{
				reserved = true;
				return text;
			}
		}
		modDictionary.InAttributedPass = true;
		string text3;
		try
		{
			text3 = modDictionary.TranslateGlobal(text);
		}
		finally
		{
			modDictionary.InAttributedPass = false;
		}
		if (!string.IsNullOrEmpty(text3) && text3 != text)
		{
			return text3;
		}
		string text4 = modDictionary.TranslateAnchors(text);
		if (text4 != null)
		{
			return text4;
		}
		string text5 = OfficialKeyBridge.Resolve(text2, text);
		if (!string.IsNullOrEmpty(text5) && text5 != text)
		{
			return text5;
		}
		try
		{
			string text6 = VertexIndex.Lookup(text);
			if (!string.IsNullOrEmpty(text6) && text6 != text)
			{
				Interlocked.Increment(ref CntVertexObserved);
				if (vxObservedSamples < 200)
				{
					vxObservedSamples++;
					VertexObserved.Enqueue(text);
				}
			}
		}
		catch (Exception)
		{
			NoteSilent("LocEngine.VertexObserve");
		}
		return null;
	}

	private static string EmittingModGuid(string text, Component host)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		string text2 = CacheKey(text, host);
		if (text2 != null && AnchorOwnerCache.TryGetValue(text2, out var value) && value.Length > 0)
		{
			return value;
		}
		string text3 = OwnerLedger.OwnerOfText(text);
		if (text3 != null)
		{
			return Remember(text2, text, host, text3);
		}
		text3 = WalkEmittingMod();
		if (text3 != null)
		{
			return Remember(text2, text, host, text3);
		}
		if (host != null)
		{
			try
			{
				text3 = OwnerLedger.GuidOfHost(host);
				if (text3 != null)
				{
					return Remember(text2, text, host, text3);
				}
			}
			catch (Exception)
			{
				NoteSilent("LocEngine.LedgerHostLookup");
			}
		}
		if (host != null)
		{
			try
			{
				Assembly assembly = host.GetType().Assembly;
				string text4 = VertexScope.GuidOfAssembly(assembly);
				if (text4 != null && !IsProxyLibrary(assembly, text4))
				{
					Interlocked.Increment(ref CntLineageObserved);
					lock (LineageSeenLock)
					{
						if (LineageSeen.Count < 400)
						{
							LineageSeen.Add(text);
						}
					}
				}
			}
			catch (Exception)
			{
			}
		}
		return null;
	}

	private static string CacheKey(string text, Component host)
	{
		if (host == null)
		{
			return text;
		}
		int instanceID;
		try
		{
			instanceID = host.GetInstanceID();
		}
		catch (Exception)
		{
			return text;
		}
		return text + "\u0001" + instanceID;
	}

	private static string Remember(string key, string text, Component host, string guid)
	{
		if (string.IsNullOrEmpty(guid))
		{
			return guid;
		}
		if (AnchorOwnerCache.Count >= 16384)
		{
			AnchorOwnerCache.Clear();
		}
		string text2 = key ?? CacheKey(text, host);
		if (text2 != null)
		{
			AnchorOwnerCache[text2] = guid;
		}
		return guid;
	}

	internal static string WalkEmittingMod()
	{
		try
		{
			StackTrace stackTrace = new StackTrace(1, fNeedFileInfo: false);
			for (int i = 0; i < stackTrace.FrameCount; i++)
			{
				MethodBase method = stackTrace.GetFrame(i).GetMethod();
				if (method == null)
				{
					continue;
				}
				Assembly assembly = method.DeclaringType?.Assembly;
				if (!(assembly == null) && (object)assembly != typeof(LocEngine).Assembly)
				{
					string text = PluginAssemblyGuid(assembly);
					if (text != null && !IsProxyLibrary(assembly, text))
					{
						return text;
					}
				}
			}
		}
		catch (Exception)
		{
		}
		return null;
	}

	private static bool IsProxyLibrary(Assembly asm, string guid)
	{
		if (_proxyLibCache.TryGetValue(asm, out var value))
		{
			return value;
		}
		value = false;
		try
		{
			string name = asm.GetName().Name;
			for (int i = 0; i < ProxyLibraryNames.Length; i++)
			{
				if (BoundaryMatch(name, ProxyLibraryNames[i]) || BoundaryMatch(guid, ProxyLibraryNames[i]))
				{
					value = true;
					break;
				}
			}
		}
		catch (Exception)
		{
		}
		_proxyLibCache[asm] = value;
		return value;
	}

	private static bool BoundaryMatch(string name, string prefix)
	{
		if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(prefix))
		{
			return false;
		}
		if (string.Equals(name, prefix, StringComparison.OrdinalIgnoreCase))
		{
			return true;
		}
		if (name.Length > prefix.Length && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
		{
			return name[prefix.Length] == '.';
		}
		return false;
	}

	internal static string PluginAssemblyGuid(Assembly asm)
	{
		if (_pluginAsmToGuid == null || _pluginMapCount != Chainloader.PluginInfos.Count)
		{
			_pluginAsmToGuid = new Dictionary<Assembly, string>();
			try
			{
				foreach (KeyValuePair<string, PluginInfo> pluginInfo in Chainloader.PluginInfos)
				{
					if (pluginInfo.Value?.Instance != null)
					{
						Assembly assembly = pluginInfo.Value.Instance.GetType().Assembly;
						if (assembly != null && !_pluginAsmToGuid.ContainsKey(assembly))
						{
							_pluginAsmToGuid[assembly] = pluginInfo.Key;
						}
					}
				}
			}
			catch (Exception)
			{
			}
			_pluginMapCount = Chainloader.PluginInfos.Count;
		}
		if (!_pluginAsmToGuid.TryGetValue(asm, out var value))
		{
			return null;
		}
		return value;
	}

	internal static ModDictionary Get(string targetGuid)
	{
		if (string.IsNullOrEmpty(targetGuid))
		{
			return null;
		}
		if (_byGuid.TryGetValue(targetGuid, out var value))
		{
			return value;
		}
		for (int i = 0; i < Dicts.Count; i++)
		{
			if (Dicts[i].MatchesGuid(targetGuid))
			{
				IndexByGuid(Dicts[i]);
				return Dicts[i];
			}
		}
		return null;
	}

	private static string[] SplitGuids(string raw)
	{
		if (string.IsNullOrEmpty(raw))
		{
			return new string[0];
		}
		string[] array = raw.Split(new char[7] { ',', ';', '|', ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
		List<string> list = new List<string>(array.Length);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length > 0)
			{
				list.Add(text);
			}
		}
		return list.ToArray();
	}

	internal static string ConfigName(string guid, string key)
	{
		return CfgCached("N", guid, key, (ModDictionary d) => d.TranslateConfigName(key));
	}

	internal static string ConfigDescription(string guid, string desc)
	{
		return CfgCached("D", guid, desc, (ModDictionary d) => d.TranslateConfigDescription(desc));
	}

	internal static string ConfigNameAtPath(string guid, string section, string key)
	{
		if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return null;
		}
		return CfgCached("n", guid, section + "\n" + key, (ModDictionary d) => d.TranslateConfigNameAtPath(section, key));
	}

	internal static string ConfigDescriptionAtPath(string guid, string section, string key)
	{
		if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return null;
		}
		return CfgCached("d", guid, section + "\n" + key, (ModDictionary d) => d.TranslateConfigDescriptionAtPath(section, key));
	}

	internal static string ConfigSection(string guid, string section)
	{
		return CfgCached("S", guid, section, (ModDictionary d) => d.TranslateConfigSection(section) ?? OfficialKeysFor(d, section));
	}

	internal static string ConfigValue(string guid, string value)
	{
		return CfgCached("V", guid, value, (ModDictionary d) => d.TranslateConfigValue(value) ?? OfficialKeysFor(d, value));
	}

	private static string OfficialKeysFor(ModDictionary d, string s)
	{
		if (d == null || d.OfficialKeys.Count == 0 || !d.OfficialKeys.Contains(s))
		{
			return null;
		}
		return OfficialKeysBridge.BridgeKeyFor(s);
	}

	internal static string BilingualizeDescription(string guid, string cnDesc)
	{
		if (string.IsNullOrEmpty(cnDesc))
		{
			return cnDesc;
		}
		if (!ConfigUiEnabled)
		{
			return cnDesc;
		}
		string key = "B\n" + guid + "\n" + cnDesc;
		if (CfgCache.TryGetValue(key, out var value))
		{
			return value;
		}
		ModDictionary modDictionary = ActiveDict(guid);
		string text = ((modDictionary == null) ? cnDesc : modDictionary.BilingualizeValueNames(cnDesc));
		CfgCachePut(key, text);
		return text;
	}

	private static string CfgCached(string channel, string guid, string input, Func<ModDictionary, string> lookup)
	{
		if (string.IsNullOrEmpty(input))
		{
			return null;
		}
		if (!ConfigUiEnabled)
		{
			return null;
		}
		string key = channel + "\n" + guid + "\n" + input;
		if (CfgCache.TryGetValue(key, out var value))
		{
			if (value.Length != 0)
			{
				return value;
			}
			return null;
		}
		ModDictionary modDictionary = ActiveDict(guid);
		string text = ((modDictionary == null) ? null : lookup(modDictionary));
		CfgCachePut(key, text ?? "");
		return text;
	}

	private static ModDictionary ActiveDict(string guid)
	{
		if (string.IsNullOrEmpty(guid))
		{
			return null;
		}
		ModDictionary modDictionary = Get(guid);
		if (modDictionary == null || !modDictionary.Active)
		{
			return null;
		}
		return modDictionary;
	}

	internal static void Reload()
	{
		LoadAll();
		RefreshActiveState();
		ClearCaches();
	}
}
