using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ValheimCN;

internal static class DictFormat
{
	internal sealed class SrcLookup
	{
		private readonly Dictionary<string, string> _exact = new Dictionary<string, string>(StringComparer.Ordinal);

		private readonly Dictionary<string, string> _norm = new Dictionary<string, string>(StringComparer.Ordinal);

		internal void Add(string src, string zh)
		{
			if (!string.IsNullOrEmpty(src) && !string.IsNullOrEmpty(zh) && !string.Equals(src, zh, StringComparison.Ordinal))
			{
				if (!_exact.ContainsKey(src))
				{
					_exact[src] = zh;
				}
				string text = NormalizeWhitespace(src);
				if (!string.IsNullOrEmpty(text) && !_norm.ContainsKey(text))
				{
					_norm[text] = zh;
				}
			}
		}

		internal bool Has(string src)
		{
			if (string.IsNullOrEmpty(src))
			{
				return false;
			}
			if (_exact.ContainsKey(src))
			{
				return true;
			}
			string text = NormalizeWhitespace(src);
			if (!string.IsNullOrEmpty(text))
			{
				return _norm.ContainsKey(text);
			}
			return false;
		}

		internal bool TryGet(string src, out string zh)
		{
			zh = null;
			if (string.IsNullOrEmpty(src))
			{
				return false;
			}
			if (_exact.TryGetValue(src, out zh))
			{
				return true;
			}
			string text = NormalizeWhitespace(src);
			if (!string.IsNullOrEmpty(text) && _norm.TryGetValue(text, out zh))
			{
				return true;
			}
			zh = null;
			return false;
		}
	}

	private static readonly Dictionary<string, string> CfgMarkers = new Dictionary<string, string>(StringComparer.Ordinal)
	{
		["Server"] = "服务器",
		["Yours"] = "你的",
		["Key, yours"] = "按键，你的",
		["Yours, follows the server while connected"] = "你的，联机时跟随服务器",
		["Synced with Server"] = "已与服务器同步",
		["Not Synced with Server"] = "未与服务器同步",
		["Client side Config"] = "客户端配置",
		["Local setting, not synced"] = "本地设置，不同步"
	};

	private static readonly Regex CfgMarkRx = new Regex("^\\[([^\\[\\]]{1,80})\\]\\s");

	public static JObject Transform(JObject doc)
	{
		if (doc["meta"] is JObject jObject)
		{
			jObject["schema"] = 4;
		}
		if (doc["objects"] is JObject old)
		{
			doc["objects"] = TransformObjects(old);
		}
		if (doc["strings"] is JObject jObject2)
		{
			JObject jObject3 = new JObject();
			foreach (KeyValuePair<string, JToken> item in jObject2)
			{
				if (item.Value is JObject jObject4 && jObject4["from"] != null)
				{
					JObject jObject5 = new JObject();
					if (jObject4["src"] != null)
					{
						jObject5["src"] = jObject4["src"];
					}
					if (jObject4["zh"] != null)
					{
						jObject5["zh"] = jObject4["zh"];
					}
					foreach (KeyValuePair<string, JToken> item2 in jObject4)
					{
						if (item2.Key != "src" && item2.Key != "zh" && item2.Key != "from")
						{
							jObject5[item2.Key] = item2.Value;
						}
					}
					jObject3[item.Key] = jObject5;
				}
				else
				{
					jObject3[item.Key] = item.Value;
				}
			}
			doc["strings"] = jObject3;
		}
		return doc;
	}

	private static JObject TransformObjects(JObject old)
	{
		JObject jObject = new JObject();
		JObject jObject2 = new JObject();
		Dictionary<string, JObject> dictionary = new Dictionary<string, JObject>();
		foreach (KeyValuePair<string, JToken> item in old)
		{
			if (!(item.Value is JObject jObject3))
			{
				continue;
			}
			string text = ((string?)jObject3["type"]) ?? "";
			string key = item.Key;
			if (text == "config_section")
			{
				string propertyName = (key.StartsWith("cfgsec:", StringComparison.Ordinal) ? key.Substring(7) : key);
				string text2 = ZhOf(jObject3["fields"]?["name"]);
				jObject[propertyName] = text2 ?? "";
			}
			else if (text == "config" && key.StartsWith("cfg:", StringComparison.Ordinal))
			{
				string propertyName2 = key.Substring(4);
				JObject obj = (jObject3["fields"] as JObject) ?? new JObject();
				JObject jObject4 = new JObject();
				foreach (KeyValuePair<string, JToken> item2 in obj)
				{
					if (item2.Value is JObject jObject5)
					{
						string text3 = (string?)jObject5["ty"];
						if (text3 == "binding" || text3 == "storage")
						{
							continue;
						}
						if (item2.Key == "name")
						{
							jObject4["name"] = ZhOf(jObject5) ?? "";
							continue;
						}
						if (item2.Key == "desc")
						{
							JObject jObject6 = new JObject();
							if (jObject5["src"] != null)
							{
								jObject6["src"] = jObject5["src"];
							}
							jObject6["zh"] = jObject5["zh"] ?? ((JToken)"");
							jObject4["desc"] = jObject6;
							continue;
						}
						if (item2.Key.StartsWith("value:", StringComparison.Ordinal))
						{
							string text4 = ((string?)jObject5["src"]) ?? item2.Key.Substring(6);
							jObject4["value:" + text4] = ZhOf(jObject5) ?? "";
							continue;
						}
						JObject jObject7 = new JObject();
						if (jObject5["src"] != null)
						{
							jObject7["src"] = jObject5["src"];
						}
						jObject7["zh"] = jObject5["zh"] ?? ((JToken)"");
						foreach (KeyValuePair<string, JToken> item3 in jObject5)
						{
							if (item3.Key != "src" && item3.Key != "zh" && item3.Key != "from")
							{
								jObject7[item3.Key] = item3.Value;
							}
						}
						jObject4[item2.Key] = jObject7;
					}
					else
					{
						jObject4[item2.Key] = item2.Value;
					}
				}
				jObject2[propertyName2] = jObject4;
			}
			else
			{
				if (!dictionary.TryGetValue(text, out var value))
				{
					JObject jObject8 = (dictionary[text] = new JObject());
					value = jObject8;
				}
				value[key] = jObject3;
			}
		}
		JObject jObject10 = new JObject();
		if (jObject.Count > 0)
		{
			jObject10["config_section"] = jObject;
		}
		if (jObject2.Count > 0)
		{
			jObject10["config"] = jObject2;
		}
		foreach (KeyValuePair<string, JObject> item4 in dictionary)
		{
			if (item4.Value.Count > 0)
			{
				jObject10[item4.Key] = item4.Value;
			}
		}
		return jObject10;
	}

	private static string ZhOf(JToken e)
	{
		if (e is JValue jValue)
		{
			return jValue.ToString();
		}
		return (e as JObject)?["zh"]?.ToString();
	}

	public static int CarryOver(JObject doc, JObject official)
	{
		if (doc == null || official == null)
		{
			return 0;
		}
		SrcLookup srcLookup = BuildSrcLookup(official, withStrings: true, withObjects: false);
		SrcLookup srcLookup2 = BuildSrcLookup(official, withStrings: false);
		if (srcLookup == null && srcLookup2 == null)
		{
			return 0;
		}
		Dictionary<string, KeyValuePair<string, string>> dictionary = new Dictionary<string, KeyValuePair<string, string>>(StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		if (official["strings"] is JObject jObject)
		{
			foreach (KeyValuePair<string, JToken> item in jObject)
			{
				string text;
				string value;
				if (item.Value is JObject jObject2)
				{
					text = ((string?)jObject2["src"]) ?? item.Key;
					value = (string?)jObject2["zh"];
				}
				else
				{
					text = item.Key;
					value = item.Value?.ToString();
					hashSet.Add(item.Key);
				}
				if (!string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(value))
				{
					dictionary[item.Key] = new KeyValuePair<string, string>(text, value);
				}
			}
		}
		int num = 0;
		if (doc["strings"] is JObject jObject3)
		{
			foreach (KeyValuePair<string, JToken> item2 in jObject3)
			{
				if (item2.Value is JObject jObject4 && string.IsNullOrEmpty((string?)jObject4["zh"]) && !IsHexColorValue(((string?)jObject4["src"]) ?? item2.Key))
				{
					string a = ((string?)jObject4["src"]) ?? item2.Key;
					string zh;
					if (dictionary.TryGetValue(item2.Key, out var value2) && (hashSet.Contains(item2.Key) || SrcEquivalent(a, value2.Key)))
					{
						jObject4["zh"] = value2.Value;
						num++;
					}
					else if (srcLookup != null && srcLookup.TryGet(((string?)jObject4["src"]) ?? item2.Key, out zh))
					{
						jObject4["zh"] = zh;
						num++;
					}
				}
			}
		}
		if (srcLookup2 != null && doc["objects"] is JObject jObject5 && official["objects"] is JObject jObject6)
		{
			foreach (KeyValuePair<string, JToken> item3 in jObject5)
			{
				if (!(item3.Value is JObject jObject7) || !(jObject6[item3.Key] is JObject jObject8))
				{
					continue;
				}
				if (item3.Key == "config_section")
				{
					foreach (KeyValuePair<string, JToken> item4 in jObject7)
					{
						if (item4.Value is JValue jValue && string.IsNullOrEmpty(jValue.ToString()) && jObject8[item4.Key] is JValue jValue2 && !string.IsNullOrEmpty(jValue2.ToString()))
						{
							jObject7[item4.Key] = jValue2.ToString();
							num++;
						}
					}
					continue;
				}
				if (item3.Key == "config")
				{
					foreach (KeyValuePair<string, JToken> item5 in jObject7)
					{
						JObject jObject9 = item5.Value as JObject;
						JObject jObject10 = jObject8[item5.Key] as JObject;
						if (jObject9 == null || jObject10 == null)
						{
							continue;
						}
						if (jObject9["name"] is JValue jValue3 && string.IsNullOrEmpty(jValue3.ToString()))
						{
							string text2 = (string?)jObject10["name"];
							if (!string.IsNullOrEmpty(text2))
							{
								jObject9["name"] = text2;
								num++;
							}
						}
						JObject jObject11 = jObject9["desc"] as JObject;
						JObject jObject12 = jObject10["desc"] as JObject;
						string text3 = ((jObject12 != null) ? ((string?)jObject12["zh"]) : null);
						if (jObject11 != null)
						{
							if (string.IsNullOrEmpty((string?)jObject11["zh"]) && !string.IsNullOrEmpty(text3) && DescSame((string?)jObject11["src"], (jObject12 != null) ? ((string?)jObject12["src"]) : null, out var addMark))
							{
								if (!string.IsNullOrEmpty(addMark) && !text3.StartsWith("[", StringComparison.Ordinal))
								{
									string text4 = MarkerZh(addMark);
									if (!string.IsNullOrEmpty(text4))
									{
										text3 = text4 + " " + text3;
									}
								}
								jObject11["zh"] = text3;
								num++;
							}
						}
						else if (!string.IsNullOrEmpty(text3))
						{
							jObject9["desc"] = jObject12.DeepClone();
							num++;
						}
						foreach (KeyValuePair<string, JToken> item6 in jObject9)
						{
							if (item6.Key.StartsWith("value:", StringComparison.Ordinal) && item6.Value is JValue jValue4 && string.IsNullOrEmpty(jValue4.ToString()) && !IsHexColorValue(jValue4.ToString()))
							{
								string text5 = (string?)jObject10[item6.Key];
								if (!string.IsNullOrEmpty(text5))
								{
									jObject9[item6.Key] = text5;
									num++;
								}
							}
						}
					}
					continue;
				}
				foreach (KeyValuePair<string, JToken> item7 in jObject7)
				{
					if (!(item7.Value is JObject jObject13))
					{
						continue;
					}
					foreach (KeyValuePair<string, JToken> item8 in jObject13)
					{
						if (item8.Value is JObject jObject14 && string.IsNullOrEmpty((string?)jObject14["zh"]) && srcLookup2.TryGet((string?)jObject14["src"], out var zh2))
						{
							jObject14["zh"] = zh2;
							num++;
						}
					}
				}
			}
		}
		return num;
	}

	internal static SrcLookup BuildSrcLookup(JObject official, bool withStrings = true, bool withObjects = true)
	{
		if (official == null)
		{
			return null;
		}
		if ((int?)(official["meta"] as JObject)?["schema"] != 4)
		{
			return null;
		}
		SrcLookup srcLookup = new SrcLookup();
		if (withStrings && official["strings"] is JObject jObject)
		{
			foreach (KeyValuePair<string, JToken> item in jObject)
			{
				if (item.Value is JValue jValue)
				{
					srcLookup.Add(item.Key, jValue.ToString());
				}
				else if (item.Value is JObject jObject2)
				{
					srcLookup.Add(((string?)jObject2["src"]) ?? item.Key, (string?)jObject2["zh"]);
				}
			}
		}
		if (withObjects && official["objects"] is JObject jObject3)
		{
			foreach (KeyValuePair<string, JToken> item2 in jObject3)
			{
				if (!(item2.Value is JObject jObject4))
				{
					continue;
				}
				if (item2.Key == "config_section")
				{
					foreach (KeyValuePair<string, JToken> item3 in jObject4)
					{
						srcLookup.Add(item3.Key, (item3.Value is JValue jValue2) ? jValue2.ToString() : ((string?)(item3.Value as JObject)?["name"]?["zh"]));
					}
					continue;
				}
				foreach (KeyValuePair<string, JToken> item4 in jObject4)
				{
					if (!(item4.Value is JObject jObject5))
					{
						continue;
					}
					if (item2.Key == "config")
					{
						if (jObject5["name"] is JValue jValue3)
						{
							srcLookup.Add(KeyTail(item4.Key), jValue3.ToString());
						}
						else if (jObject5["name"] is JObject jObject6)
						{
							srcLookup.Add(((string?)jObject6["src"]) ?? KeyTail(item4.Key), (string?)jObject6["zh"]);
						}
						if (jObject5["desc"] is JObject jObject7)
						{
							srcLookup.Add((string?)jObject7["src"], (string?)jObject7["zh"]);
						}
						foreach (KeyValuePair<string, JToken> item5 in jObject5)
						{
							if (item5.Key.StartsWith("value:", StringComparison.Ordinal))
							{
								srcLookup.Add(item5.Key.Substring(6), (item5.Value is JValue jValue4) ? jValue4.ToString() : ((string?)(item5.Value as JObject)?["zh"]));
							}
						}
					}
					else
					{
						if (!(jObject5["fields"] is JObject jObject8))
						{
							continue;
						}
						foreach (KeyValuePair<string, JToken> item6 in jObject8)
						{
							if (item6.Value is JObject jObject9)
							{
								srcLookup.Add((string?)jObject9["src"], (string?)jObject9["zh"]);
							}
							else if (jObject5["zh"] is JValue jValue5)
							{
								srcLookup.Add((string?)jObject5["src"], jValue5.ToString());
							}
						}
					}
				}
			}
		}
		return srcLookup;
	}

	private static string KeyTail(string key)
	{
		int num = key.LastIndexOf("::", StringComparison.Ordinal);
		if (num < 0)
		{
			return key;
		}
		return key.Substring(num + 2);
	}

	public static int CarryOverPatterns(JObject doc, JObject official, out int collisions)
	{
		collisions = 0;
		if (doc == null || official == null)
		{
			return 0;
		}
		if ((int?)(official["meta"] as JObject)?["schema"] != 4)
		{
			return 0;
		}
		if (!(doc["patterns"] is JArray jArray) || !(official["patterns"] is JArray jArray2))
		{
			return 0;
		}
		Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.Ordinal);
		Dictionary<string, string> dictionary2 = new Dictionary<string, string>(StringComparer.Ordinal);
		Dictionary<string, string> dictionary3 = new Dictionary<string, string>(StringComparer.Ordinal);
		Dictionary<string, string> dictionary4 = new Dictionary<string, string>(StringComparer.Ordinal);
		foreach (JToken item in jArray2)
		{
			if (!(item is JObject jObject))
			{
				continue;
			}
			string text = (string?)jObject["template"];
			string text2 = (string?)jObject["replacement"];
			if (string.IsNullOrEmpty(text))
			{
				string text3 = (string?)jObject["pattern"];
				if (!string.IsNullOrEmpty(text3) && !string.IsNullOrEmpty(text2) && !dictionary4.ContainsKey(text3))
				{
					dictionary4[text3] = text2;
				}
			}
			else
			{
				if (string.IsNullOrEmpty(text2) || !SlotSetOk(text, text2))
				{
					continue;
				}
				if (!dictionary.ContainsKey(text))
				{
					dictionary[text] = text2;
				}
				string text4 = ExportFilters.NormalizeTemplateKey(text);
				if (string.IsNullOrEmpty(text4))
				{
					continue;
				}
				if (dictionary2.TryGetValue(text4, out var value))
				{
					if (!string.Equals(value, text2, StringComparison.Ordinal))
					{
						collisions++;
					}
				}
				else
				{
					dictionary2[text4] = text2;
					dictionary3[text4] = SlotSignature(text);
				}
			}
		}
		if (dictionary.Count == 0 && dictionary4.Count == 0)
		{
			return 0;
		}
		int num = 0;
		foreach (JToken item2 in jArray)
		{
			if (!(item2 is JObject jObject2) || !string.IsNullOrEmpty((string?)jObject2["replacement"]))
			{
				continue;
			}
			string text5 = (string?)jObject2["template"];
			if (string.IsNullOrEmpty(text5))
			{
				string text6 = (string?)jObject2["pattern"];
				if (!string.IsNullOrEmpty(text6) && dictionary4.TryGetValue(text6, out var value2))
				{
					jObject2["replacement"] = value2;
					num++;
				}
				continue;
			}
			if (!dictionary.TryGetValue(text5, out var value3))
			{
				string text7 = ExportFilters.NormalizeTemplateKey(text5);
				if (string.IsNullOrEmpty(text7) || !dictionary2.TryGetValue(text7, out value3) || dictionary3[text7] != SlotSignature(text5))
				{
					continue;
				}
			}
			if (SlotSetOk(text5, value3))
			{
				jObject2["replacement"] = value3;
				num++;
			}
		}
		return num;
	}

	private static HashSet<int> SlotNumbers(string s)
	{
		HashSet<int> hashSet = new HashSet<int>();
		if (string.IsNullOrEmpty(s))
		{
			return hashSet;
		}
		foreach (Match item in Regex.Matches(s, "\\{(\\d+)[^}]*\\}"))
		{
			if (int.TryParse(item.Groups[1].Value, out var result))
			{
				hashSet.Add(result);
			}
		}
		return hashSet;
	}

	private static string SlotSignature(string tpl)
	{
		List<int> list = new List<int>(SlotNumbers(tpl));
		list.Sort();
		return string.Join(",", list);
	}

	private static bool SlotSetOk(string tpl, string rep)
	{
		HashSet<int> hashSet = SlotNumbers(tpl);
		if (hashSet.Count == 0)
		{
			return true;
		}
		foreach (int item in SlotNumbers(rep))
		{
			if (!hashSet.Contains(item))
			{
				return false;
			}
		}
		return true;
	}

	private static string NormalizeWhitespace(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return Regex.Replace(s, "\\s+", " ").Trim();
		}
		return s;
	}

	private static void SplitCfgMarker(string s, out string mark, out string body)
	{
		mark = null;
		body = s ?? "";
		if (!string.IsNullOrEmpty(s))
		{
			Match match = CfgMarkRx.Match(s);
			if (match.Success && CfgMarkers.ContainsKey(match.Groups[1].Value))
			{
				mark = s.Substring(0, match.Length).Trim();
				body = s.Substring(match.Length);
			}
		}
	}

	private static bool DescSame(string a, string b, out string addMark)
	{
		addMark = null;
		if (SrcEquivalent(a, b))
		{
			return true;
		}
		SplitCfgMarker(a, out var mark, out var body);
		SplitCfgMarker(b, out var mark2, out var body2);
		if (!SrcEquivalent(body, body2))
		{
			return false;
		}
		if (string.Equals(mark, mark2, StringComparison.Ordinal))
		{
			return true;
		}
		if (!string.IsNullOrEmpty(mark) && string.IsNullOrEmpty(mark2))
		{
			addMark = mark;
			return true;
		}
		if (string.IsNullOrEmpty(mark) && !string.IsNullOrEmpty(mark2))
		{
			addMark = null;
			return true;
		}
		return false;
	}

	private static string MarkerZh(string mark)
	{
		if (string.IsNullOrEmpty(mark))
		{
			return null;
		}
		string text = ((mark.Length >= 2 && mark[0] == '[' && mark[mark.Length - 1] == ']') ? mark.Substring(1, mark.Length - 2) : mark);
		string value;
		return "[" + (CfgMarkers.TryGetValue(text, out value) ? value : text) + "]";
	}

	private static bool SrcEquivalent(string a, string b)
	{
		if (string.Equals(a, b, StringComparison.Ordinal))
		{
			return true;
		}
		return string.Equals(NormalizeWhitespace(a), NormalizeWhitespace(b), StringComparison.Ordinal);
	}

	internal static bool SrcEquivalentShared(string a, string b)
	{
		return SrcEquivalent(a, b);
	}

	internal static bool IsHexColorValue(string s)
	{
		if (string.IsNullOrEmpty(s) || s[0] != '#')
		{
			return false;
		}
		if (s.Length < 4 || s.Length > 9)
		{
			return false;
		}
		for (int i = 1; i < s.Length; i++)
		{
			char c = s[i];
			if ((c < '0' || c > '9') && (c < 'a' || c > 'f') && (c < 'A' || c > 'F'))
			{
				return false;
			}
		}
		return true;
	}

	private static bool TokenField(JToken t, string key, out string src, out string zh)
	{
		src = key;
		zh = null;
		if (t is JObject jObject)
		{
			src = ((string?)jObject["src"]) ?? key;
			zh = (string?)jObject["zh"];
			return true;
		}
		if (t is JValue { Type: JTokenType.String } jValue)
		{
			zh = jValue.ToString();
			return true;
		}
		return false;
	}

	public static int CarryOverTokens(JObject doc, JObject official)
	{
		if (doc == null || official == null)
		{
			return 0;
		}
		if ((int?)(official["meta"] as JObject)?["schema"] != 4)
		{
			return 0;
		}
		JObject jObject = doc["tokens"] as JObject;
		JObject jObject2 = official["tokens"] as JObject;
		if (jObject == null || jObject2 == null)
		{
			return 0;
		}
		int num = 0;
		foreach (KeyValuePair<string, JToken> item in jObject)
		{
			if (TokenField(item.Value, item.Key, out var src, out var zh) && string.IsNullOrEmpty(zh) && TokenField(jObject2[item.Key], item.Key, out var src2, out var zh2) && !string.IsNullOrEmpty(zh2) && (!(jObject2[item.Key] is JObject) || SrcEquivalent(src2, src)))
			{
				if (item.Value is JObject jObject3)
				{
					jObject3["zh"] = zh2;
				}
				else
				{
					jObject[item.Key] = new JObject
					{
						["src"] = src ?? src2,
						["zh"] = zh2
					};
				}
				num++;
			}
		}
		return num;
	}

	public static int UnionOfficial(JObject doc, JObject official, out string note)
	{
		note = "";
		if (doc == null || official == null)
		{
			return 0;
		}
		if ((int?)(official["meta"] as JObject)?["schema"] != 4)
		{
			return 0;
		}
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		int num4 = 0;
		int num5 = 0;
		int num6 = 0;
		int num7 = 0;
		int num8 = 0;
		if (doc["strings"] is JObject jObject && official["strings"] is JObject jObject2)
		{
			foreach (KeyValuePair<string, JToken> item in jObject2)
			{
				string text;
				string text2;
				if (item.Value is JObject jObject3)
				{
					text = ((string?)jObject3["src"]) ?? item.Key;
					text2 = (string?)jObject3["zh"];
				}
				else
				{
					text = item.Key;
					text2 = (item.Value as JValue)?.ToString();
				}
				if (string.IsNullOrEmpty(text) || string.IsNullOrEmpty(text2) || string.Equals(text, text2, StringComparison.Ordinal) || IsHexColorValue(text))
				{
					continue;
				}
				if (jObject[text] != null)
				{
					num4++;
					continue;
				}
				JToken jToken = jObject2[text];
				if (jToken != null)
				{
					string text3 = ((jToken is JObject jObject4) ? ((string?)jObject4["zh"]) : (jToken as JValue)?.ToString());
					if (!string.IsNullOrEmpty(text3))
					{
						text2 = text3;
					}
				}
				string text4;
				if (HasSlot(text))
				{
					text4 = "legacy-slot";
				}
				else
				{
					text4 = (FragmentLike(text) ? "legacy-frag" : "legacy");
				}
				jObject[text] = new JObject
				{
					["src"] = text,
					["zh"] = text2,
					["from"] = text4
				};
				if (text4 == "legacy-slot")
				{
					num2++;
				}
				else if (text4 == "legacy-frag")
				{
					num3++;
				}
				num++;
			}
		}
		JObject jObject5 = doc["objects"] as JObject;
		JObject jObject6 = official["objects"] as JObject;
		if (jObject5 != null && jObject6 != null)
		{
			if (jObject6["config_section"] is JObject jObject7)
			{
				JObject jObject8 = jObject5["config_section"] as JObject;
				if (jObject8 == null)
				{
					jObject8 = (JObject)(jObject5["config_section"] = new JObject());
				}
				foreach (KeyValuePair<string, JToken> item2 in jObject7)
				{
					if (jObject8[item2.Key] == null && item2.Value is JValue jValue && !string.IsNullOrEmpty(jValue.ToString()))
					{
						jObject8[item2.Key] = jValue.ToString();
						num6++;
					}
				}
			}
			if (jObject6["config"] is JObject jObject9)
			{
				JObject jObject10 = jObject5["config"] as JObject;
				if (jObject10 == null)
				{
					jObject10 = (JObject)(jObject5["config"] = new JObject());
				}
				foreach (KeyValuePair<string, JToken> item3 in jObject9)
				{
					if (jObject10[item3.Key] != null || !(item3.Value is JObject))
					{
						continue;
					}
					JObject jObject11 = (item3.Value as JObject).DeepClone() as JObject;
					foreach (KeyValuePair<string, JToken> item4 in jObject11)
					{
						if (item4.Key.StartsWith("value:", StringComparison.Ordinal))
						{
							string text5 = (string?)(item4.Value as JObject)?["src"];
							if (IsHexColorValue(text5 ?? item4.Key.Substring("value:".Length)))
							{
								jObject11[item4.Key] = new JObject
								{
									["src"] = text5 ?? item4.Key.Substring("value:".Length),
									["zh"] = ""
								};
							}
						}
					}
					jObject10[item3.Key] = jObject11;
					num5++;
				}
			}
		}
		if (official["tokens"] is JObject jObject12)
		{
			JObject jObject13 = doc["tokens"] as JObject;
			if (jObject13 == null)
			{
				jObject13 = (JObject)(doc["tokens"] = new JObject());
			}
			foreach (KeyValuePair<string, JToken> item5 in jObject12)
			{
				if (TokenField(item5.Value, item5.Key, out var src, out var zh) && !string.IsNullOrEmpty(zh))
				{
					JToken jToken5 = jObject13[item5.Key];
					if (jToken5 == null)
					{
						jObject13[item5.Key] = new JObject
						{
							["src"] = src ?? item5.Key,
							["zh"] = zh
						};
						num7++;
					}
					else if (jToken5 is JObject jObject14 && string.IsNullOrEmpty((string?)jObject14["zh"]) && SrcEquivalent(((string?)jObject14["src"]) ?? item5.Key, src))
					{
						jObject14["zh"] = zh;
						num8++;
					}
				}
			}
		}
		if (official["officialKeys"] is JArray jArray)
		{
			JArray jArray2 = doc["officialKeys"] as JArray;
			if (jArray2 == null)
			{
				jArray2 = (JArray)(doc["officialKeys"] = new JArray());
			}
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (JToken item6 in jArray2)
			{
				hashSet.Add((string?)item6);
			}
			foreach (JToken item7 in jArray)
			{
				string text6 = (string?)item7;
				if (!string.IsNullOrEmpty(text6) && hashSet.Add(text6))
				{
					jArray2.Add(text6);
				}
			}
		}
		int num9 = 0;
		int num10 = 0;
		int num11 = 0;
		int num12 = 0;
		if (official["patterns"] is JArray jArray3)
		{
			JArray jArray4 = doc["patterns"] as JArray;
			if (jArray4 == null)
			{
				jArray4 = (JArray)(doc["patterns"] = new JArray());
			}
			HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
			for (int i = 0; i < jArray4.Count; i++)
			{
				string text7 = PatternIdentityKey(jArray4[i] as JObject);
				if (text7 != null)
				{
					hashSet2.Add(text7);
				}
			}
			for (int j = 0; j < jArray3.Count; j++)
			{
				if (!(jArray3[j] is JObject jObject15) || string.IsNullOrEmpty((string?)jObject15["replacement"]))
				{
					continue;
				}
				string text8 = PatternIdentityKey(jObject15);
				if (text8 != null && hashSet2.Add(text8))
				{
					jArray4.Add(jObject15.DeepClone());
					num9++;
					if (jObject15["homes"] is JArray { Count: >0 })
					{
						num10++;
					}
					else if (!string.IsNullOrEmpty((string?)jObject15["pattern"]))
					{
						num11++;
					}
					else
					{
						num12++;
					}
				}
			}
		}
		int num13 = (official["patterns"] as JArray)?.Count ?? 0;
		int num14 = (doc["patterns"] as JArray)?.Count ?? 0;
		note = "并集(旧→新): strings +" + num + "（普通 " + (num - num2 - num3) + " / 含槽 " + num2 + " / 碎片 " + num3 + " / 已存在 " + num4 + "） | cfg +" + num5 + " | 节 +" + num6 + " | token +" + num7 + "（键在值空补值 " + num8 + "） | patterns +" + num9 + "（旧 " + num13 + " → 新 " + num14 + "；有家 " + num10 + " / 纯正则 " + num11 + " / 无家模板 " + num12 + " —— 无家条目并回＝保持现状，补 homes 是后续清理方向）";
		return num + num5 + num6 + num7 + num9;
	}

	private static string PatternIdentityKey(JObject o)
	{
		if (o == null)
		{
			return null;
		}
		string text = (string?)o["template"];
		if (!string.IsNullOrEmpty(text))
		{
			string text2 = ExportFilters.NormalizeTemplateKey(text);
			if (!string.IsNullOrEmpty(text2))
			{
				return "t|" + text2 + "|" + SlotSignature(text);
			}
			return "t|" + text + "|" + SlotSignature(text);
		}
		string text3 = (string?)o["pattern"];
		if (!string.IsNullOrEmpty(text3))
		{
			return "p|" + text3;
		}
		return null;
	}

	private static bool HasSlot(string s)
	{
		if (!string.IsNullOrEmpty(s))
		{
			return Regex.IsMatch(s, "\\{[0-9][^}]*\\}");
		}
		return false;
	}

	private static bool FragmentLike(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return true;
		}
		string text = s.Trim();
		if (text.Length == 0)
		{
			return true;
		}
		if (!string.Equals(s, text, StringComparison.Ordinal) && text.Length <= 30)
		{
			return true;
		}
		return Regex.IsMatch(text, "^(?:</?[A-Za-z][^>]*>|\\[[^\\]]*\\]|[-–—·•|:;,.…\\s])+$");
	}

	public static string Serialize(JObject root)
	{
		StringBuilder stringBuilder = new StringBuilder(1048576);
		WriteNode(root, 0, stringBuilder);
		stringBuilder.Append('\n');
		return stringBuilder.ToString();
	}

	private static void WriteNode(JToken v, int pad, StringBuilder sb)
	{
		if (!(v is JObject jObject))
		{
			if (v is JArray jArray)
			{
				if (jArray.Count == 0)
				{
					sb.Append("[]");
					return;
				}
				bool flag = true;
				foreach (JToken item in jArray)
				{
					if (item is JObject || item is JArray)
					{
						flag = false;
						break;
					}
				}
				if ((jArray.Count <= 8) & flag)
				{
					WriteCompact(jArray, sb);
				}
				else
				{
					WriteBlock(ItemLines(jArray, pad), pad, '[', ']', sb);
				}
			}
			else
			{
				sb.Append(Scalar(v));
			}
		}
		else if (jObject.Count == 0)
		{
			sb.Append("{}");
		}
		else if (jObject.Count <= 8 && IsFlat(jObject))
		{
			WriteCompact(jObject, sb);
		}
		else
		{
			WriteBlock(PropLines(jObject, pad), pad, '{', '}', sb);
		}
	}

	private static void WriteBlock(IEnumerable<string> lines, int pad, char open, char close, StringBuilder sb)
	{
		sb.Append(open);
		string value = new string(' ', pad + 2);
		bool flag = true;
		foreach (string line in lines)
		{
			if (!flag)
			{
				sb.Append(',');
			}
			flag = false;
			sb.Append('\n').Append(value).Append(line);
		}
		sb.Append('\n').Append(new string(' ', pad)).Append(close);
	}

	private static IEnumerable<string> PropLines(JObject o, int pad)
	{
		foreach (KeyValuePair<string, JToken> item in o)
		{
			yield return JTokenToKey(item.Key) + ": " + Child(item.Value, pad);
		}
	}

	private static IEnumerable<string> ItemLines(JArray a, int pad)
	{
		foreach (JToken item in a)
		{
			yield return Child(item, pad);
		}
	}

	private static string Child(JToken v, int pad)
	{
		StringBuilder stringBuilder = new StringBuilder();
		WriteNode(v, pad + 2, stringBuilder);
		return stringBuilder.ToString();
	}

	private static void WriteCompact(JObject o, StringBuilder sb)
	{
		sb.Append('{');
		bool flag = true;
		foreach (KeyValuePair<string, JToken> item in o)
		{
			if (!flag)
			{
				sb.Append(',');
			}
			flag = false;
			sb.Append(JTokenToKey(item.Key)).Append(": ").Append(Scalar(item.Value));
		}
		sb.Append('}');
	}

	private static void WriteCompact(JArray a, StringBuilder sb)
	{
		sb.Append('[');
		bool flag = true;
		foreach (JToken item in a)
		{
			if (!flag)
			{
				sb.Append(',');
			}
			flag = false;
			sb.Append(Scalar(item));
		}
		sb.Append(']');
	}

	private static bool IsFlat(JObject o)
	{
		foreach (KeyValuePair<string, JToken> item in o)
		{
			if (item.Value is JObject || item.Value is JArray)
			{
				return false;
			}
		}
		return true;
	}

	private static string JTokenToKey(string key)
	{
		return JToken.FromObject(key).ToString(Formatting.None, Array.Empty<JsonConverter>());
	}

	private static string Scalar(JToken v)
	{
		if (v is JValue { Type: JTokenType.String } jValue)
		{
			return EscapeString((string?)(JToken?)jValue);
		}
		return v.ToString(Formatting.None, Array.Empty<JsonConverter>());
	}

	private static string EscapeString(string s)
	{
		StringBuilder stringBuilder = new StringBuilder(s.Length + 8);
		stringBuilder.Append('"');
		foreach (char c in s)
		{
			switch (c)
			{
			case '"':
				stringBuilder.Append("\\\"");
				continue;
			case '\\':
				stringBuilder.Append("\\\\");
				continue;
			case '\n':
				stringBuilder.Append("\\n");
				continue;
			case '\r':
				stringBuilder.Append("\\r");
				continue;
			case '\t':
				stringBuilder.Append("\\t");
				continue;
			case '\b':
				stringBuilder.Append("\\b");
				continue;
			case '\f':
				stringBuilder.Append("\\f");
				continue;
			}
			if (c < ' ')
			{
				StringBuilder stringBuilder2 = stringBuilder.Append("\\u");
				int num = c;
				stringBuilder2.Append(num.ToString("x4"));
			}
			else
			{
				stringBuilder.Append(c);
			}
		}
		stringBuilder.Append('"');
		return stringBuilder.ToString();
	}
}
