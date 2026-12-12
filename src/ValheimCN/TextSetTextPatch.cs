using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal static class TextSetTextPatch
{
	private sealed class LastText
	{
		public string Original;

		public string Translated;
	}

	private static readonly ConcurrentDictionary<Type, PropertyInfo> OptionTextProp = new ConcurrentDictionary<Type, PropertyInfo>();

	private static ConditionalWeakTable<object, LastText> LastTextCache = new ConditionalWeakTable<object, LastText>();

	internal static int Apply(Harmony harmony)
	{
		return 0 + Patch(harmony, typeof(Text), "UnityEngine.UI.Text") + Patch(harmony, typeof(TMP_Text), "TMPro.TMP_Text") + PatchSetText(harmony, typeof(TMP_Text)) + PatchDropdown(harmony, typeof(Dropdown), "UnityEngine.UI.Dropdown") + PatchDropdown(harmony, typeof(TMP_Dropdown), "TMPro.TMP_Dropdown");
	}

	private static int PatchDropdown(Harmony harmony, Type owner, string display)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.PropertySetter(owner, "options");
			if (methodInfo == null)
			{
				ValheimCNPlugin.Warn("未能定位 " + display + ".options 的赋值方法，该下拉框选项不会被汉化。");
				return 0;
			}
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(TextSetTextPatch), "OptionsPrefix"));
			ValheimCNPlugin.Log("已拦截 " + display + ".options 赋值（含其 AddOptions 路径）。");
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 " + display + ".options 失败：" + ex.Message);
			return 0;
		}
	}

	private static void OptionsPrefix(object value)
	{
		try
		{
			if (!(value is IEnumerable enumerable))
			{
				return;
			}
			foreach (object item in enumerable)
			{
				if (item == null)
				{
					continue;
				}
				Type type = item.GetType();
				PropertyInfo orAdd = OptionTextProp.GetOrAdd(type, (Type ty) =>
				{
					try
					{
						return AccessTools.Property(ty, "text");
					}
					catch
					{
						return (PropertyInfo)null;
					}
				});
				if (orAdd == null || !orAdd.CanRead || !orAdd.CanWrite)
				{
					continue;
				}
				string text = orAdd.GetValue(item, null) as string;
				if (!string.IsNullOrEmpty(text))
				{
					string text2 = LocEngine.SanitizeOutput(text, LocEngine.TranslateGlobalOnly(text));
					if (string.IsNullOrEmpty(text2) || text2 == text)
					{
						StringCapturer.Record(text, null);
					}
					else
					{
						orAdd.SetValue(item, text2, null);
					}
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static int Patch(Harmony harmony, Type owner, string display)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.PropertySetter(owner, "text");
			if (methodInfo == null)
			{
				ValheimCNPlugin.Warn("未能定位 " + display + ".text 的赋值方法，该类型文本不会被汉化。");
				return 0;
			}
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(TextSetTextPatch), "Prefix"));
			ValheimCNPlugin.Log("已拦截 " + display + ".text 赋值。");
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 " + display + ".text 失败：" + ex.Message);
			return 0;
		}
	}

	private static int PatchSetText(Harmony harmony, Type owner)
	{
		int num = 0;
		Type[][] array = new Type[3][]
		{
			new Type[1] { typeof(string) },
			new Type[2]
			{
				typeof(string),
				typeof(bool)
			},
			new Type[3]
			{
				typeof(string),
				typeof(bool),
				typeof(bool)
			}
		};
		bool[] array2 = new bool[3] { false, false, true };
		for (int i = 0; i < array.Length; i++)
		{
			try
			{
				MethodInfo methodInfo = owner.GetMethod("SetText", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, array[i], null);
				if (methodInfo == null)
				{
					if (array2[i])
					{
						ValheimCNPlugin.Log("SetText(" + Describe(array[i]) + ") 在本版 TMP 中不存在（IL 实证），跳过。");
					}
					else
					{
						ValheimCNPlugin.Warn("未能定位 TMPro.TMP_Text.SetText(" + Describe(array[i]) + ")，该重载文本不会被汉化。");
					}
				}
				else
				{
					harmony.Patch(methodInfo, new HarmonyMethod(typeof(TextSetTextPatch), "SetTextPrefix"));
					ValheimCNPlugin.Log("已拦截 TMPro.TMP_Text.SetText(" + Describe(array[i]) + ")。");
					num++;
				}
			}
			catch (Exception ex)
			{
				ValheimCNPlugin.Warn("拦截 TMPro.TMP_Text.SetText(" + Describe(array[i]) + ") 失败：" + ex.Message);
			}
		}
		try
		{
			MethodInfo methodInfo2 = AccessTools.Method(owner, "SetText", new Type[1] { typeof(StringBuilder) });
			if (methodInfo2 == null)
			{
				ValheimCNPlugin.Warn("未能定位 TMPro.TMP_Text.SetText(StringBuilder)，该重载文本不会被汉化。");
			}
			else
			{
				harmony.Patch(methodInfo2, new HarmonyMethod(typeof(TextSetTextPatch), "SetTextBuilderPrefix"));
				ValheimCNPlugin.Log("已拦截 TMPro.TMP_Text.SetText(StringBuilder)。");
				num++;
			}
		}
		catch (Exception ex2)
		{
			ValheimCNPlugin.Warn("拦截 TMPro.TMP_Text.SetText(StringBuilder) 失败：" + ex2.Message);
		}
		return num;
	}

	private static string Describe(Type[] types)
	{
		string text = string.Empty;
		for (int i = 0; i < types.Length; i++)
		{
			if (i > 0)
			{
				text += ", ";
			}
			text += types[i].Name;
		}
		return text;
	}

	internal static void ClearLastTextCache()
	{
		LastTextCache = new ConditionalWeakTable<object, LastText>();
	}

	private static bool TryGetLast(object inst, string value, out string translated)
	{
		translated = null;
		if (inst == null || value == null)
		{
			return false;
		}
		if (!LastTextCache.TryGetValue(inst, out var value2) || value2 == null)
		{
			return false;
		}
		if (!string.Equals(value2.Original, value, StringComparison.Ordinal))
		{
			return false;
		}
		translated = value2.Translated;
		return translated != null;
	}

	private static void RememberLast(object inst, string original, string translated)
	{
		if (inst != null)
		{
			LastTextCache.Remove(inst);
			LastTextCache.Add(inst, new LastText
			{
				Original = original,
				Translated = translated
			});
		}
	}

	private static void Prefix(object __instance, ref string value, MethodBase __originalMethod)
	{
		try
		{
			if (__instance == null || string.IsNullOrEmpty(value))
			{
				return;
			}
			Component host = __instance as Component;
			if (TryGetLast(__instance, value, out var translated))
			{
				value = LocEngine.FormatDisplayText(translated, LocEngine.SupportsRichText(host));
				return;
			}
			LocEngine.ObserveOutlet(host, TextApiPatches.FaceOf(__originalMethod));
			string text = LocEngine.SanitizeOutput(value, LocEngine.TranslateViaFaceTracked(value, host, TextApiPatches.FaceOf(__originalMethod), out var source));
			if (text == value)
				text = GameMenuDisplayText.Translate(value, host);
			if (text == value && (source == "miss" || source == "fallback"))
			{
				StringCapturer.Record(value, host, source);
			}
			RememberLast(__instance, value, text);
			value = LocEngine.FormatDisplayText(text, LocEngine.SupportsRichText(host));
		}
		catch (Exception)
		{
		}
	}

	private static void SetTextPrefix(object __instance, object[] __args, MethodBase __originalMethod)
	{
		try
		{
			if (__instance == null || __args == null || __args.Length == 0)
			{
				return;
			}
			string text = __args[0] as string;
			if (string.IsNullOrEmpty(text))
			{
				return;
			}
			Component host = __instance as Component;
			if (TryGetLast(__instance, text, out var translated))
			{
				__args[0] = LocEngine.FormatDisplayText(translated, LocEngine.SupportsRichText(host));
				return;
			}
			LocEngine.ObserveOutlet(host, TextApiPatches.FaceOf(__originalMethod));
			string text2 = LocEngine.SanitizeOutput(text, LocEngine.TranslateViaFaceTracked(text, host, TextApiPatches.FaceOf(__originalMethod), out var source));
			if (text2 == text)
				text2 = GameMenuDisplayText.Translate(text, host);
			if (text2 == text && (source == "miss" || source == "fallback"))
			{
				StringCapturer.Record(text, host, source);
			}
			RememberLast(__instance, text, text2);
			__args[0] = LocEngine.FormatDisplayText(text2, LocEngine.SupportsRichText(host));
		}
		catch (Exception)
		{
		}
	}

	private static void SetTextBuilderPrefix(object __instance, object[] __args)
	{
		try
		{
			if (__instance != null && __args != null && __args.Length != 0 && __args[0] is StringBuilder { Length: not 0 } stringBuilder)
			{
				string text = stringBuilder.ToString();
				Component host = __instance as Component;
				string source = "miss";
				if (!TryGetLast(__instance, text, out var translated))
				{
					translated = LocEngine.SanitizeOutput(text, LocEngine.TranslateTracked(text, host, out source));
					if (translated == text)
						translated = GameMenuDisplayText.Translate(text, host);
					RememberLast(__instance, text, translated);
				}
				if (translated == text && (source == "miss" || source == "fallback"))
				{
					StringCapturer.Record(text, host, source);
				}
				translated = LocEngine.FormatDisplayText(translated, LocEngine.SupportsRichText(host));
				if (!(translated == text))
				{
					__args[0] = new StringBuilder(translated);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
