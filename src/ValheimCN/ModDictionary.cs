using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace ValheimCN;

internal sealed class ModDictionary
{
	public sealed class I18nInject
	{
		public string Assembly;

		public string TypeName;

		public string Field;

		public string Language = "Chinese";

		public string Segment = "tips";
	}

	private sealed class MaskEntry
	{
		public string Template;

		public int[] ValueIndex;
	}

	public string FilePath;

	public string TargetGuid;

	public string[] TargetGuids = new string[0];

	public string TargetName;

	public string TargetVersion;

	public string DisplayName;

	public string ExpectedMd5;

	public long ExpectedSize;

	public readonly HashSet<string> Objects = new HashSet<string>(StringComparer.Ordinal);

	public readonly List<string> ObjectPrefixes = new List<string>();

	public readonly List<string> PanelRoots = new List<string>();

	public readonly List<string> PanelRootPrefixes = new List<string>();

	public readonly List<RegexRule> GlobalRegexes = new List<RegexRule>();

	public readonly Dictionary<string, string> GlobalExact = new Dictionary<string, string>(StringComparer.Ordinal);

	public readonly Dictionary<string, string> LocalExact = new Dictionary<string, string>(StringComparer.Ordinal);

	public readonly Dictionary<string, string[]> FacesByText = new Dictionary<string, string[]>(StringComparer.Ordinal);

	public readonly List<RegexRule> LocalRegexes = new List<RegexRule>();

	internal bool InAttributedPass;

	public readonly Dictionary<string, string> GlobalAnchors = new Dictionary<string, string>(StringComparer.Ordinal);

	private List<AnchorRule> _anchors;

	public readonly List<RegexRule> Regexes = new List<RegexRule>();

	internal const string EngineRev = "e009-20261009: 整串通道改「最具体者先赢」运行序(非 chain 模板段内按最长字面量降序、并列按字面量骨架总长降序；chain/pattern 原位不动) —— 治「通用包裹模板抢跑」：SLS 宿敌描述被锚长 9 的 `{0} {1}, {2:0.#}% chance.` 抢在锚长 78 的专用整句之前 ｜ 承 e008：键片段通道(按词边界切 token → 整串相等查表：词典 globalExact 原样/归一化 + 官方资源桥) —— 治「动态 key 塞进静态胶水句」的拼接串（SLS 地点重置面板 133 个 prefab 名条条有官方中文却留英文） ｜ 承 e007：归一骨架收紧(捕获组仅在组体无 ASCII 字母时折叠 —— 治 (in X)/(not in X)、(bone)/(blood)、{n} {m:P0} 同形误并导致的译文消失/错译串位) ｜ 承 e006：patterns 并集三档(有家/纯正则/无家模板；全库 1,693 条已译不丢) + 点直取结账兜底(ReportAfterSec/候选计数) + ToString 拒挂 ｜ 承 e004：有家模板放宽片段闸(FragCapable→MinAnchorLen / minSpan→8) + 点直取 PointDirectBridge";

	public readonly Dictionary<string, string> ConfigDescriptions = new Dictionary<string, string>(StringComparer.Ordinal);

	public readonly Dictionary<string, string> ConfigNames = new Dictionary<string, string>(StringComparer.Ordinal);

	public readonly Dictionary<string, string> ConfigSections = new Dictionary<string, string>(StringComparer.Ordinal);

	public readonly Dictionary<string, string> ConfigValues = new Dictionary<string, string>(StringComparer.Ordinal);

	internal readonly Dictionary<(string Section, string Key, string Value), string> ConfigValuesByPath = new();

	private readonly HashSet<string> _ambiguousConfigValues = new HashSet<string>(StringComparer.Ordinal);

	public readonly Dictionary<string, Dictionary<string, string>> ConfigNamesByPath = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

	public readonly Dictionary<string, Dictionary<string, string>> ConfigDescByPath = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

	private Dictionary<string, Dictionary<string, string>> _configNamePathLoose;

	private Dictionary<string, Dictionary<string, string>> _configDescPathLoose;

	public readonly HashSet<string> OfficialKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	public readonly HashSet<string> Reserved = new HashSet<string>(StringComparer.Ordinal);

	public readonly List<Regex> ReservedPatterns = new List<Regex>();

	public readonly Dictionary<string, string> DeclaredTokens = new Dictionary<string, string>(StringComparer.Ordinal);

	internal Dictionary<string, string> PrefabText;

	internal Dictionary<string, string> ItemPrefabNames;

	public I18nInject I18n;

	public readonly Dictionary<string, string> I18nMap = new Dictionary<string, string>(StringComparer.Ordinal);

	public bool I18nDone;

	public int I18nTries;

	public string I18nNote;

	public readonly List<string> LoadingTips = new List<string>();

	public readonly Dictionary<string, string> TemplateResults = new Dictionary<string, string>(StringComparer.Ordinal);

	public bool Active = true;

	public bool ActiveChecked;

	public bool NotifiedInactive;

	public string MismatchNote;

	public bool NoGuidWarned;

	private static readonly Regex ColorTag = new Regex("<color=([^>]*)>(.*?)</color>", RegexOptions.Compiled);

	private static readonly Regex LetterProbe = new Regex("[A-Za-z]", RegexOptions.Compiled);

	private const char NumSentinel = '\u0001';

	private static readonly Regex MaskKeySlot = new Regex("[-+]?(?:\\[cfg:\\w+(?::(?:pct|bonus))?\\]%?|\\{[^{}]+\\}%?|\\d+(?:\\.\\d+)?%?)", RegexOptions.Compiled);

	private static readonly Regex MaskValueSlot = new Regex("[-+]?(?:\\[cfg:\\w+(?::(?:pct|bonus))?\\]%?|\\{[^{}]+\\}%?)", RegexOptions.Compiled);

	private static readonly Regex MaskKeyWs = new Regex("[\\s\\u23ce]+", RegexOptions.Compiled);

	private const string TagNames = "color|b|i|u|s|size|sprite|material|quad|link|align|indent|line-height|mark|gradient|font|voffset|cspace|mspace|nobr|br|page|style|a";

	private static readonly Regex RichTag = new Regex("</?(?:color|b|i|u|s|size|sprite|material|quad|link|align|indent|line-height|mark|gradient|font|voffset|cspace|mspace|nobr|br|page|style|a)\\b[^>]*>", RegexOptions.Compiled);

	private static readonly Regex DecorPair = new Regex("<(color|b|i|u|s|size|sprite|material|quad|link|align|indent|line-height|mark|gradient|font|voffset|cspace|mspace|nobr|br|page|style|a)\\b[^>]*>(.*?)</\\1>", RegexOptions.Compiled);

	internal int _compositeCovered;

	internal int _compositeTotal;

	private const int CompositeCoverPct = 80;

	private static readonly Regex GapLineRichTag = new Regex("<[^<>]*>", RegexOptions.Compiled);

	private static readonly Regex GapLineBracket = new Regex("^\\[[^\\[\\]]*\\]$", RegexOptions.Compiled);

	private static readonly char[] GapWS = new char[3] { ' ', '\t', '\r' };

	private List<RegexRule> _fragRulesGlobal;

	private List<RegexRule> _fragRulesLocal;

	private int _fragRuleStamp = -1;

	private List<RegexRule> _runOrderGlobal;

	private List<RegexRule> _runOrderLocal;

	private int _runOrderStamp = -1;

	private List<KeyValuePair<string, string>> _fragKeys;

	private int _fragKeyStamp = -1;

	internal const int IdentMinLen = 4;

	private const int IdentProseMinLen = 6;

	private static readonly Regex IdentToken = new Regex("(?<![A-Za-z0-9_])([A-Za-z][A-Za-z0-9_\\-]{3,})(?![A-Za-z0-9_])", RegexOptions.Compiled);

	private Dictionary<string, string> _identExact;

	private Dictionary<string, string> _identNorm;

	private readonly Dictionary<string, Regex> _identRegex = new Dictionary<string, Regex>(StringComparer.Ordinal);

	private int _identStamp = -1;

	private const int IdentLowerWordMin = 8;

	private static readonly HashSet<string> IdentResidualOk = new HashSet<string>(new string[9] { "h", "m", "s", "km", "x", "kg", "ms", "sec", "min" }, StringComparer.OrdinalIgnoreCase);

	private static readonly Regex IdentWordProbe = new Regex("[A-Za-z]+", RegexOptions.Compiled);

	private HashSet<string> _officialKeysNorm;

	private const int ContainMinLen = 40;

	private const int ContainPrefix = 24;

	private Dictionary<string, List<KeyValuePair<string, string>>> _containIdx;

	private int _containStamp = -1;

	private static readonly bool MatchPointLegacy = string.Equals(Environment.GetEnvironmentVariable("VALHEIMCN_MATCHPOINTS"), "legacy", StringComparison.OrdinalIgnoreCase);

	private List<KeyValuePair<string, string>> _multiLineExact;

	private int _multiLineStamp = -1;

	private readonly Dictionary<string, string> _maskProbeCache = new Dictionary<string, string>(StringComparer.Ordinal);

	private int _maskProbeStamp = -1;

	private Dictionary<string, MaskEntry> _maskIndex;

	private int _maskStamp = -1;

	private Dictionary<string, string> _upperExact;

	private int _upperStamp = -1;

	private static readonly Regex ResidualPhrase = new Regex("[A-Za-z][A-Za-z0-9'\\-\\.&]*(?: [A-Za-z0-9'\\-\\.&]+)*", RegexOptions.Compiled);

	private static readonly Regex ResidualCountLike = new Regex("^[xX]?[\\d\\.,]+$", RegexOptions.Compiled);

	private const int ResidualMinLen = 3;

	private const int ResidualMaxTokens = 6;

	private static readonly Regex SyncTail = new Regex("\\s*\\[(?:Not\\s+)?Synced\\s+with\\s+Server\\]", RegexOptions.IgnoreCase);

	private Dictionary<string, string> _configSectionLoose;

	public bool HasHierarchyRoot
	{
		get
		{
			if (PanelRoots.Count <= 0)
			{
				return PanelRootPrefixes.Count > 0;
			}
			return true;
		}
	}

	public bool HasConfigText
	{
		get
		{
			if (ConfigDescriptions.Count <= 0 && ConfigNames.Count <= 0 && ConfigSections.Count <= 0)
			{
				return ConfigValues.Count > 0;
			}
			return true;
		}
	}

	private Dictionary<string, string> ConfigSectionLoose
	{
		get
		{
			if (_configSectionLoose == null)
			{
				_configSectionLoose = new Dictionary<string, string>(StringComparer.Ordinal);
				foreach (KeyValuePair<string, string> configSection in ConfigSections)
				{
					if (!string.IsNullOrEmpty(configSection.Value))
					{
						string text = NormalizeCfgKey(configSection.Key);
						if (text != null && !_configSectionLoose.ContainsKey(text))
						{
							_configSectionLoose[text] = configSection.Value;
						}
					}
				}
			}
			return _configSectionLoose;
		}
	}

	public bool MatchesGuid(string guid)
	{
		if (string.IsNullOrEmpty(guid))
		{
			return false;
		}
		for (int i = 0; i < TargetGuids.Length; i++)
		{
			if (string.Equals(TargetGuids[i], guid, StringComparison.OrdinalIgnoreCase))
			{
				return true;
			}
		}
		return false;
	}

	public bool AnyPluginLoaded()
	{
		for (int i = 0; i < TargetGuids.Length; i++)
		{
			if (LocEngine.IsPluginLoaded(TargetGuids[i]))
			{
				return true;
			}
		}
		return false;
	}

	public string FirstLoadedGuid()
	{
		for (int i = 0; i < TargetGuids.Length; i++)
		{
			if (LocEngine.IsPluginLoaded(TargetGuids[i]))
			{
				return TargetGuids[i];
			}
		}
		return null;
	}

	internal static void PathTablePut(Dictionary<string, Dictionary<string, string>> table, string sec, string key, string zh)
	{
		if (!table.TryGetValue(sec, out var value))
		{
			value = (table[sec] = new Dictionary<string, string>(StringComparer.Ordinal));
		}
		value[key] = zh;
	}

	private static Dictionary<string, Dictionary<string, string>> BuildPathLoose(Dictionary<string, Dictionary<string, string>> exact)
	{
		Dictionary<string, Dictionary<string, string>> dictionary = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, Dictionary<string, string>> item in exact)
		{
			string text = NormalizeCfgKey(item.Key);
			if (text == null)
			{
				continue;
			}
			if (!dictionary.TryGetValue(text, out var value))
			{
				value = (dictionary[text] = new Dictionary<string, string>(StringComparer.Ordinal));
			}
			foreach (KeyValuePair<string, string> item2 in item.Value)
			{
				string text2 = NormalizeCfgKey(item2.Key);
				if (text2 != null && !value.ContainsKey(text2))
				{
					value[text2] = item2.Value;
				}
			}
		}
		return dictionary;
	}

	public bool OwnsObject(Component host)
	{
		if (host == null || host.gameObject == null)
		{
			return false;
		}
		if (OwnsByName(host.gameObject.name))
		{
			return true;
		}
		if (PanelRoots.Count == 0 && PanelRootPrefixes.Count == 0)
		{
			return false;
		}
		Transform parent = host.transform.parent;
		while (parent != null)
		{
			if (OwnsRoot(parent.gameObject.name))
			{
				return true;
			}
			parent = parent.parent;
		}
		return false;
	}

	private bool OwnsByName(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (Objects.Contains(name))
		{
			return true;
		}
		for (int i = 0; i < ObjectPrefixes.Count; i++)
		{
			if (name.StartsWith(ObjectPrefixes[i], StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private bool OwnsRoot(string name)
	{
		if (string.IsNullOrEmpty(name))
		{
			return false;
		}
		if (PanelRoots.Contains(name))
		{
			return true;
		}
		for (int i = 0; i < PanelRootPrefixes.Count; i++)
		{
			if (name.StartsWith(PanelRootPrefixes[i], StringComparison.Ordinal))
			{
				return true;
			}
		}
		return false;
	}

	private string TranslateNoLetter(string text)
	{
		if (TryGlobalExact(text, out var result))
		{
			if (!string.IsNullOrEmpty(result))
			{
				return result;
			}
			return null;
		}
		if (InAttributedPass && LocalExact.TryGetValue(text, out result))
		{
			if (!string.IsNullOrEmpty(result))
			{
				return result;
			}
			return null;
		}
		return null;
	}

	public string Translate(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (!LetterProbe.IsMatch(text))
		{
			return TranslateNoLetter(text);
		}
		if (text.IndexOf('\n') >= 0)
		{
			string[] array = text.Split(new char[1] { '\n' });
			bool flag = false;
			bool flag2 = false;
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = TranslateLine(array[i]);
				if ((object)text2 != array[i])
				{
					array[i] = text2;
					flag = true;
				}
				else if (IsExpectedTranslatableLine(array[i]))
				{
					flag2 = true;
					StringCapturer.Record(array[i], null);
				}
			}
			if (flag2 & flag)
			{
				return null;
			}
			if (flag)
			{
				return string.Join("\n", array);
			}
			return TranslateFlat(text);
		}
		return TranslateRichLine(text);
	}

	private string TranslateLine(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return line;
		}
		return TranslateRichLine(line) ?? line;
	}

	private string TranslateRichLine(string line)
	{
		Match match = ColorTag.Match(line);
		if (match.Success)
		{
			Group obj = match.Groups[2];
			string text = TranslateFlat(obj.Value);
			if (text != null)
			{
				return PolishResidual(line.Substring(0, obj.Index) + text + line.Substring(obj.Index + obj.Length));
			}
		}
		string text2 = TranslateFlat(line);
		if (text2 != null)
		{
			return PolishResidual(text2);
		}
		return null;
	}

	private string TranslateFlat(string text)
	{
		TemplateResults.Clear();
		return RunRegexes(text, Regexes);
	}

	public string TranslateGlobal(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (!LetterProbe.IsMatch(text))
		{
			return TranslateNoLetter(text);
		}
		if (text.IndexOf('\n') >= 0)
		{
			if (TryGlobalExact(text, out var result))
			{
				return result;
			}
			string text2 = TranslateWholeString(text);
			if (text2 != null)
			{
				return text2;
			}
		}
		else
		{
			string text3 = TranslateGlobalFlat(text);
			if (text3 != null)
			{
				return PolishResidual(text3);
			}
			string text4 = TranslateCompositeLine(text);
			if (text4 != null)
			{
				return text4;
			}
		}
		string text5 = text;
		bool flag = false;
		for (int i = 0; i < 8; i++)
		{
			string text6 = TranslateMultiLineContainment(text5);
			if (text6 == null)
			{
				text6 = TranslateMultiLineRegex(text5);
			}
			if (text6 == null || string.Equals(text6, text5, StringComparison.Ordinal))
			{
				break;
			}
			text5 = text6;
			flag = true;
		}
		string[] array = text5.Split(new char[1] { '\n' });
		List<string> list = new List<string>(4);
		for (int j = 0; j < array.Length; j++)
		{
			string text7 = TranslateGlobalLine(array[j]);
			if (text7 != null)
			{
				array[j] = text7;
				flag = true;
				continue;
			}
			StringCapturer.Record(array[j], null);
			if (IsExpectedTranslatableLine(array[j]))
			{
				list.Add(array[j]);
			}
		}
		if (flag)
		{
			text5 = string.Join("\n", array);
		}
		for (int k = 0; k < 8; k++)
		{
			string text8 = TranslateExactContainment(text5);
			if (string.IsNullOrEmpty(text8) || string.Equals(text8, text5, StringComparison.Ordinal))
			{
				break;
			}
			text5 = text8;
			flag = true;
		}
		if (flag && list.Count > 0)
		{
			for (int l = 0; l < list.Count; l++)
			{
				if (text5.IndexOf(list[l], StringComparison.Ordinal) >= 0)
				{
					return null;
				}
			}
		}
		if (!flag)
		{
			return null;
		}
		return text5;
	}

	private string TranslateGlobalLine(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return null;
		}
		string text = TranslateGlobalFlat(line);
		if (text != null)
		{
			return text;
		}
		string text2 = PatchResidualFragments(line);
		if (!string.Equals(text2, line, StringComparison.Ordinal))
		{
			return text2;
		}
		Match match = ColorTag.Match(line);
		if (!match.Success)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(line.Length + 32);
		int num = 0;
		bool flag = true;
		do
		{
			Group obj = match.Groups[2];
			string text3 = TranslateGlobalFlat(obj.Value);
			if (text3 == null)
			{
				if (LetterProbe.IsMatch(obj.Value))
				{
					flag = false;
					break;
				}
				match = match.NextMatch();
			}
			else
			{
				stringBuilder.Append(line, num, obj.Index - num);
				stringBuilder.Append(text3);
				num = obj.Index + obj.Length;
				match = match.NextMatch();
			}
		}
		while (match.Success);
		if (!flag)
		{
			return null;
		}
		stringBuilder.Append(line, num, line.Length - num);
		string text4 = stringBuilder.ToString();
		if (string.Equals(text4, line, StringComparison.Ordinal))
		{
			return null;
		}
		string text5 = PatchResidualFragments(text4);
		if (!string.Equals(text5, text4, StringComparison.Ordinal))
		{
			return text5;
		}
		return text4;
	}

	private string TranslateGlobalFlat(string text)
	{
		if (string.IsNullOrEmpty(text) || !LetterProbe.IsMatch(text))
		{
			return null;
		}
		if (TryGlobalExact(text, out var result))
		{
			return result;
		}
		string text2 = TryMaskedExact(text);
		if (text2 != null)
		{
			return text2;
		}
		if (InAttributedPass && LocalRegexes.Count > 0)
		{
			TemplateResults.Clear();
			string text3 = RunRegexes(text, LocalRegexes);
			if (text3 != null)
			{
				return text3;
			}
		}
		string text4 = null;
		if (GlobalRegexes.Count > 0)
		{
			TemplateResults.Clear();
			text4 = RunRegexes(text, GlobalRegexes);
			if (text4 != null)
			{
				return text4;
			}
		}
		if (SplitDecoration(text, out var lead, out var tail, out var core))
		{
			if (InAttributedPass && LocalRegexes.Count > 0)
			{
				TemplateResults.Clear();
				string text5 = RunRegexes(core, LocalRegexes);
				if (text5 != null)
				{
					return lead + text5 + tail;
				}
			}
			TemplateResults.Clear();
			text4 = RunRegexes(core, GlobalRegexes);
			if (text4 != null)
			{
				return lead + text4 + tail;
			}
		}
		string text6 = TranslateTaggedSegments(text);
		if (text6 != null)
		{
			return text6;
		}
		return null;
	}

	private string TranslateTaggedSegments(string text)
	{
		if (text.IndexOf('<') < 0)
		{
			return null;
		}
		Match match = DecorPair.Match(text);
		if (!match.Success)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(text.Length + 32);
		int num = 0;
		int num2 = 0;
		do
		{
			string value = match.Groups[2].Value;
			if (value.Length > 0 && LetterProbe.IsMatch(value))
			{
				if (HasCjk(value))
				{
					return null;
				}
				if (!GlobalExact.TryGetValue(value, out var value2) && (!InAttributedPass || !LocalExact.TryGetValue(value, out value2)))
				{
					return null;
				}
				stringBuilder.Append(text, num, match.Groups[2].Index - num);
				stringBuilder.Append(value2);
				num = match.Groups[2].Index + match.Groups[2].Length;
				num2++;
			}
			match = match.NextMatch();
		}
		while (match.Success);
		if (num2 == 0)
		{
			return null;
		}
		stringBuilder.Append(text, num, text.Length - num);
		string text2 = stringBuilder.ToString();
		if (!string.Equals(text2, text, StringComparison.Ordinal))
		{
			return text2;
		}
		return null;
	}

	internal string TranslateSlot(string s)
	{
		if (string.IsNullOrEmpty(s) || s.Length < 2)
		{
			return null;
		}
		if (!LetterProbe.IsMatch(s))
		{
			return null;
		}
		if (HasCjk(s))
		{
			return null;
		}
		RegexRule.PushSlotDepth();
		try
		{
			string text = TranslateWholeString(s);
			if (text != null)
			{
				return text;
			}
			return TranslateSlotList(s);
		}
		finally
		{
			RegexRule.PopSlotDepth();
		}
	}

	private string TranslateSlotList(string s)
	{
		if (s.IndexOf(", ", StringComparison.Ordinal) < 0)
		{
			return null;
		}
		string[] array = s.Split(new string[1] { ", " }, StringSplitOptions.None);
		if (array.Length < 2)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length + 16);
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length == 0)
			{
				return null;
			}
			if (HasCjk(text))
			{
				return null;
			}
			string value = TranslateWholeString(text);
			if (string.IsNullOrEmpty(value))
			{
				return null;
			}
			if (i > 0)
			{
				stringBuilder.Append('、');
			}
			stringBuilder.Append(value);
		}
		return stringBuilder.ToString();
	}

	internal static bool HasCjk(string s)
	{
		foreach (char c in s)
		{
			if (c >= '⺀' && c <= '鿿')
			{
				return true;
			}
			if (c >= '豈' && c <= '\ufaff')
			{
				return true;
			}
			if (c >= '！' && c <= '｠')
			{
				return true;
			}
		}
		return false;
	}

	public string TranslateWholeString(string text)
	{
		if (string.IsNullOrEmpty(text) || !LetterProbe.IsMatch(text))
		{
			return null;
		}
		if (TryGlobalExact(text, out var result))
		{
			return result;
		}
		string text2 = TryMaskedExact(text);
		if (text2 != null)
		{
			return text2;
		}
		if (InAttributedPass && LocalRegexes.Count > 0)
		{
			TemplateResults.Clear();
			List<RegexRule> list = RunOrder(LocalRegexes);
			for (int i = 0; i < list.Count; i++)
			{
				RegexRule regexRule = list[i];
				if (regexRule.Chain)
				{
					continue;
				}
				if (!string.IsNullOrEmpty(regexRule.Template))
				{
					if (regexRule.ApplyTemplate(text) && TemplateResults.TryGetValue(text, out var value) && !string.IsNullOrEmpty(value) && value != text)
					{
						return value;
					}
				}
				else
				{
					if (regexRule.Re == null)
					{
						continue;
					}
					Match match = regexRule.Re.Match(text);
					if (match.Success && match.Index == 0 && match.Length == text.Length)
					{
						string text3 = regexRule.Re.Replace(text, regexRule.CleanReplacement());
						if (!string.IsNullOrEmpty(text3) && text3 != text)
						{
							return text3;
						}
					}
				}
			}
		}
		if (GlobalRegexes.Count == 0)
		{
			return null;
		}
		TemplateResults.Clear();
		List<RegexRule> list2 = RunOrder(GlobalRegexes);
		for (int j = 0; j < list2.Count; j++)
		{
			RegexRule regexRule2 = list2[j];
			if (regexRule2.Chain)
			{
				continue;
			}
			if (!string.IsNullOrEmpty(regexRule2.Template))
			{
				if (regexRule2.ApplyTemplate(text) && TemplateResults.TryGetValue(text, out var value2) && !string.IsNullOrEmpty(value2) && value2 != text)
				{
					return value2;
				}
			}
			else
			{
				if (regexRule2.Re == null)
				{
					continue;
				}
				Match match2 = regexRule2.Re.Match(text);
				if (match2.Success && match2.Index == 0 && match2.Length == text.Length)
				{
					string text4 = regexRule2.Re.Replace(text, regexRule2.CleanReplacement());
					if (!string.IsNullOrEmpty(text4) && text4 != text)
					{
						return text4;
					}
				}
			}
		}
		return null;
	}

	public string TranslateWholeUnattributed(string text)
	{
		string text2 = TranslateWholeString(text);
		if (text2 != null)
		{
			return text2;
		}
		string text3 = TranslateMultiLineContainment(text);
		if (text3 != null)
		{
			return text3;
		}
		string text4 = TranslateMultiLineRegex(text);
		if (text4 != null)
		{
			return text4;
		}
		string text5 = TranslateExactContainment(text);
		if (text5 != null)
		{
			return text5;
		}
		Match match = ColorTag.Match(text);
		if (!match.Success)
		{
			return null;
		}
		if (match.Index != 0 || match.Length != text.Length)
		{
			return null;
		}
		Group obj = match.Groups[2];
		string text6 = TranslateWholeString(obj.Value);
		if (text6 != null)
		{
			return text.Substring(0, obj.Index) + text6 + text.Substring(obj.Index + obj.Length);
		}
		string text7 = TranslateMultiLineContainment(obj.Value);
		if (text7 != null)
		{
			return text.Substring(0, obj.Index) + text7 + text.Substring(obj.Index + obj.Length);
		}
		string text8 = TranslateMultiLineRegex(obj.Value);
		if (text8 == null)
		{
			return null;
		}
		return text.Substring(0, obj.Index) + text8 + text.Substring(obj.Index + obj.Length);
	}

	public string TranslateWholeConfigMaps(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (ConfigNames.TryGetValue(text, out var value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (ConfigSections.TryGetValue(text, out value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		if (ConfigDescriptions.TryGetValue(text, out value) && !string.IsNullOrEmpty(value))
		{
			return value;
		}
		return null;
	}

	public string TranslateMultiLineContainment(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('\n') < 0)
		{
			return null;
		}
		if (InAttributedPass && LocalExact.Count > 0)
		{
			List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>(LocalExact.Count);
			foreach (KeyValuePair<string, string> item in LocalExact)
			{
				if (item.Key.Length >= 24 && item.Key.IndexOf('\n') >= 0)
				{
					list.Add(item);
				}
			}
			if (list.Count > 0)
			{
				list.Sort((KeyValuePair<string, string> a, KeyValuePair<string, string> b) => b.Key.Length.CompareTo(a.Key.Length));
				string oldValue = null;
				string text2 = null;
				bool flag = false;
				foreach (KeyValuePair<string, string> item2 in list)
				{
					if (text.Contains(item2.Key))
					{
						if (!flag)
						{
							oldValue = item2.Key;
							text2 = item2.Value;
							flag = true;
						}
						else if (!string.Equals(text2, item2.Value, StringComparison.Ordinal))
						{
							return null;
						}
					}
				}
				if (flag)
				{
					string text3 = text.Replace(oldValue, text2);
					if (text3 != text)
					{
						return text3;
					}
				}
			}
		}
		List<KeyValuePair<string, string>> list2 = MultiLineExact();
		if (list2.Count == 0)
		{
			return null;
		}
		bool flag2 = false;
		KeyValuePair<string, string> keyValuePair = default;
		for (int num = 0; num < list2.Count; num++)
		{
			if (text.Contains(list2[num].Key))
			{
				if (!flag2)
				{
					keyValuePair = list2[num];
					flag2 = true;
				}
				else if (!string.Equals(keyValuePair.Value, list2[num].Value, StringComparison.Ordinal))
				{
					return null;
				}
			}
		}
		if (!flag2)
		{
			return null;
		}
		string text4 = text.Replace(keyValuePair.Key, keyValuePair.Value);
		if (!(text4 != text))
		{
			return null;
		}
		return text4;
	}

	public string TranslateMultiLineRegex(string text)
	{
		if (string.IsNullOrEmpty(text) || text.IndexOf('\n') < 0)
		{
			return null;
		}
		if (InAttributedPass && LocalRegexes.Count > 0)
		{
			List<RegexRule> list = RunOrder(LocalRegexes);
			for (int i = 0; i < list.Count; i++)
			{
				RegexRule regexRule = list[i];
				if (!regexRule.Chain && regexRule.SubCapable && regexRule.ApplyTemplateSub(text, out var rebuilt))
				{
					return rebuilt;
				}
			}
		}
		if (GlobalRegexes.Count == 0)
		{
			return null;
		}
		List<RegexRule> list2 = RunOrder(GlobalRegexes);
		for (int j = 0; j < list2.Count; j++)
		{
			RegexRule regexRule2 = list2[j];
			if (!regexRule2.Chain && regexRule2.SubCapable && regexRule2.ApplyTemplateSub(text, out var rebuilt2))
			{
				return rebuilt2;
			}
		}
		return null;
	}

	private string PolishResidual(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		return TranslateCompositeLine(s, polish: true) ?? s;
	}

	public string TranslateCompositeLine(string text)
	{
		return TranslateCompositeLine(text, polish: false);
	}

	internal string TranslateCompositeLine(string text, bool polish)
	{
		if (!InAttributedPass)
		{
			return null;
		}
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (!polish && text.IndexOf('\n') >= 0)
		{
			return null;
		}
		if (!LetterProbe.IsMatch(text))
		{
			return null;
		}
		int num = CountAsciiLetters(text);
		if (num <= 0)
		{
			return null;
		}
		string text2 = text;
		int num2 = 0;
		int num3 = num;
		bool flag = false;
		bool flag2 = false;
		for (int i = 0; i < 8; i++)
		{
			string text3 = RunFragmentRulesOnce(text2, LocalFragmentRules(), out var spanLetters);
			if (text3 == null)
			{
				text3 = RunFragmentRulesOnce(text2, GlobalFragmentRules(), out spanLetters);
			}
			if (text3 == null)
			{
				text3 = RunFragmentKeysOnce(text2, out spanLetters);
			}
			if (text3 == null)
			{
				text3 = RunIdentKeysOnce(text2, out spanLetters);
				if (text3 != null)
				{
					flag2 = true;
				}
			}
			if (text3 == null || string.Equals(text3, text2, StringComparison.Ordinal))
			{
				break;
			}
			int num4 = CountAsciiLetters(text2);
			if (spanLetters < 12 && (num4 <= 0 || spanLetters * 100 < num4 * 60))
			{
				break;
			}
			if (polish)
			{
				int num5 = CountAsciiLetters(text3);
				if (num5 >= num3)
				{
					break;
				}
				num3 = num5;
			}
			num2 += spanLetters;
			text2 = text3;
			flag = true;
		}
		if (!flag)
		{
			return null;
		}
		if (!polish && num2 * 100 < num * 80)
		{
			return null;
		}
		if (flag2 && !ResidualClean(text2))
		{
			return null;
		}
		_compositeCovered = num2;
		_compositeTotal = num;
		return text2;
	}

	internal static int CountAsciiLetters(string s)
	{
		int num = 0;
		foreach (char c in s)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				num++;
			}
		}
		return num;
	}

	internal static bool IsExpectedTranslatableLine(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return false;
		}
		string text = line.Trim();
		if (text.Length == 0)
		{
			return false;
		}
		if (CountAsciiLetters(text) < 3)
		{
			return false;
		}
		string text2 = GapLineRichTag.Replace(text, "").Trim();
		if (CountAsciiLetters(text2) < 3)
		{
			return false;
		}
		if (GapLineBracket.IsMatch(text))
		{
			return false;
		}
		return text2.Split(GapWS, StringSplitOptions.RemoveEmptyEntries).Length >= 2;
	}

	private static string RunFragmentRulesOnce(string text, List<RegexRule> rules, out int spanLetters)
	{
		spanLetters = 0;
		if (rules == null)
		{
			return null;
		}
		for (int i = 0; i < rules.Count; i++)
		{
			if (rules[i].ApplyFragmentSub(text, out var rebuilt, out var spanLetters2))
			{
				spanLetters = spanLetters2;
				return rebuilt;
			}
		}
		return null;
	}

	private List<RegexRule> GlobalFragmentRules()
	{
		EnsureFragRules();
		return _fragRulesGlobal;
	}

	private List<RegexRule> LocalFragmentRules()
	{
		EnsureFragRules();
		return _fragRulesLocal;
	}

	private void EnsureFragRules()
	{
		int num = GlobalRegexes.Count + LocalRegexes.Count;
		if (_fragRuleStamp != num)
		{
			_fragRulesGlobal = BuildFragList(GlobalRegexes);
			_fragRulesLocal = BuildFragList(LocalRegexes);
			_fragRuleStamp = num;
		}
	}

	private static List<RegexRule> BuildFragList(List<RegexRule> src)
	{
		List<RegexRule> list = new List<RegexRule>();
		for (int i = 0; i < src.Count; i++)
		{
			RegexRule regexRule = src[i];
			if (!regexRule.Chain && regexRule.FragCapable)
			{
				list.Add(regexRule);
			}
		}
		list.Sort((RegexRule a, RegexRule b) => b.AnchorLen.CompareTo(a.AnchorLen));
		return list;
	}

	private List<RegexRule> RunOrder(List<RegexRule> src)
	{
		if (src == GlobalRegexes)
		{
			EnsureRunOrder();
			return _runOrderGlobal;
		}
		if (src == LocalRegexes)
		{
			EnsureRunOrder();
			return _runOrderLocal;
		}
		return BuildRunOrder(src);
	}

	private void EnsureRunOrder()
	{
		int num = GlobalRegexes.Count + LocalRegexes.Count;
		if (_runOrderStamp != num || _runOrderGlobal == null)
		{
			_runOrderGlobal = BuildRunOrder(GlobalRegexes);
			_runOrderLocal = BuildRunOrder(LocalRegexes);
			_runOrderStamp = num;
		}
	}

	private static bool RunOrderable(RegexRule r)
	{
		if (r != null && !r.Chain)
		{
			return !string.IsNullOrEmpty(r.Template);
		}
		return false;
	}

	private static List<RegexRule> BuildRunOrder(List<RegexRule> src)
	{
		List<RegexRule> list = new List<RegexRule>(src.Count);
		int num = 0;
		while (num < src.Count)
		{
			if (!RunOrderable(src[num]))
			{
				list.Add(src[num]);
				num++;
				continue;
			}
			int i;
			for (i = num; i < src.Count && RunOrderable(src[i]); i++)
			{
			}
			int num2 = i - num;
			int[] array = new int[num2];
			for (int j = 0; j < num2; j++)
			{
				array[j] = num + j;
			}
			Array.Sort(array, (int x, int y) =>
			{
				int num4 = src[y].AnchorLen.CompareTo(src[x].AnchorLen);
				if (num4 != 0)
				{
					return num4;
				}
				num4 = src[y].SkeletonLen.CompareTo(src[x].SkeletonLen);
				return (num4 == 0) ? x.CompareTo(y) : num4;
			});
			for (int num3 = 0; num3 < num2; num3++)
			{
				list.Add(src[array[num3]]);
			}
			num = i;
		}
		return list;
	}

	private static bool IsFragmentKey(string k)
	{
		if (k == null || k.Length < 12)
		{
			return false;
		}
		if (k.IndexOf('\n') >= 0)
		{
			return false;
		}
		char c = k[0];
		switch (c)
		{
		case ' ':
			return false;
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
			return false;
		default:
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				if (k[k.Length - 1] != ' ')
				{
					return false;
				}
				return k.IndexOf(' ') < k.Length - 1;
			}
			return k[1] == ' ';
		}
	}

	private List<KeyValuePair<string, string>> FragmentKeys()
	{
		int count = GlobalExact.Count;
		if (_fragKeys != null && _fragKeyStamp == count)
		{
			return _fragKeys;
		}
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			if (IsFragmentKey(item.Key))
			{
				list.Add(item);
			}
		}
		list.Sort((KeyValuePair<string, string> a, KeyValuePair<string, string> b) => b.Key.Length.CompareTo(a.Key.Length));
		_fragKeys = list;
		_fragKeyStamp = count;
		return list;
	}

	private string RunFragmentKeysOnce(string text, out int spanLetters)
	{
		spanLetters = 0;
		if (InAttributedPass && LocalExact.Count > 0)
		{
			string text2 = null;
			string text3 = null;
			bool flag = false;
			bool flag2 = false;
			foreach (KeyValuePair<string, string> item in LocalExact)
			{
				if (IsFragmentKey(item.Key) && text.Contains(item.Key))
				{
					if (!flag)
					{
						text2 = item.Key;
						text3 = item.Value;
						flag = true;
					}
					else if (!string.Equals(text3, item.Value, StringComparison.Ordinal))
					{
						flag2 = true;
						break;
					}
				}
			}
			if (flag && !flag2)
			{
				string text4 = text.Replace(text2, text3);
				if (text4 != text)
				{
					spanLetters = CountAsciiLetters(text2);
					return text4;
				}
			}
		}
		List<KeyValuePair<string, string>> list = FragmentKeys();
		if (list.Count == 0)
		{
			return null;
		}
		bool flag3 = false;
		string text5 = null;
		string text6 = null;
		for (int i = 0; i < list.Count; i++)
		{
			if (text.Contains(list[i].Key))
			{
				if (!flag3)
				{
					text5 = list[i].Key;
					text6 = list[i].Value;
					flag3 = true;
				}
				else if (!string.Equals(text6, list[i].Value, StringComparison.Ordinal))
				{
					return null;
				}
			}
		}
		if (!flag3)
		{
			return null;
		}
		string text7 = text.Replace(text5, text6);
		if (text7 == text)
		{
			return null;
		}
		spanLetters = CountAsciiLetters(text5);
		return text7;
	}

	private static bool IsBridgeableIdent(string k)
	{
		if (string.IsNullOrEmpty(k))
		{
			return false;
		}
		int length = k.Length;
		if (length < 4)
		{
			return false;
		}
		char c = k[0];
		if ((c < 'A' || c > 'Z') && (c < 'a' || c > 'z'))
		{
			return false;
		}
		bool flag = false;
		bool flag2 = false;
		bool flag3 = false;
		char c2 = '\0';
		for (int i = 0; i < length; i++)
		{
			char c3 = k[i];
			if ((c3 < 'A' || c3 > 'Z') && (c3 < 'a' || c3 > 'z') && (c3 < '0' || c3 > '9') && c3 != '_' && c3 != '-')
			{
				return false;
			}
			switch (c3)
			{
			case '-':
			case '_':
				flag = true;
				break;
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
				flag2 = true;
				break;
			default:
				if (c3 >= 'A' && c3 <= 'Z' && i > 0 && c2 != '_' && c2 != '-')
				{
					flag3 = true;
				}
				break;
			}
			c2 = c3;
		}
		return flag | flag2 | flag3;
	}

	private static bool IsProseName(string k)
	{
		if (string.IsNullOrEmpty(k) || k.Length < 6)
		{
			return false;
		}
		char c = k[0];
		if (c < 'A' || c > 'Z')
		{
			return false;
		}
		for (int i = 1; i < k.Length; i++)
		{
			char c2 = k[i];
			if (c2 < 'a' || c2 > 'z')
			{
				return false;
			}
		}
		return true;
	}

	private static bool IsLowerWord(string k)
	{
		if (string.IsNullOrEmpty(k) || k.Length < 8)
		{
			return false;
		}
		foreach (char c in k)
		{
			if (c < 'a' || c > 'z')
			{
				return false;
			}
		}
		return true;
	}

	private static string NormIdent(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return string.Empty;
		}
		StringBuilder stringBuilder = new StringBuilder(s.Length);
		for (int i = 0; i < s.Length; i++)
		{
			char c = s[i];
			if (c != ' ' && c != '_' && c != '-')
			{
				if (c >= 'A' && c <= 'Z')
				{
					c = (char)(c + 32);
				}
				stringBuilder.Append(c);
			}
		}
		return stringBuilder.ToString();
	}

	private static bool ResidualClean(string s)
	{
		MatchCollection matchCollection = IdentWordProbe.Matches(s);
		for (int i = 0; i < matchCollection.Count; i++)
		{
			if (!IdentResidualOk.Contains(matchCollection[i].Value))
			{
				return false;
			}
		}
		return true;
	}

	private void EnsureIdentTable()
	{
		int count = GlobalExact.Count;
		if (_identStamp == count)
		{
			return;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			if (string.IsNullOrEmpty(item.Value) || (!IsBridgeableIdent(item.Key) && !IsProseName(item.Key) && !IsLowerWord(item.Key)))
			{
				continue;
			}
			dictionary[item.Key] = item.Value;
			string text = NormIdent(item.Key);
			if (text.Length == 0)
			{
				continue;
			}
			if (dictionary2.TryGetValue(text, out var value))
			{
				if (!string.Equals(value, item.Value, StringComparison.Ordinal))
				{
					hashSet.Add(text);
				}
			}
			else
			{
				dictionary2[text] = item.Value;
			}
		}
		foreach (string item2 in hashSet)
		{
			dictionary2.Remove(item2);
		}
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
		foreach (string officialKey in OfficialKeys)
		{
			if (!string.IsNullOrEmpty(officialKey))
			{
				hashSet2.Add(officialKey);
				string text2 = NormIdent(officialKey);
				if (text2.Length > 0)
				{
					hashSet2.Add(text2);
				}
			}
		}
		_officialKeysNorm = hashSet2;
		_identExact = dictionary;
		_identNorm = dictionary2;
		_identStamp = count;
	}

	private bool TryIdentLookup(string tok, out string zh)
	{
		zh = null;
		EnsureIdentTable();
		if (_identExact != null && _identExact.TryGetValue(tok, out zh) && !string.IsNullOrEmpty(zh))
		{
			return true;
		}
		zh = null;
		string key = NormIdent(tok);
		if (_identNorm != null && _identNorm.TryGetValue(key, out zh) && !string.IsNullOrEmpty(zh))
		{
			return true;
		}
		zh = null;
		if (OfficialKeys.Count == 0)
		{
			return false;
		}
		if (_officialKeysNorm == null || !_officialKeysNorm.Contains(tok))
		{
			return false;
		}
		if (!GameResourceBridge.BridgeActive)
		{
			return false;
		}
		if (GameResourceBridge.TryBridge(tok, out var cn) && !string.IsNullOrEmpty(cn))
		{
			zh = cn;
			return true;
		}
		return false;
	}

	private Regex IdentRegexFor(string tok)
	{
		if (_identRegex.TryGetValue(tok, out var value))
		{
			return value;
		}
		if (_identRegex.Count > 4096)
		{
			_identRegex.Clear();
		}
		value = new Regex("(?<![A-Za-z0-9_])" + Regex.Escape(tok) + "(?![A-Za-z0-9_])", RegexOptions.Compiled);
		_identRegex[tok] = value;
		return value;
	}

	private string RunIdentKeysOnce(string text, out int spanLetters)
	{
		spanLetters = 0;
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		EnsureIdentTable();
		if ((_identExact == null || _identExact.Count <= 0) && !GameResourceBridge.BridgeActive)
		{
			return null;
		}
		if (!LetterProbe.IsMatch(text))
		{
			return null;
		}
		MatchCollection matchCollection = IdentToken.Matches(text);
		if (matchCollection.Count == 0)
		{
			return null;
		}
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		for (int i = 0; i < matchCollection.Count; i++)
		{
			string value = matchCollection[i].Value;
			if (value.Length != 0 && hashSet.Add(value) && TryIdentLookup(value, out var zh))
			{
				list.Add(new KeyValuePair<string, string>(value, zh));
			}
		}
		if (list.Count == 0)
		{
			return null;
		}
		list.Sort((KeyValuePair<string, string> a, KeyValuePair<string, string> b) => b.Key.Length.CompareTo(a.Key.Length));
		string text2 = text;
		int num = 0;
		for (int num2 = 0; num2 < list.Count; num2++)
		{
			string key = list[num2].Key;
			if (text2.IndexOf(key, StringComparison.Ordinal) >= 0)
			{
				Regex regex = IdentRegexFor(key);
				MatchCollection matchCollection2 = regex.Matches(text2);
				if (matchCollection2.Count != 0)
				{
					text2 = regex.Replace(text2, list[num2].Value.Replace("$", "$$"));
					num += matchCollection2.Count * CountAsciiLetters(key);
				}
			}
		}
		if (num <= 0 || string.Equals(text2, text, StringComparison.Ordinal))
		{
			return null;
		}
		spanLetters = num;
		return text2;
	}

	public string TranslateExactContainment(string text)
	{
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		if (InAttributedPass && LocalExact.Count > 0)
		{
			string text2 = null;
			string text3 = null;
			bool flag = false;
			foreach (KeyValuePair<string, string> item in LocalExact)
			{
				if (item.Key.Length >= 40 && item.Key.IndexOf('\n') < 0 && text.Contains(item.Key))
				{
					if (!flag)
					{
						text2 = item.Key;
						text3 = item.Value;
						flag = true;
					}
					else if (!string.Equals(text3, item.Value, StringComparison.Ordinal))
					{
						return null;
					}
				}
			}
			if (flag)
			{
				int num = text.IndexOf(text2, StringComparison.Ordinal);
				if (num >= 0 && (MatchPointLegacy || IsFragmentKey(text2) || !HasAsciiOutside(text, num, text2.Length)))
				{
					string text4 = text.Replace(text2, text3);
					if (text4 != text)
					{
						return text4;
					}
				}
			}
		}
		Dictionary<string, List<KeyValuePair<string, string>>> dictionary = ContainIndex();
		if (dictionary == null || dictionary.Count == 0)
		{
			return null;
		}
		int length = text.Length;
		for (int i = 0; i < length && length - i >= 40; i++)
		{
			int length2 = Math.Min(24, length - i);
			if (!dictionary.TryGetValue(text.Substring(i, length2), out var value))
			{
				continue;
			}
			string text5 = null;
			string text6 = null;
			bool flag2 = false;
			foreach (KeyValuePair<string, string> item2 in value)
			{
				string key = item2.Key;
				if (key.Length > length - i || string.CompareOrdinal(text, i, key, 0, key.Length) != 0 || (!MatchPointLegacy && !IsFragmentKey(key) && HasAsciiOutside(text, i, key.Length)))
				{
					continue;
				}
				if (text5 == null)
				{
					text5 = item2.Value;
					text6 = key;
					continue;
				}
				if (!string.Equals(text5, item2.Value, StringComparison.Ordinal))
				{
					flag2 = true;
					break;
				}
				if (key.Length > text6.Length)
				{
					text6 = key;
				}
			}
			if (flag2)
			{
				return null;
			}
			if (text5 != null)
			{
				string text7 = text.Substring(0, i) + text5 + text.Substring(i + text6.Length);
				if (!(text7 != text))
				{
					return null;
				}
				return text7;
			}
		}
		return null;
	}

	private static bool HasAsciiOutside(string text, int idx, int len)
	{
		int num = idx + len;
		for (int i = 0; i < text.Length; i++)
		{
			if (i >= idx && i < num)
			{
				i = num - 1;
				continue;
			}
			char c = text[i];
			if ((c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z'))
			{
				return true;
			}
		}
		return false;
	}

	private Dictionary<string, List<KeyValuePair<string, string>>> ContainIndex()
	{
		if (_containIdx != null && _containStamp == GlobalExact.Count)
		{
			return _containIdx;
		}
		Dictionary<string, List<KeyValuePair<string, string>>> dictionary = new Dictionary<string, List<KeyValuePair<string, string>>>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			string key = item.Key;
			if (key != null && key.Length >= 40 && key.IndexOf('\n') < 0)
			{
				string key2 = key.Substring(0, Math.Min(24, key.Length));
				if (!dictionary.TryGetValue(key2, out var value))
				{
					value = (dictionary[key2] = new List<KeyValuePair<string, string>>());
				}
				value.Add(item);
			}
		}
		_containIdx = dictionary;
		_containStamp = GlobalExact.Count;
		return dictionary;
	}

	private List<KeyValuePair<string, string>> MultiLineExact()
	{
		if (_multiLineExact != null && _multiLineStamp == GlobalExact.Count)
		{
			return _multiLineExact;
		}
		List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			if (item.Key.Length >= 24 && item.Key.IndexOf('\n') >= 0)
			{
				list.Add(item);
			}
		}
		list.Sort((KeyValuePair<string, string> a, KeyValuePair<string, string> b) => b.Key.Length.CompareTo(a.Key.Length));
		_multiLineExact = list;
		_multiLineStamp = GlobalExact.Count;
		return list;
	}

	private bool TryGlobalExact(string text, out string result)
	{
		result = null;
		if (GlobalExact.TryGetValue(text, out result))
		{
			return true;
		}
		if (InAttributedPass && LocalExact.TryGetValue(text, out result))
		{
			return true;
		}
		if (IsAllUpper(text) && UpperExact().TryGetValue(text, out result))
		{
			return true;
		}
		if (TryComposeTagged(text, out result))
		{
			return true;
		}
		if (!SplitDecoration(text, out var lead, out var tail, out var core))
		{
			return false;
		}
		if (GlobalExact.TryGetValue(core, out result))
		{
			result = lead + result + tail;
			return true;
		}
		if (InAttributedPass && LocalExact.TryGetValue(core, out result))
		{
			result = lead + result + tail;
			return true;
		}
		if (IsAllUpper(core) && UpperExact().TryGetValue(core, out result))
		{
			result = lead + result + tail;
			return true;
		}
		if (TryComposeTagged(core, out result))
		{
			result = lead + result + tail;
			return true;
		}
		if (text.IndexOf('<') >= 0)
		{
			string text2 = RichTag.Replace(text, "").Trim();
			if (text2.Length > 0 && !string.Equals(text2, text, StringComparison.Ordinal))
			{
				if (GlobalExact.TryGetValue(text2, out result))
				{
					return true;
				}
				if (InAttributedPass && LocalExact.TryGetValue(text2, out result))
				{
					return true;
				}
			}
		}
		return false;
	}

	private string TryMaskedExact(string text)
	{
		Dictionary<string, MaskEntry> dictionary = MaskIndex();
		if (dictionary.Count == 0)
		{
			return null;
		}
		if (_maskProbeStamp != GlobalExact.Count)
		{
			_maskProbeCache.Clear();
			_maskProbeStamp = GlobalExact.Count;
		}
		if (_maskProbeCache.TryGetValue(text, out var value))
		{
			if (value.Length != 0)
			{
				return value;
			}
			return null;
		}
		List<string> list = new List<string>(4);
		string key = MaskKey(RichTag.Replace(text, ""), list, null);
		if (!dictionary.TryGetValue(key, out var value2))
		{
			MaskCachePut(text, "");
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(value2.Template.Length + 16);
		int i = 0;
		int num = 0;
		for (; i < value2.Template.Length; i++)
		{
			char c = value2.Template[i];
			if (c != '\u0001')
			{
				stringBuilder.Append(c);
				continue;
			}
			if (num >= value2.ValueIndex.Length)
			{
				return null;
			}
			int num2 = value2.ValueIndex[num++];
			if (num2 >= list.Count)
			{
				return null;
			}
			stringBuilder.Append(list[num2]);
		}
		string text2 = stringBuilder.ToString();
		if (string.Equals(text2, text, StringComparison.Ordinal))
		{
			text2 = null;
		}
		MaskCachePut(text, text2 ?? "");
		return text2;
	}

	private void MaskCachePut(string key, string value)
	{
		if (_maskProbeCache.Count >= 4096)
		{
			_maskProbeCache.Clear();
		}
		_maskProbeCache[key] = value;
	}

	private static string MaskKey(string s, List<string> tokens, List<int> valueIdx)
	{
		int slot = 0;
		string input = MaskKeySlot.Replace(s, (Match m) =>
		{
			if (tokens != null)
			{
				tokens.Add(m.Value);
			}
			if (valueIdx != null && MaskValueSlot.IsMatch(m.Value))
			{
				valueIdx.Add(slot);
			}
			slot++;
			return '\u0001'.ToString();
		});
		return MaskKeyWs.Replace(input, "");
	}

	private static string MaskTemplate(string zh)
	{
		return MaskValueSlot.Replace(zh, '\u0001'.ToString());
	}

	private Dictionary<string, MaskEntry> MaskIndex()
	{
		if (_maskIndex != null && _maskStamp == GlobalExact.Count)
		{
			return _maskIndex;
		}
		Dictionary<string, Dictionary<string, MaskEntry>> dictionary = new Dictionary<string, Dictionary<string, MaskEntry>>(StringComparer.Ordinal);
		Dictionary<string, Dictionary<string, int>> dictionary2 = new Dictionary<string, Dictionary<string, int>>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			string value = item.Value;
			if (string.IsNullOrEmpty(value))
			{
				continue;
			}
			List<int> list = new List<int>(2);
			string text = MaskKey(RichTag.Replace(item.Key, ""), null, list);
			if (text.Length < 6 || !LetterProbe.IsMatch(text))
			{
				continue;
			}
			string text2 = MaskTemplate(value);
			if (CountSentinel(text2) == list.Count)
			{
				string key = string.Join(",", list);
				if (!dictionary.TryGetValue(text, out var value2))
				{
					value2 = (dictionary[text] = new Dictionary<string, MaskEntry>(StringComparer.Ordinal));
					dictionary2[text] = new Dictionary<string, int>(StringComparer.Ordinal);
				}
				if (!value2.ContainsKey(key))
				{
					value2[key] = new MaskEntry
					{
						Template = text2,
						ValueIndex = list.ToArray()
					};
					dictionary2[text][key] = 0;
				}
				dictionary2[text][key]++;
			}
		}
		Dictionary<string, MaskEntry> dictionary4 = new Dictionary<string, MaskEntry>(dictionary.Count, StringComparer.Ordinal);
		foreach (KeyValuePair<string, Dictionary<string, MaskEntry>> item2 in dictionary)
		{
			string text3 = null;
			MaskEntry maskEntry = null;
			int num = -1;
			foreach (KeyValuePair<string, MaskEntry> item3 in item2.Value)
			{
				int num2 = dictionary2[item2.Key][item3.Key];
				if (text3 == null || ((item3.Value.ValueIndex.Length != maskEntry.ValueIndex.Length) ? (item3.Value.ValueIndex.Length > maskEntry.ValueIndex.Length) : ((num2 != num) ? (num2 > num) : ((!(maskEntry.Template == item3.Value.Template)) ? (string.CompareOrdinal(item3.Value.Template, maskEntry.Template) < 0) : (string.CompareOrdinal(item3.Key, text3) < 0)))))
				{
					text3 = item3.Key;
					maskEntry = item3.Value;
					num = num2;
				}
			}
			dictionary4[item2.Key] = maskEntry;
		}
		_maskIndex = dictionary4;
		_maskStamp = GlobalExact.Count;
		return dictionary4;
	}

	private static int CountSentinel(string s)
	{
		int num = 0;
		for (int i = 0; i < s.Length; i++)
		{
			if (s[i] == '\u0001')
			{
				num++;
			}
		}
		return num;
	}

	private bool TryComposeTagged(string text, out string result)
	{
		result = null;
		if (string.IsNullOrEmpty(text) || text.Length < 4)
		{
			return false;
		}
		if (text[text.Length - 1] != ']')
		{
			return false;
		}
		int num = text.LastIndexOf(" [", StringComparison.Ordinal);
		if (num <= 0 || num + 2 >= text.Length)
		{
			return false;
		}
		string key = text.Substring(0, num);
		string key2 = text.Substring(num + 1);
		if (!GlobalExact.TryGetValue(key, out var value))
		{
			return false;
		}
		if (!GlobalExact.TryGetValue(key2, out var value2))
		{
			return false;
		}
		result = value + " " + value2;
		return true;
	}

	private Dictionary<string, string> UpperExact()
	{
		if (_upperExact != null && _upperStamp == GlobalExact.Count)
		{
			return _upperExact;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		foreach (KeyValuePair<string, string> item in GlobalExact)
		{
			string text = item.Key.ToUpperInvariant();
			if (string.Equals(text, item.Key, StringComparison.Ordinal))
			{
				continue;
			}
			if (dictionary.TryGetValue(text, out var value))
			{
				if (!string.Equals(value, item.Value, StringComparison.Ordinal))
				{
					hashSet.Add(text);
				}
			}
			else
			{
				dictionary[text] = item.Value;
			}
		}
		foreach (string item2 in hashSet)
		{
			dictionary.Remove(item2);
		}
		_upperExact = dictionary;
		_upperStamp = GlobalExact.Count;
		return dictionary;
	}

	private static bool IsAllUpper(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return false;
		}
		bool result = false;
		foreach (char c in s)
		{
			if (c >= 'a' && c <= 'z')
			{
				return false;
			}
			if (char.IsLetter(c))
			{
				result = true;
			}
		}
		return result;
	}

	private static bool SplitDecoration(string text, out string lead, out string tail, out string core)
	{
		lead = null;
		tail = null;
		core = null;
		int i = 0;
		int num;
		for (num = text.Length; i < num && char.IsWhiteSpace(text[i]); i++)
		{
		}
		while (num > i && char.IsWhiteSpace(text[num - 1]))
		{
			num--;
		}
		while (i < num && text[i] == '<')
		{
			int num2 = text.IndexOf('>', i + 1);
			if (num2 < 0 || num2 - i > 64)
			{
				break;
			}
			int j;
			for (j = num2 + 1; j < num && char.IsWhiteSpace(text[j]); j++)
			{
			}
			if (j >= num)
			{
				break;
			}
			i = j;
		}
		while (num > i && text[num - 1] == '>')
		{
			int num3 = text.LastIndexOf('<', num - 1);
			if (num3 < i || num - num3 > 64 || num - num3 < 3 || text[num3 + 1] != '/')
			{
				break;
			}
			int num4 = num3;
			while (num4 > i && char.IsWhiteSpace(text[num4 - 1]))
			{
				num4--;
			}
			if (num4 <= i)
			{
				break;
			}
			num = num4;
		}
		if (i + 1 < num && !char.IsLetterOrDigit(text[i]) && !char.IsWhiteSpace(text[i]))
		{
			int k;
			for (k = i + 1; k < num && char.IsWhiteSpace(text[k]); k++)
			{
			}
			if (k < num && k > i + 1)
			{
				i = k;
			}
		}
		if (i == 0 && num == text.Length)
		{
			return false;
		}
		core = text.Substring(i, num - i);
		if (core.Length == 0)
		{
			return false;
		}
		lead = text.Substring(0, i);
		tail = text.Substring(num);
		return true;
	}

	public bool WouldTranslate(string text)
	{
		return Translate(text) != null;
	}

	private string RunRegexes(string text, List<RegexRule> rules)
	{
		if (rules == null || rules.Count == 0)
		{
			return null;
		}
		rules = RunOrder(rules);
		string text2 = text;
		bool flag = false;
		for (int i = 0; i < rules.Count; i++)
		{
			RegexRule regexRule = rules[i];
			string value2;
			if (string.IsNullOrEmpty(regexRule.Template))
			{
				if (regexRule.Re == null)
				{
					continue;
				}
				if (regexRule.Chain)
				{
					if (regexRule.Re.IsMatch(text2))
					{
						text2 = regexRule.Re.Replace(text2, regexRule.CleanReplacement());
						flag = true;
					}
				}
				else if (regexRule.Re.IsMatch(text2))
				{
					return PatchResidualFragments(regexRule.Re.Replace(text2, regexRule.CleanReplacement()));
				}
			}
			else if (regexRule.Chain)
			{
				if (regexRule.ApplyTemplate(text2) && TemplateResults.TryGetValue(text2, out var value))
				{
					text2 = value;
					flag = true;
				}
			}
			else if (regexRule.ApplyTemplate(text2) && TemplateResults.TryGetValue(text2, out value2))
			{
				return PatchResidualFragments(value2);
			}
		}
		if (!flag)
		{
			return null;
		}
		return PatchResidualFragments(text2);
	}

	private static bool IsResidualCjk(char c)
	{
		if (c >= '⺀')
		{
			return c <= '鿿';
		}
		return false;
	}

	private string PatchResidualFragments(string text)
	{
		if (string.IsNullOrEmpty(text) || (text.IndexOf(' ') < 0 && text.Length < 3))
		{
			return text;
		}
		MatchCollection matchCollection = ResidualPhrase.Matches(text);
		if (matchCollection.Count == 0)
		{
			return text;
		}
		StringBuilder stringBuilder = null;
		int num = 0;
		Match tag = LocEngine.FirstRichTextTag(text);
		foreach (Match item in matchCollection)
		{
			if (item.Length < 3 || LocEngine.OverlapsRichTextTag(ref tag, item))
			{
				continue;
			}
			string text2 = PatchResidualRegion(item.Value);
			if (text2 != null)
			{
				if (stringBuilder == null)
				{
					stringBuilder = new StringBuilder(text.Length + 16);
				}
				stringBuilder.Append(text, num, item.Index - num);
				stringBuilder.Append(text2);
				num = item.Index + item.Length;
			}
		}
		if (stringBuilder == null)
		{
			return text;
		}
		stringBuilder.Append(text, num, text.Length - num);
		return stringBuilder.ToString();
	}

	private string PatchResidualRegion(string region)
	{
		string[] array = region.Split(new char[1] { ' ' });
		int num = array.Length;
		string[] array2 = new string[num];
		bool flag = false;
		int num2 = 0;
		while (num2 < num)
		{
			int num3 = 0;
			for (int num4 = Math.Min(6, num - num2); num4 >= 1; num4--)
			{
				string text = ((num4 == 1) ? array[num2] : string.Join(" ", array, num2, num4));
				if (text.Length >= 3)
				{
					string text2 = LookupResidual(text);
					if (text2 != null)
					{
						array2[num2] = text2;
						for (int i = 1; i < num4; i++)
						{
							array2[num2 + i] = null;
						}
						flag = true;
						num3 = num4;
						break;
					}
				}
			}
			if (num3 == 0)
			{
				if (!ResidualCountLike.IsMatch(array[num2]))
				{
					return null;
				}
				array2[num2] = array[num2];
				num2++;
			}
			else
			{
				num2 += num3;
			}
		}
		if (!flag)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder(region.Length + 8);
		bool flag2 = false;
		for (int j = 0; j < num; j++)
		{
			if (array2[j] != null)
			{
				if (flag2)
				{
					stringBuilder.Append(' ');
				}
				stringBuilder.Append(array2[j]);
				flag2 = true;
			}
		}
		return stringBuilder.ToString();
	}

	private string LookupResidual(string cand)
	{
		if (GlobalExact.TryGetValue(cand, out var value) && !string.IsNullOrEmpty(value) && !string.Equals(value, cand, StringComparison.Ordinal))
		{
			return value;
		}
		if (LocalExact.TryGetValue(cand, out value) && !string.IsNullOrEmpty(value) && !string.Equals(value, cand, StringComparison.Ordinal))
		{
			return value;
		}
		if (IsAllUpper(cand) && UpperExact().TryGetValue(cand, out value) && !string.IsNullOrEmpty(value) && !string.Equals(value, cand, StringComparison.Ordinal))
		{
			return value;
		}
		return null;
	}

	public string TranslateConfigDescription(string desc)
	{
		if (string.IsNullOrEmpty(desc))
		{
			return null;
		}
		if (ConfigDescriptions.TryGetValue(desc, out var value))
		{
			return StripSyncTail(value);
		}
		string text = TranslateGlobal(desc);
		if (text == null)
		{
			return null;
		}
		return StripSyncTail(text);
	}

	internal static string StripSyncTail(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return s;
		}
		if (s.IndexOf("Synced", StringComparison.OrdinalIgnoreCase) < 0)
		{
			return s;
		}
		return SyncTail.Replace(s, "").TrimEnd(Array.Empty<char>());
	}

	public string TranslateConfigName(string key)
	{
		if (string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (ConfigNames.TryGetValue(key, out var value))
		{
			return value;
		}
		return TranslateGlobal(key);
	}

	public string TranslateConfigNameAtPath(string section, string key)
	{
		if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (ConfigNamesByPath.TryGetValue(section, out var value) && value.TryGetValue(key, out var value2))
		{
			return value2;
		}
		string text = NormalizeCfgKey(section);
		string text2 = NormalizeCfgKey(key);
		if (text != null && text2 != null)
		{
			if (_configNamePathLoose == null)
			{
				_configNamePathLoose = BuildPathLoose(ConfigNamesByPath);
			}
			if (_configNamePathLoose.TryGetValue(text, out var value3) && value3.TryGetValue(text2, out var value4))
			{
				return value4;
			}
		}
		return null;
	}

	public string TranslateConfigDescriptionAtPath(string section, string key)
	{
		if (string.IsNullOrEmpty(section) || string.IsNullOrEmpty(key))
		{
			return null;
		}
		if (ConfigDescByPath.TryGetValue(section, out var value) && value.TryGetValue(key, out var value2))
		{
			return StripSyncTail(value2);
		}
		string text = NormalizeCfgKey(section);
		string text2 = NormalizeCfgKey(key);
		if (text != null && text2 != null)
		{
			if (_configDescPathLoose == null)
			{
				_configDescPathLoose = BuildPathLoose(ConfigDescByPath);
			}
			if (_configDescPathLoose.TryGetValue(text, out var value3) && value3.TryGetValue(text2, out var value4))
			{
				return StripSyncTail(value4);
			}
		}
		return null;
	}

	public string TranslateConfigSection(string section)
	{
		if (string.IsNullOrEmpty(section))
		{
			return null;
		}
		if (ConfigSections.TryGetValue(section, out var value))
		{
			return value;
		}
		string text = NormalizeCfgKey(section);
		if (text == null)
		{
			return null;
		}
		if (!ConfigSectionLoose.TryGetValue(text, out value))
		{
			return null;
		}
		return value;
	}

	private static string NormalizeCfgKey(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return null;
		}
		int num = 0;
		char[] array = new char[s.Length];
		foreach (char c in s)
		{
			if (c >= 'a' && c <= 'z')
			{
				array[num++] = c;
			}
			else if (c >= 'A' && c <= 'Z')
			{
				array[num++] = (char)(c - 65 + 97);
			}
			else if (c >= '0' && c <= '9')
			{
				array[num++] = c;
			}
		}
		if (num >= 2)
		{
			return new string(array, 0, num);
		}
		return null;
	}

	internal void AddConfigValue(string section, string key, string value, string translation)
	{
		ConfigValuesByPath[(section, key, value)] = translation;
		if (_ambiguousConfigValues.Contains(value))
		{
			return;
		}
		if (ConfigValues.TryGetValue(value, out var existing) && existing != translation)
		{
			ConfigValues.Remove(value);
			_ambiguousConfigValues.Add(value);
			return;
		}
		ConfigValues[value] = translation;
	}

	internal string TranslateConfigValueAtPath(string section, string key, string value)
	{
		return ConfigValuesByPath.TryGetValue((section, key, value), out var translation) ? translation : null;
	}

	public string TranslateConfigValue(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return null;
		}
		if (ConfigValues.TryGetValue(value, out var value2))
		{
			return value2;
		}
		string text = value.Replace(" ", "");
		if (!string.Equals(text, value, StringComparison.Ordinal) && ConfigValues.TryGetValue(text, out value2))
		{
			return value2;
		}
		return null;
	}

	public string BilingualizeValueNames(string cnDesc)
	{
		if (string.IsNullOrEmpty(cnDesc) || ConfigValues.Count == 0)
		{
			return cnDesc;
		}
		string[] array = cnDesc.Split(new char[1] { '\n' });
		bool flag = false;
		for (int i = 0; i < array.Length; i++)
		{
			string text = BilingualizeLine(array[i]);
			if (text != array[i])
			{
				array[i] = text;
				flag = true;
			}
		}
		if (!flag)
		{
			return cnDesc;
		}
		return string.Join("\n", array);
	}

	private string BilingualizeLine(string line)
	{
		int num = FirstColon(line);
		int num2 = line.IndexOf('=');
		int num3;
		if (num > 0)
		{
			num3 = num;
		}
		else
		{
			num3 = ((num2 > 0) ? num2 : (-1));
		}
		if (num3 > 0)
		{
			string text = line.Substring(0, num3).Trim();
			if (text.Length > 0 && IsAsciiName(text))
			{
				string text2 = TranslateConfigValue(text);
				if (text2 != null)
				{
					return text2 + "（" + text + "）" + line.Substring(num3);
				}
			}
		}
		if (num > 0)
		{
			int i;
			for (i = num + 1; i < line.Length && line[i] == ' '; i++)
			{
			}
			int j;
			for (j = i; j < line.Length && IsNameChar(line[j]); j++)
			{
			}
			string text3 = line.Substring(i, j - i).Trim();
			if (text3.Length > 0 && IsAsciiName(text3))
			{
				string text4 = TranslateConfigValue(text3);
				if (text4 != null)
				{
					return line.Substring(0, i) + text4 + "（" + text3 + "）" + line.Substring(j);
				}
			}
		}
		return line;
	}

	private static bool IsNameChar(char c)
	{
		if ((c < 'a' || c > 'z') && (c < 'A' || c > 'Z') && (c < '0' || c > '9') && c != '_')
		{
			return c == ' ';
		}
		return true;
	}

	private static int FirstColon(string s)
	{
		int num = s.IndexOf(':');
		int num2 = s.IndexOf('：');
		if (num < 0)
		{
			return num2;
		}
		if (num2 < 0)
		{
			return num;
		}
		if (num >= num2)
		{
			return num2;
		}
		return num;
	}

	private static bool IsAsciiName(string s)
	{
		bool result = false;
		foreach (char c in s)
		{
			if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z'))
			{
				result = true;
			}
			else if ((c < '0' || c > '9') && c != '_' && c != ' ')
			{
				return false;
			}
		}
		return result;
	}

	internal void BuildAnchors()
	{
		_anchors = new List<AnchorRule>();
		foreach (KeyValuePair<string, string> globalAnchor in GlobalAnchors)
		{
			if (!string.IsNullOrEmpty(globalAnchor.Key) && !string.IsNullOrEmpty(globalAnchor.Value))
			{
				try
				{
					string pattern = "(?<![\\w])" + Regex.Escape(globalAnchor.Key) + "(?![\\w])";
					_anchors.Add(new AnchorRule
					{
						Re = new Regex(pattern, RegexOptions.Compiled),
						Value = globalAnchor.Value.Replace("$", "$$"),
						KeyLen = globalAnchor.Key.Length
					});
				}
				catch (Exception)
				{
				}
			}
		}
		_anchors.Sort((AnchorRule a, AnchorRule b) => b.KeyLen.CompareTo(a.KeyLen));
	}

	public string TranslateAnchors(string text)
	{
		if (_anchors == null || _anchors.Count == 0)
		{
			return null;
		}
		if (string.IsNullOrEmpty(text) || !LetterProbe.IsMatch(text))
		{
			return null;
		}
		if (text.IndexOf('\n') >= 0)
		{
			string[] array = text.Split(new char[1] { '\n' });
			bool flag = false;
			for (int i = 0; i < array.Length; i++)
			{
				string text2 = TranslateAnchorLine(array[i]);
				if (text2 != null)
				{
					array[i] = text2;
					flag = true;
				}
			}
			if (!flag)
			{
				return null;
			}
			return string.Join("\n", array);
		}
		return TranslateAnchorLine(text);
	}

	private string TranslateAnchorLine(string line)
	{
		if (string.IsNullOrEmpty(line))
		{
			return null;
		}
		string text = line;
		bool flag = false;
		for (int i = 0; i < 3; i++)
		{
			bool flag2 = false;
			for (int j = 0; j < _anchors.Count; j++)
			{
				AnchorRule anchorRule = _anchors[j];
				if (anchorRule.Re.IsMatch(text))
				{
					text = anchorRule.Re.Replace(text, anchorRule.Value);
					flag2 = true;
					flag = true;
				}
			}
			if (!flag2)
			{
				break;
			}
		}
		if (!flag)
		{
			return null;
		}
		return text;
	}

	public string GetLoadingTip(System.Random rng)
	{
		if (LoadingTips.Count == 0)
		{
			return null;
		}
		int index = rng?.Next(LoadingTips.Count) ?? new System.Random().Next(LoadingTips.Count);
		return LoadingTips[index];
	}
}
