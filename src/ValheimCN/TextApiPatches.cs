using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using System.Text;
using HarmonyLib;
using TMPro;
using UnityEngine;

namespace ValheimCN;

internal static class TextApiPatches
{
	private static Action<Localization, TMP_Text> removeTooltipTextFromCache;
	private static readonly ConditionalWeakTable<string, string> ConsoleDisplayLines = new();

	internal static int Apply(Harmony harmony)
	{
		int num = 0;
		num += PatchTextMesh(harmony);
		num += PatchGameUi(harmony);
		num += PatchTooltipLabels(harmony);
		num += PatchConsoleOutput(harmony);
		ValheimCNPlugin.Log("读端 hook 补全（world3d + game_ui）：新增 " + num + " 个拦截点。");
		return num;
	}

	private static int PatchTextMesh(Harmony harmony)
	{
		try
		{
			MethodInfo methodInfo = AccessTools.PropertySetter(typeof(TextMesh), "text");
			if (methodInfo == null)
			{
				ValheimCNPlugin.Warn("未能定位 UnityEngine.TextMesh.text 的赋值方法，3D 世界文字不会被汉化。");
				return 0;
			}
			harmony.Patch(methodInfo, new HarmonyMethod(typeof(TextApiPatches), "World3DPrefix"));
			ValheimCNPlugin.Log("已拦截 UnityEngine.TextMesh.text 赋值（3D 世界文字出口）。");
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("拦截 UnityEngine.TextMesh.text 失败：" + ex.Message);
			return 0;
		}
	}

	private static void World3DPrefix(object __instance, ref string value, MethodBase __originalMethod)
	{
		try
		{
			if (__instance != null && !string.IsNullOrEmpty(value))
			{
				Component host = __instance as Component;
				string text = LocEngine.SanitizeOutput(value, LocEngine.TranslateViaFaceTracked(value, host, FaceOf(__originalMethod), out var source));
				if (source == "miss" || source == "fallback")
				{
					StringCapturer.Record(value, host, source);
				}
				value = LocEngine.FormatDisplayText(text, LocEngine.SupportsRichText(host));
			}
		}
		catch (Exception)
		{
		}
	}

	private static int PatchGameUi(Harmony harmony)
	{
		return 0 + PatchAllOverloads(harmony, "MessageHud", "ShowMessage") + PatchAllOverloads(harmony, "MessageHud", "MessageAll") + PatchAllOverloads(harmony, "MessageHud", "QueueUnlockMsg") + PatchAllOverloads(harmony, "MessageHud", "ShowBiomeFoundMsg") + PatchAllOverloads(harmony, "UITooltip", "Set");
	}

	private static int PatchConsoleOutput(Harmony harmony)
	{
		var addString = AccessTools.DeclaredMethod(typeof(Terminal), nameof(Terminal.AddString), new[] { typeof(string) });
		var updateChat = AccessTools.DeclaredMethod(typeof(Terminal), "UpdateChat");
		if (addString == null || updateChat == null)
			return 0;
		try
		{
			harmony.Patch(updateChat, transpiler: new HarmonyMethod(typeof(TextApiPatches), nameof(UseTranslatedConsoleLines)));
			harmony.Patch(addString, prefix: new HarmonyMethod(typeof(TextApiPatches), nameof(CacheConsoleLine)));
			return 2;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("游戏控制台输出汉化未启用：" + ex.Message);
			return 0;
		}
	}

	private static IEnumerable<CodeInstruction> UseTranslatedConsoleLines(IEnumerable<CodeInstruction> instructions)
	{
		var append = AccessTools.Method(typeof(StringBuilder), nameof(StringBuilder.Append), new[] { typeof(string) });
		var display = AccessTools.DeclaredMethod(typeof(TextApiPatches), nameof(DisplayConsoleLine));
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(append))
			{
				// World operations remove progress lines from the buffer by their original text.
				yield return new CodeInstruction(OpCodes.Ldarg_0).MoveLabelsFrom(instruction).MoveBlocksFrom(instruction);
				yield return new CodeInstruction(OpCodes.Call, display);
			}
			yield return instruction;
		}
	}

	private static void CacheConsoleLine(Terminal __instance, string __0)
	{
		if (__instance is not global::Console || string.IsNullOrEmpty(__0))
			return;
		try
		{
			if (ConsoleDisplayLines.TryGetValue(__0, out _))
				return;
			string display = LocEngine.SanitizeOutput(__0, LocEngine.TranslateViaFace(__0, __instance, "api:Terminal.AddString"));
			RememberConsoleDisplay(__0, display == __0 ? GameMenuDisplayText.ConsoleLine(__0) : display);
		}
		catch
		{
		}
	}

	internal static void RememberConsoleDisplay(string text, string display)
	{
		if (display != text)
			ConsoleDisplayLines.GetValue(text, _ => display);
	}

	private static string DisplayConsoleLine(string text, Terminal terminal)
	{
		return terminal is global::Console && text != null && ConsoleDisplayLines.TryGetValue(text, out var display) &&
			LocEngine.ShouldTranslate() ? display : text;
	}

	private static int PatchTooltipLabels(Harmony harmony)
	{
		var type = FindGameType("UITooltip");
		if (type == null)
			return 0;
		var update = AccessTools.DeclaredMethod(type, "UpdateTextElements");
		var remove = AccessTools.Method(typeof(Localization), "RemoveTextFromCache", new[] { typeof(TMP_Text) });
		if (update == null || remove == null)
			return 0;
		try
		{
			removeTooltipTextFromCache = (Action<Localization, TMP_Text>)remove.CreateDelegate(typeof(Action<Localization, TMP_Text>));
			harmony.Patch(update, transpiler: new HarmonyMethod(typeof(TextApiPatches), nameof(UseDynamicTooltipLabels)));
			return 1;
		}
		catch (Exception ex)
		{
			ValheimCNPlugin.Warn("未能保护动态悬停提示：" + ex.Message);
			return 0;
		}
	}

	private static IEnumerable<CodeInstruction> UseDynamicTooltipLabels(IEnumerable<CodeInstruction> instructions)
	{
		var setter = AccessTools.PropertySetter(typeof(TMP_Text), nameof(TMP_Text.text));
		var dynamicSetter = AccessTools.Method(typeof(TextApiPatches), nameof(SetTooltipLabel));
		foreach (var instruction in instructions)
		{
			if (instruction.Calls(setter))
			{
				instruction.opcode = OpCodes.Call;
				instruction.operand = dynamicSetter;
			}
			yield return instruction;
		}
	}

	private static void SetTooltipLabel(TMP_Text label, string text)
	{
		label.text = text;
		// The tooltip owns these labels. A localization refresh must not restore the prefab text.
		if (Localization.instance is { } localization)
			removeTooltipTextFromCache(localization, label);
	}

	private static int PatchAllOverloads(Harmony harmony, string typeName, string methodName)
	{
		int num = 0;
		try
		{
			Type type = FindGameType(typeName);
			if (type == null)
			{
				ValheimCNPlugin.Warn("未能解析游戏类型 " + typeName + "（" + methodName + " 不会被汉化）。");
				return 0;
			}
			MethodInfo[] methods = type.GetMethods(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
			foreach (MethodInfo methodInfo in methods)
			{
				if (methodInfo.Name != methodName)
				{
					continue;
				}
				bool flag = false;
				ParameterInfo[] parameters = methodInfo.GetParameters();
				for (int j = 0; j < parameters.Length; j++)
				{
					if (parameters[j].ParameterType == typeof(string))
					{
						flag = true;
						break;
					}
				}
				if (flag)
				{
					try
					{
						harmony.Patch(methodInfo, new HarmonyMethod(typeof(TextApiPatches), "ArgsPrefix"));
						num++;
					}
					catch (Exception ex)
					{
						ValheimCNPlugin.Warn("挂 " + typeName + "." + methodName + " 失败：" + ex.Message);
					}
				}
			}
			if (num > 0)
			{
				ValheimCNPlugin.Log("已拦截 " + typeName + "." + methodName + "（" + num + " 个重载）。");
			}
		}
		catch (Exception ex2)
		{
			ValheimCNPlugin.Warn("处理 " + typeName + "." + methodName + " 失败：" + ex2.Message);
		}
		return num;
	}

	internal static void ArgsPrefix(object __instance, object[] __args, MethodBase __originalMethod)
	{
		try
		{
			if (__args == null || __args.Length == 0)
			{
				return;
			}
			Component host = __instance as Component;
			string face = FaceOf(__originalMethod);
			LocEngine.ObserveOutlet(host, face);
			for (int i = 0; i < __args.Length; i++)
			{
				string text = __args[i] as string;
				if (!string.IsNullOrEmpty(text))
				{
					string display = text;
					if (face == "api:MessageHud.ShowMessage" && LocEngine.ShouldTranslate() &&
						Localization.instance is { } localization)
						display = SkillHudText.Translate(text, localization.Localize);

					string text2 = LocEngine.SanitizeOutput(display, LocEngine.TranslateViaFaceTracked(display, host, face, out var source));
					if (source == "miss" || source == "fallback")
					{
						StringCapturer.Record(text, host, source);
					}
					if (text2 != text)
					{
						__args[i] = text2;
					}
					if (face != "api:UITooltip.Set")
						break;
				}
			}
		}
		catch (Exception)
		{
		}
	}

	private static readonly ConditionalWeakTable<MethodBase, string> Faces = new();

	internal static string FaceOf(MethodBase m)
	{
		if (m == null || m.DeclaringType == null) return null;
		return Faces.GetValue(m, static method =>
		{
			string name = method.DeclaringType.Name;
			return string.IsNullOrEmpty(name) ? null : "api:" + name + "." + method.Name;
		});
	}

	private static Type FindGameType(string name)
	{
		return GameTypes.Find(name);
	}
}
