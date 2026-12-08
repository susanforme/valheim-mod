using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine.UI;

namespace ValheimCN;

internal static class ImmersiveTraderQuestText
{
    private const string PluginGuid = "p0kahontazz.immersivetrader";
    private const string QuestNamespace = "ImmersiveTrader.Quests.";
    private static Func<string, string> nativeTranslation;
    private static bool installAttempted;

    internal static void TryLateInstall()
    {
        if (installAttempted || !Chainloader.PluginInfos.TryGetValue(PluginGuid, out var plugin) || plugin.Instance == null)
            return;

        installAttempted = true;
        try
        {
            var assembly = plugin.Instance.GetType().Assembly;
            var translate = assembly.GetType("ImmersiveTrader.Tr")?.GetMethod("T", AccessTools.all);
            if (translate == null)
                return;

            nativeTranslation = (Func<string, string>)translate.CreateDelegate(typeof(Func<string, string>));
            var window = assembly.GetType(QuestNamespace + "QuestWindow");
            var hud = assembly.GetType(QuestNamespace + "QuestHud");
            var patch = new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateDisplayText));
            var harmony = ValheimCNPlugin.HarmonyInstance;
            foreach (string name in new[] { "AddRow", "ShowDetails", "ShowStrip", "ShowSteps", "ShowStory", "StoryPages" })
            {
                if (window != null && AccessTools.DeclaredMethod(window, name) is { } method)
                    harmony.Patch(method, transpiler: patch);
            }
            if (window != null && AccessTools.DeclaredMethod(window, "NameOf") is { } nameOf)
                harmony.Patch(nameOf, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName)));
            if (hud != null && AccessTools.DeclaredMethod(hud, "ShowGiver") is { } showGiver)
                harmony.Patch(showGiver, transpiler: patch);
        }
        catch (Exception ex)
        {
            ValheimCNPlugin.Warn("未能启用沉浸式商人任务日志汉化：" + ex.Message);
        }
    }

    private static IEnumerable<CodeInstruction> TranslateDisplayText(IEnumerable<CodeInstruction> instructions)
    {
        var textSetter = AccessTools.PropertySetter(typeof(Text), nameof(Text.text));
        var translatedSetter = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(SetText));
        var translate = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(Translate));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(textSetter))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = translatedSetter;
            }
            yield return instruction;

            // Translate catalog text before the window joins it with status, formatting and progress.
            if (instruction.opcode == OpCodes.Ldfld && instruction.operand is FieldInfo field &&
                field.FieldType == typeof(string) &&
                (field.DeclaringType?.FullName == QuestNamespace + "QuestDef" ||
                 field.DeclaringType?.FullName == QuestNamespace + "ObjectiveDef") &&
                field.Name is ("Title" or "Description" or "LockedText" or "ProgressText" or "CompleteText" or
                    "IntroVariant" or "LostText" or "LostEndText" or "Text" or "ReadTitle" or "ReadText" or
                    "Dialogue" or "Shout"))
                yield return new CodeInstruction(OpCodes.Call, translate);
        }
    }

    private static void SetText(Text label, string text) => label.text = Translate(text);

    private static void TranslateName(ref string __result) => __result = Translate(__result);

    private static string Translate(string text)
    {
        if (string.IsNullOrEmpty(text) || !LocEngine.ShouldTranslate())
            return text;

        var dictionary = LocEngine.Get(PluginGuid);
        return dictionary != null && dictionary.Active && dictionary.GlobalExact.TryGetValue(text, out string translated)
            ? translated
            : nativeTranslation(text);
    }
}
