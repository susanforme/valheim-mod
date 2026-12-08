using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace ValheimCN;

internal static class PointDirectBridge
{
	private static Harmony _harmony;

	private static bool _done;

	private static float _nextTry;

	private const float RetryGap = 2f;

	private const int MaxTries = 60;

	private const int MaxPoints = 120;

	private const float ReportAfterSec = 20f;

	private static readonly HashSet<string> Patched = new HashSet<string>(StringComparer.Ordinal);

	private static int _tries;

	private static int _patched;

	private static int _unresolved;

	private static int _skipped;

	private static int _candidates;

	private static int _pending;

	private static float _firstEvalAt;

	internal static void Install(Harmony harmony)
	{
		_harmony = harmony;
	}

	internal static void Tick()
	{
		if (_done || _harmony == null)
		{
			return;
		}
		if (ValheimCNPlugin.CfgPointDirect != null && !ValheimCNPlugin.CfgPointDirect.Value)
		{
			_done = true;
			ValheimCNPlugin.Log("[点直取] 已在配置里关闭（01 - 汉化范围 / 点级返回值直取）。");
			return;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup < _nextTry)
		{
			return;
		}
		_nextTry = realtimeSinceStartup + 2f;
		if (++_tries > 60)
		{
			_done = true;
			Report();
			return;
		}
		try
		{
			if (Run())
			{
				_done = true;
				Report();
				return;
			}
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("[点直取] 挂载异常（已忽略）：" + ex.Message);
		}
		if (_firstEvalAt > 0f && realtimeSinceStartup - _firstEvalAt >= 20f)
		{
			_done = true;
			Report();
		}
	}

	private static bool Run()
	{
		if (!DictionariesLoaded())
		{
			return false;
		}
		if (_firstEvalAt <= 0f)
		{
			_firstEvalAt = Time.realtimeSinceStartup;
		}
		List<string> list = CandidatePoints();
		_candidates = list.Count;
		if (list.Count == 0)
		{
			return true;
		}
		int num = 0;
		for (int i = 0; i < list.Count; i++)
		{
			if (_patched >= 120)
			{
				break;
			}
			string text = list[i];
			if (Patched.Contains(text))
			{
				continue;
			}
			if (!SplitPoint(text, out var typeName, out var methodName))
			{
				_skipped++;
				Patched.Add(text);
				continue;
			}
			if (!IsSafePoint(typeName, methodName))
			{
				_skipped++;
				Patched.Add(text);
				continue;
			}
			MethodInfo methodInfo = ResolveStringMethod(typeName, methodName);
			if (methodInfo == null)
			{
				num++;
				continue;
			}
			try
			{
				HarmonyMethod postfix = new HarmonyMethod(typeof(PointDirectBridge).GetMethod("Postfix", BindingFlags.Static | BindingFlags.NonPublic));
				_harmony.Patch(methodInfo, null, postfix);
				Patched.Add(text);
				_patched++;
			}
			catch (Exception)
			{
				_unresolved++;
				Patched.Add(text);
			}
		}
		_pending = num;
		if (num == 0)
		{
			return Patched.Count >= list.Count;
		}
		return false;
	}

	private static bool DictionariesLoaded()
	{
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		for (int i = 0; i < dictionaries.Count; i++)
		{
			if (dictionaries[i] != null && dictionaries[i].Active)
			{
				return true;
			}
		}
		return false;
	}

	private static List<string> CandidatePoints()
	{
		HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
		IList<ModDictionary> dictionaries = LocEngine.Dictionaries;
		for (int i = 0; i < dictionaries.Count; i++)
		{
			ModDictionary modDictionary = dictionaries[i];
			if (modDictionary != null && modDictionary.Active)
			{
				Collect(modDictionary.LocalRegexes, hashSet);
				Collect(modDictionary.GlobalRegexes, hashSet);
			}
		}
		List<string> list = new List<string>(hashSet);
		list.Sort(StringComparer.Ordinal);
		return list;
	}

	private static void Collect(List<RegexRule> rules, HashSet<string> set)
	{
		for (int i = 0; i < rules.Count; i++)
		{
			RegexRule regexRule = rules[i];
			if (regexRule.FragCapable || regexRule.SubCapable || regexRule.Homes == null || regexRule.Homes.Length == 0)
			{
				continue;
			}
			for (int j = 0; j < regexRule.Homes.Length; j++)
			{
				string text = regexRule.Homes[j];
				if (!string.IsNullOrEmpty(text) && text.StartsWith("method:", StringComparison.Ordinal))
				{
					set.Add(text.Substring(7));
				}
			}
		}
	}

	private static bool SplitPoint(string p, out string typeName, out string methodName)
	{
		typeName = null;
		methodName = null;
		int num = p.LastIndexOf('.');
		if (num <= 0 || num >= p.Length - 1)
		{
			return false;
		}
		typeName = p.Substring(0, num).Replace('/', '+');
		methodName = p.Substring(num + 1);
		return true;
	}

	private static bool IsSafePoint(string typeName, string methodName)
	{
		if (methodName.Length == 0 || methodName[0] == '<')
		{
			return false;
		}
		if (typeName.IndexOf("..cctor", StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		string text = typeName + "." + methodName;
		string[] array = new string[9] { "Dump", "Writer", "Report", "Profiler", "Log", "Debug", "Test", "Diag", "ToString" };
		for (int i = 0; i < array.Length; i++)
		{
			if (text.IndexOf(array[i], StringComparison.Ordinal) >= 0)
			{
				return false;
			}
		}
		return true;
	}

	private static MethodInfo ResolveStringMethod(string typeName, string methodName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type = null;
			try
			{
				type = assemblies[i].GetType(typeName, throwOnError: false);
			}
			catch (Exception)
			{
				continue;
			}
			if (type == null)
			{
				continue;
			}
			MethodInfo result = null;
			int num = 0;
			try
			{
				MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				for (int j = 0; j < methods.Length; j++)
				{
					if (string.Equals(methods[j].Name, methodName, StringComparison.Ordinal) && !(methods[j].ReturnType != typeof(string)))
					{
						result = methods[j];
						num++;
					}
				}
			}
			catch (Exception)
			{
				continue;
			}
			if (num == 1)
			{
				return result;
			}
			if (num > 1)
			{
				return null;
			}
		}
		return null;
	}

	private static void Postfix(ref string __result)
	{
		try
		{
			if (!string.IsNullOrEmpty(__result))
			{
				string text = LocEngine.TranslateAttributedOnly(__result);
				if (!string.IsNullOrEmpty(text) && !string.Equals(text, __result, StringComparison.Ordinal))
				{
					__result = text;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static void Report()
	{
		ValheimCNPlugin.Log("[点直取] 点级返回值通道：候选 " + _candidates + " 个点 / 已挂 " + _patched + " 个（跳过 " + _skipped + " / 挂载失败 " + _unresolved + " / 未定位 " + _pending + " / 尝试 " + _tries + " 轮）  —— 治「无字面量锚」的拼接方法（串层结构上无解）。");
	}
}
