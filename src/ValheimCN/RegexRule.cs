using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace ValheimCN;

internal sealed class RegexRule
{
	public Regex Re;

	public string Replacement;

	public string Template;

	public bool Chain;

	public ModDictionary Owner;

	public string[] Homes;

	public string[] Faces;

	public const int MultiLineMinLen = 24;

	private static readonly Regex ModPlaceholder = new Regex("\\{[^{}]*\\[cfg:[^\\]]*\\][^{}]*\\}|\\[cfg:[^\\]]*\\]", RegexOptions.Compiled);

	public bool IsMultiLine;

	public bool SubCapable;

	public bool SubSkeletonQualified;

	private const int SubSkeletonMin = 32;

	private const int SubEffSkeletonMin = 14;

	private const int SubAlphaRunMin = 6;

	internal const int FragAnchorMin = 12;

	internal const int FragMinSpanHome = 8;

	internal const int FragSelfPct = 60;

	public bool FragCapable;

	private Regex _templateRegex;

	private Regex _templateRegexSub;

	private Regex _templateRegexFrag;

	private int[] _slotIndexes;

	private bool[] _slotVerbatim;

	private string _literalProbe;

	private string _literalAnchor;

	public List<string> SlotSrc;

	private static Dictionary<string, Type> _shortTypeIndex;

	private static HashSet<string> _shortTypeAmb;

	private static Dictionary<string, Type> _fullTypeIndex;

	private static readonly Dictionary<string, bool> _slotNumericCache = new Dictionary<string, bool>(StringComparer.Ordinal);

	private static readonly Regex Placeholder = new Regex("{\\*?([0-9])[^}]*}", RegexOptions.Compiled);

	private static readonly Regex NonAscii = new Regex("[^\\x00-\\x7F]", RegexOptions.Compiled);

	private static readonly Regex LetterWord = new Regex("[A-Za-z]+", RegexOptions.Compiled);

	public bool Verbatim;

	private static readonly Regex OpenTagRx = new Regex("^<([a-zA-Z][a-zA-Z0-9]*)([^>]*)>$", RegexOptions.Compiled);

	private const int SlotMaxLen = 64;

	private const int VerbatimSlotMaxLen = 128;

	private const int MaxSlotDepth = 2;

	[ThreadStatic]
	private static int _slotDepth;

	private const int MinAnchorLen = 4;

	private bool _stopwordSkeleton;

	private static readonly HashSet<string> StopwordSet = new HashSet<string>(new string[15]
	{
		"of", "in", "on", "for", "to", "at", "by", "with", "from", "and",
		"or", "the", "a", "an", "x"
	}, StringComparer.OrdinalIgnoreCase);

	private const int StopwordSlotMaxLen = 24;

	public int AnchorLen
	{
		get
		{
			if (_literalAnchor != null)
			{
				return _literalAnchor.Length;
			}
			return 0;
		}
	}

	public int SkeletonLen { get; private set; }

	private static Type FindTypeByShortName(string shortName)
	{
		if (string.IsNullOrEmpty(shortName))
		{
			return null;
		}
		if (_shortTypeIndex == null)
		{
			Dictionary<string, Type> dictionary = new Dictionary<string, Type>(4096, StringComparer.Ordinal);
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				Type[] array;
				try
				{
					array = assembly.GetTypes();
				}
				catch (ReflectionTypeLoadException ex)
				{
					array = Array.FindAll(ex.Types, (Type x) => x != null);
				}
				catch
				{
					continue;
				}
				foreach (Type type in array)
				{
					if (!(type == null) && !hashSet.Contains(type.Name))
					{
						if (dictionary.TryGetValue(type.Name, out var _))
						{
							dictionary.Remove(type.Name);
							hashSet.Add(type.Name);
						}
						else
						{
							dictionary[type.Name] = type;
						}
					}
				}
			}
			_shortTypeIndex = dictionary;
			_shortTypeAmb = hashSet;
		}
		if (_shortTypeAmb.Contains(shortName))
		{
			return null;
		}
		_shortTypeIndex.TryGetValue(shortName, out var value2);
		return value2;
	}

	private static Type FindTypeByFullName(string fullName)
	{
		if (string.IsNullOrEmpty(fullName))
		{
			return null;
		}
		if (_fullTypeIndex == null)
		{
			Dictionary<string, Type> dictionary = new Dictionary<string, Type>(4096, StringComparer.Ordinal);
			Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
			foreach (Assembly assembly in assemblies)
			{
				Type[] array;
				try
				{
					array = assembly.GetTypes();
				}
				catch (ReflectionTypeLoadException ex)
				{
					array = Array.FindAll(ex.Types, (Type x) => x != null);
				}
				catch
				{
					continue;
				}
				foreach (Type type in array)
				{
					if (!(type == null) && type.FullName != null && !dictionary.ContainsKey(type.FullName))
					{
						dictionary[type.FullName] = type;
					}
				}
			}
			_fullTypeIndex = dictionary;
		}
		_fullTypeIndex.TryGetValue(fullName, out var value);
		return value;
	}

	private static bool IsNumericValueType(Type t)
	{
		if (t == null || !t.IsValueType || t.IsEnum)
		{
			return false;
		}
		TypeCode typeCode = Type.GetTypeCode(t);
		if ((uint)(typeCode - 5) <= 10u)
		{
			return true;
		}
		return false;
	}

	private static bool SlotSourceIsNumeric(string src)
	{
		if (string.IsNullOrEmpty(src))
		{
			return false;
		}
		if (_slotNumericCache.TryGetValue(src, out var value))
		{
			return value;
		}
		bool flag = ResolveSlotNumeric(src);
		if (_slotNumericCache.Count > 8192)
		{
			_slotNumericCache.Clear();
		}
		_slotNumericCache[src] = flag;
		return flag;
	}

	private static bool ResolveSlotNumeric(string src)
	{
		int num = src.IndexOf(':');
		if (num < 0)
		{
			return false;
		}
		string text = src.Substring(0, num);
		string rest = src.Substring(num + 1);
		if (text == "field")
		{
			int num2 = rest.LastIndexOf('.');
			if (num2 <= 0 || num2 >= rest.Length - 1)
			{
				return false;
			}
			string text2 = rest.Substring(0, num2);
			Type type = FindTypeByShortName(text2);
			if (type == null)
			{
				type = FindTypeByFullName(text2);
			}
			if (type == null)
			{
				return false;
			}
			try
			{
				FieldInfo field = type.GetField(rest.Substring(num2 + 1), BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				return field != null && IsNumericValueType(field.FieldType);
			}
			catch
			{
				return false;
			}
		}
		if (text == "call")
		{
			int sep = rest.IndexOf("::", StringComparison.Ordinal);
			if (sep <= 0 || sep >= rest.Length - 2)
			{
				return false;
			}
			string text3 = rest.Substring(0, sep);
			Type type2 = FindTypeByShortName(text3);
			if (type2 == null)
			{
				type2 = FindTypeByFullName(text3);
			}
			if (type2 == null)
			{
				return false;
			}
			try
			{
				MethodInfo[] array = (from x in type2.GetMethods(BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
					where x.Name == rest.Substring(sep + 2)
					select x).ToArray();
				if (array.Length == 0)
				{
					return false;
				}
				for (int num3 = 1; num3 < array.Length; num3++)
				{
					if (IsNumericValueType(array[num3].ReturnType) != IsNumericValueType(array[0].ReturnType))
					{
						return false;
					}
				}
				return IsNumericValueType(array[0].ReturnType);
			}
			catch
			{
				return false;
			}
		}
		return false;
	}

	private static bool LooksNumericText(string v)
	{
		bool result = false;
		foreach (char c in v)
		{
			if (c >= '0' && c <= '9')
			{
				result = true;
			}
			else if (c != '.' && c != ',' && c != '-' && c != '+' && c != '%' && c != ' ' && c != '/')
			{
				return false;
			}
		}
		return result;
	}

	private bool SlotSourcesConfirm(Match m)
	{
		if (SlotSrc == null || SlotSrc.Count == 0)
		{
			return true;
		}
		int num = ((SlotSrc.Count < _slotIndexes.Length) ? SlotSrc.Count : _slotIndexes.Length);
		for (int i = 0; i < num; i++)
		{
			string text = SlotSrc[i];
			if (!string.IsNullOrEmpty(text))
			{
				int num2 = i + 1;
				if (num2 >= m.Groups.Count)
				{
					break;
				}
				string value = m.Groups[num2].Value;
				if (value.Length != 0 && SlotSourceIsNumeric(text) && !LooksNumericText(value))
				{
					return false;
				}
			}
		}
		return true;
	}

	private static bool IsVerbatimSlot(Match p)
	{
		if (p.Value.Length > 2)
		{
			return p.Value[1] == '*';
		}
		return false;
	}

	private static string SlotWrapper(string text, int slotStart, int slotEnd)
	{
		List<string> list = new List<string>(2);
		int num = slotStart;
		int num2 = slotEnd;
		while (true)
		{
			int num3 = text.LastIndexOf('>', Math.Max(0, num - 1));
			if (num3 < 0)
			{
				break;
			}
			int num4 = text.LastIndexOf('<', num3);
			if (num4 < 0 || num3 - num4 < 2 || text.Substring(num3 + 1, num - num3 - 1).Trim().Length != 0)
			{
				break;
			}
			Match match = OpenTagRx.Match(text.Substring(num4, num3 - num4 + 1));
			if (!match.Success)
			{
				break;
			}
			string value = match.Groups[1].Value;
			string text2 = "</" + value + ">";
			if (num2 + text2.Length > text.Length || string.CompareOrdinal(text, num2, text2, 0, text2.Length) != 0)
			{
				break;
			}
			list.Add(value + match.Groups[2].Value);
			num = num4;
			num2 += text2.Length;
		}
		return string.Join("|", list.ToArray());
	}

	internal bool VerbatimIdentityOk()
	{
		if (!Verbatim)
		{
			return true;
		}
		if (string.IsNullOrEmpty(Replacement))
		{
			return true;
		}
		foreach (Match item in Placeholder.Matches(Template))
		{
			if (!IsVerbatimSlot(item))
			{
				continue;
			}
			char c = item.Groups[1].Value[0];
			string b = SlotWrapper(Template, item.Index, item.Index + item.Length);
			bool flag = false;
			foreach (Match item2 in Placeholder.Matches(Replacement))
			{
				if (IsVerbatimSlot(item2) && item2.Groups[1].Value[0] == c)
				{
					flag = true;
					if (!string.Equals(SlotWrapper(Replacement, item2.Index, item2.Index + item2.Length), b, StringComparison.Ordinal))
					{
						return false;
					}
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		return true;
	}

	internal static void PushSlotDepth()
	{
		_slotDepth++;
	}

	internal static void PopSlotDepth()
	{
		_slotDepth--;
	}

	private string BuildLiteralProbe()
	{
		string text = (string.IsNullOrEmpty(Replacement) ? Template : Replacement);
		if (string.IsNullOrEmpty(text))
		{
			return null;
		}
		string text2 = Placeholder.Replace(text, "");
		if (string.IsNullOrEmpty(text2))
		{
			return null;
		}
		Match match = NonAscii.Match(text2);
		if (!match.Success)
		{
			return null;
		}
		int index = match.Index;
		int i;
		for (i = index; i < text2.Length && (text2[i] < '0' || text2[i] > '9'); i++)
		{
		}
		string text3 = text2.Substring(index, i - index).Trim();
		while (text3.Length > 0 && " :,.".IndexOf(text3[0]) >= 0)
		{
			text3 = text3.Substring(1);
		}
		while (text3.Length > 0 && " :,.".IndexOf(text3[text3.Length - 1]) >= 0)
		{
			text3 = text3.Substring(0, text3.Length - 1);
		}
		if (text3.Length < 2)
		{
			return null;
		}
		return text3;
	}

	private string BuildAnchor()
	{
		if (string.IsNullOrEmpty(Template))
		{
			return null;
		}
		string a = null;
		int num = 0;
		foreach (Match item in Placeholder.Matches(Template))
		{
			a = Longer(a, Template.Substring(num, item.Index - num));
			num = item.Index + item.Length;
		}
		a = Longer(a, Template.Substring(num));
		if (a == null || a.Length < 4)
		{
			return null;
		}
		return a;
	}

	private static string Longer(string a, string b)
	{
		if (string.IsNullOrEmpty(b))
		{
			return a;
		}
		b = b.Trim();
		if (b.Length == 0)
		{
			return a;
		}
		if (a != null && b.Length <= a.Length)
		{
			return a;
		}
		return b;
	}

	public string CleanReplacement()
	{
		string text = Replacement ?? "";
		if (text.IndexOf("[cfg:", StringComparison.Ordinal) < 0)
		{
			return text;
		}
		return ModPlaceholder.Replace(text, string.Empty);
	}

	public bool ApplyTemplate(string text)
	{
		if (_literalAnchor != null && text.IndexOf(_literalAnchor, StringComparison.Ordinal) < 0)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(_literalProbe) && text.IndexOf(_literalProbe, StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		if (_templateRegex == null)
		{
			return false;
		}
		Match match = _templateRegex.Match(text);
		if (!match.Success)
		{
			return false;
		}
		if (Homes != null && Homes.Length != 0 && !HostScope.Matches(Homes, Template, Owner != null && Owner.InAttributedPass))
		{
			return false;
		}
		if (SlotSrc != null && SlotSrc.Count > 0 && !SlotSourcesConfirm(match))
		{
			return false;
		}
		if (_stopwordSkeleton && StopwordGateTrips(match))
		{
			return false;
		}
		string text2 = ((_slotDepth < 2) ? BuildOutputTranslated(match) : match.Result(BuildOutput()));
		if (string.Equals(text2, text, StringComparison.Ordinal))
		{
			return false;
		}
		Owner.TemplateResults[text] = text2;
		return true;
	}

	private static bool AnySlotHasDigit(Match m)
	{
		for (int i = 1; i < m.Groups.Count; i++)
		{
			string value = m.Groups[i].Value;
			for (int j = 0; j < value.Length; j++)
			{
				if (value[j] >= '0' && value[j] <= '9')
				{
					return true;
				}
			}
		}
		return false;
	}

	private static bool AnySlotTooLong(Match m)
	{
		for (int i = 1; i < m.Groups.Count; i++)
		{
			if (m.Groups[i].Value.Length > 24)
			{
				return true;
			}
		}
		return false;
	}

	private bool StopwordGateTrips(Match m)
	{
		bool flag = Owner != null && Owner.InAttributedPass;
		if (Environment.GetEnvironmentVariable("VALHEIMCN_NO_SLOTGUARD") == "1")
		{
			if (!flag)
			{
				if (AnySlotHasDigit(m))
				{
					return AnySlotTooLong(m);
				}
				return true;
			}
			return false;
		}
		if (AnySlotHasDigit(m) || flag)
		{
			return AnySlotTooLong(m);
		}
		return true;
	}

	private string BuildOutputTranslated(Match m)
	{
		string text = Replacement ?? "";
		StringBuilder stringBuilder = new StringBuilder(text.Length + 24);
		int num = 0;
		foreach (Match item in Placeholder.Matches(text))
		{
			stringBuilder.Append(text, num, item.Index - num);
			num = item.Index + item.Length;
			int num2 = item.Groups[1].Value[0] - 48;
			int num3 = -1;
			for (int i = 0; i < _slotIndexes.Length; i++)
			{
				if (_slotIndexes[i] == num2)
				{
					num3 = i;
					break;
				}
			}
			if (num3 >= 0 && num3 + 1 < m.Groups.Count)
			{
				string value = m.Groups[num3 + 1].Value;
				if (_slotVerbatim != null && num3 < _slotVerbatim.Length && _slotVerbatim[num3])
				{
					stringBuilder.Append(TranslateVerbatimBody(value) ?? value);
					continue;
				}
				string text2 = Owner.TranslateSlot(value);
				stringBuilder.Append(text2 ?? value);
			}
		}
		stringBuilder.Append(text, num, text.Length - num);
		return stringBuilder.ToString();
	}

	private string TranslateVerbatimBody(string raw)
	{
		if (string.IsNullOrEmpty(raw) || (raw.IndexOf('<') < 0 && raw.IndexOf('>') < 0))
		{
			return LocalizeChunk(raw);
		}
		StringBuilder stringBuilder = new StringBuilder(raw.Length + 8);
		bool flag = false;
		int num = 0;
		while (num < raw.Length)
		{
			if (raw[num] == '<')
			{
				int num2 = raw.IndexOf('>', num);
				if (num2 < 0)
				{
					stringBuilder.Append(raw, num, raw.Length - num);
					break;
				}
				stringBuilder.Append(raw, num, num2 - num + 1);
				num = num2 + 1;
				continue;
			}
			int num3 = raw.IndexOf('<', num);
			if (num3 < 0)
			{
				num3 = raw.Length;
			}
			string text = raw.Substring(num, num3 - num);
			string text2 = LocalizeChunk(text);
			if (text2 == null)
			{
				stringBuilder.Append(text);
			}
			else
			{
				stringBuilder.Append(text2);
				flag = true;
			}
			num = num3;
		}
		if (!flag)
		{
			return null;
		}
		return stringBuilder.ToString();
	}

	private string LocalizeChunk(string seg)
	{
		if (string.IsNullOrEmpty(seg))
		{
			return null;
		}
		string text = seg.Trim();
		if (text.Length < 2)
		{
			return null;
		}
		if (!LetterWord.IsMatch(text))
		{
			return null;
		}
		string text2 = Owner.TranslateSlot(text);
		if (string.IsNullOrEmpty(text2) || string.Equals(text2, text, StringComparison.Ordinal))
		{
			return null;
		}
		int num = seg.IndexOf(text, StringComparison.Ordinal);
		if (num < 0)
		{
			return null;
		}
		return seg.Substring(0, num) + text2 + seg.Substring(num + text.Length);
	}

	public bool ApplyTemplateSub(string text, out string rebuilt)
	{
		rebuilt = null;
		if (_templateRegexSub == null)
		{
			return false;
		}
		if (_literalAnchor != null && text.IndexOf(_literalAnchor, StringComparison.Ordinal) < 0)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(_literalProbe) && text.IndexOf(_literalProbe, StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		Match match = _templateRegexSub.Match(text);
		if (!match.Success)
		{
			return false;
		}
		if (match.Value.Length < 24)
		{
			return false;
		}
		if (!IsMultiLine && match.Value.IndexOf('\n') < 0)
		{
			return false;
		}
		if (Homes != null && Homes.Length != 0 && !HostScope.Matches(Homes, Template, Owner != null && Owner.InAttributedPass))
		{
			return false;
		}
		if (_stopwordSkeleton && StopwordGateTrips(match))
		{
			return false;
		}
		string text2 = ((_slotDepth < 2) ? BuildOutputTranslated(match) : match.Result(BuildOutput()));
		if (string.IsNullOrEmpty(text2) || string.Equals(text2, match.Value, StringComparison.Ordinal))
		{
			return false;
		}
		rebuilt = text.Substring(0, match.Index) + text2 + text.Substring(match.Index + match.Length);
		return true;
	}

	public bool ApplyFragmentSub(string text, out string rebuilt, out int spanLetters)
	{
		rebuilt = null;
		spanLetters = 0;
		if (_templateRegexFrag == null)
		{
			return false;
		}
		if (_literalAnchor != null && text.IndexOf(_literalAnchor, StringComparison.Ordinal) < 0)
		{
			return false;
		}
		if (!string.IsNullOrEmpty(_literalProbe) && text.IndexOf(_literalProbe, StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		Match match = _templateRegexFrag.Match(text);
		if (!match.Success)
		{
			return false;
		}
		int num = ((Homes != null && Homes.Length != 0 && Owner != null && Owner.InAttributedPass) ? 8 : 24);
		if (match.Value.Length < num)
		{
			return false;
		}
		if (_literalAnchor != null && _literalAnchor.Length < 12)
		{
			int num2 = ModDictionary.CountAsciiLetters(match.Value);
			int num3 = ModDictionary.CountAsciiLetters(text);
			if (num2 < 12 && (num3 <= 0 || num2 * 100 < num3 * 60))
			{
				return false;
			}
		}
		if (Homes != null && Homes.Length != 0 && !HostScope.Matches(Homes, Template, Owner != null && Owner.InAttributedPass))
		{
			return false;
		}
		if (_stopwordSkeleton && StopwordGateTrips(match))
		{
			return false;
		}
		string text2 = ((_slotDepth < 2) ? BuildOutputTranslated(match) : match.Result(BuildOutput()));
		if (string.IsNullOrEmpty(text2) || string.Equals(text2, match.Value, StringComparison.Ordinal))
		{
			return false;
		}
		spanLetters = ModDictionary.CountAsciiLetters(match.Value);
		rebuilt = text.Substring(0, match.Index) + text2 + text.Substring(match.Index + match.Length);
		return true;
	}

	private string BuildOutput()
	{
		string text = Replacement ?? "";
		if (text.IndexOf("[cfg:", StringComparison.Ordinal) >= 0)
		{
			text = ModPlaceholder.Replace(text, string.Empty);
		}
		return Placeholder.Replace(text, (Match p) =>
		{
			int num = p.Groups[1].Value[0] - 48;
			int num2 = -1;
			for (int i = 0; i < _slotIndexes.Length; i++)
			{
				if (_slotIndexes[i] == num)
				{
					num2 = i;
					break;
				}
			}
			return (num2 >= 0) ? ("$" + (num2 + 1)) : "";
		});
	}

	public void CompileTemplate()
	{
		if (string.IsNullOrEmpty(Template))
		{
			return;
		}
		IsMultiLine = Template.IndexOf('\n') >= 0;
		List<Match> list = new List<Match>();
		foreach (Match item in Placeholder.Matches(Template))
		{
			list.Add(item);
		}
		List<int> list2 = new List<int>();
		List<bool> list3 = new List<bool>();
		for (int i = 0; i < list.Count; i++)
		{
			list2.Add(list[i].Groups[1].Value[0] - 48);
			list3.Add(IsVerbatimSlot(list[i]));
		}
		int num = 0;
		int num2 = 0;
		foreach (Match item2 in list)
		{
			num += Template.Substring(num2, item2.Index - num2).Trim().Length;
			num2 = item2.Index + item2.Length;
		}
		num = (SkeletonLen = num + Template.Substring(num2).Trim().Length);
		int num4 = 0;
		int num5 = 0;
		List<string> list4 = new List<string>(4);
		int num6 = 0;
		for (int j = 0; j <= list.Count; j++)
		{
			int num7 = ((j < list.Count) ? list[j].Index : Template.Length);
			string text = Template.Substring(num6, num7 - num6).Trim();
			num6 = ((j < list.Count) ? (list[j].Index + list[j].Length) : num7);
			foreach (Match item3 in LetterWord.Matches(text))
			{
				list4.Add(item3.Value);
			}
			int num8 = 0;
			string text2 = text;
			foreach (char c in text2)
			{
				if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || (c >= '一' && c <= '鿿'))
				{
					num4++;
					if (++num8 > num5)
					{
						num5 = num8;
					}
				}
				else
				{
					num8 = 0;
				}
			}
		}
		_stopwordSkeleton = list.Count > 0 && list4.Count > 0;
		for (int l = 0; l < list4.Count; l++)
		{
			if (!_stopwordSkeleton)
			{
				break;
			}
			if (!StopwordSet.Contains(list4[l]))
			{
				_stopwordSkeleton = false;
			}
		}
		bool flag = num4 >= 14 && num5 >= 6;
		SubSkeletonQualified = flag && num < 32;
		SubCapable = (IsMultiLine || num >= 32) | flag;
		_templateRegex = BuildTemplateRegex(list, anchored: true);
		_templateRegexSub = (SubCapable ? BuildTemplateRegex(list, anchored: false) : null);
		_slotIndexes = list2.ToArray();
		_slotVerbatim = list3.ToArray();
		Verbatim = false;
		for (int m = 0; m < _slotVerbatim.Length; m++)
		{
			if (_slotVerbatim[m])
			{
				Verbatim = true;
				break;
			}
		}
		_literalProbe = BuildLiteralProbe();
		_literalAnchor = BuildAnchor();
		bool flag2 = Homes != null && Homes.Length != 0;
		FragCapable = _literalAnchor != null && (_literalAnchor.Length >= 12 || (flag2 && _literalAnchor.Length >= 4));
		_templateRegexFrag = (FragCapable ? BuildTemplateRegex(list, anchored: false) : null);
	}

	private Regex BuildTemplateRegex(List<Match> matches, bool anchored)
	{
		StringBuilder stringBuilder = new StringBuilder();
		if (anchored)
		{
			stringBuilder.Append('^');
		}
		int num = 0;
		string text = ((matches.Count >= 2) ? ("{0," + 64 + "}") : "*");
		for (int i = 0; i < matches.Count; i++)
		{
			Match match = matches[i];
			stringBuilder.Append(EscapeLiteral(Template.Substring(num, match.Index - num)));
			bool flag = match.Index + match.Length < Template.Length;
			string text2 = (flag ? text : "*");
			if (IsVerbatimSlot(match))
			{
				stringBuilder.Append(flag ? ("([^\\n]{0," + 128 + "}?)") : "([^\\n]*)");
				num = match.Index + match.Length;
				continue;
			}
			if (HasNumericFormat(match))
			{
				stringBuilder.Append("((?<![\\d.,])[\\d.,]*)");
			}
			else if (IsNumericSlot(Template, match))
			{
				stringBuilder.Append(flag ? ("((?<![\\d.,])[\\d.,]+|[^\\n]" + text2 + "?)") : "((?<![\\d.,])[\\d.,]+|[^\\n]*)");
			}
			else if (flag)
			{
				stringBuilder.Append("([^\\n]" + text2 + "?)");
			}
			else
			{
				stringBuilder.Append("([^\\n]" + text2 + ")");
			}
			num = match.Index + match.Length;
		}
		stringBuilder.Append(EscapeLiteral(Template.Substring(num)));
		if (anchored)
		{
			stringBuilder.Append('$');
		}
		return new Regex(stringBuilder.ToString(), RegexOptions.Singleline);
	}

	private static bool IsNumericSlot(string template, Match slot)
	{
		int num = slot.Index + slot.Length;
		if (num < template.Length)
		{
			char c = template[num];
			if (c >= '0' && c <= '9')
			{
				return true;
			}
		}
		return false;
	}

	private static bool HasNumericFormat(Match slot)
	{
		string value = slot.Value;
		int num = value.IndexOf(':');
		if (num < 0)
		{
			return false;
		}
		int num2 = value.LastIndexOf('}');
		if (num2 <= num + 1)
		{
			return false;
		}
		bool result = false;
		for (int i = num + 1; i < num2; i++)
		{
			char c = value[i];
			switch (c)
			{
			case '#':
			case '0':
				result = true;
				continue;
			case ' ':
			case '%':
			case '+':
			case ',':
			case '-':
			case '.':
				continue;
			}
			if ("CcDdEeFfGgNnPpXx".IndexOf(c) < 0)
			{
				return false;
			}
		}
		return result;
	}

	private static string EscapeLiteral(string s)
	{
		if (s.Length != 0)
		{
			return Regex.Escape(s);
		}
		return "";
	}
}
