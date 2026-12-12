using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimCN;

internal static class ImmersiveTraderQuestText
{
    private const string PluginGuid = "p0kahontazz.immersivetrader";
    private const string QuestNamespace = "ImmersiveTrader.Quests.";
    private const string TraderDefinitionType = "ImmersiveTrader.Models.TraderDefinition";
    private const string ActivityDefinitionType = "ImmersiveTrader.Models.TraderActivityDefinition";
    private static Func<string, string> nativeTranslation;
    private static Func<string, string> translateFormattedText;
    private static Func<RectTransform> getQuestRoot;
    private static RectTransform questRoot;
    private static Transform questContent;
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
            var received = AccessTools.DeclaredMethod(translate.DeclaringType, "Received");
            if (received != null)
                translateFormattedText = (Func<string, string>)received.CreateDelegate(typeof(Func<string, string>));
            var window = assembly.GetType(QuestNamespace + "QuestWindow");
            var hud = assembly.GetType(QuestNamespace + "QuestHud");
            var patch = new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateDisplayText));
            var harmony = ValheimCNPlugin.HarmonyInstance;
            if (assembly.GetType("HypnoCode.HubSettings") is { } hub && AccessTools.DeclaredMethod(hub, "SetText") is { } setText)
                harmony.Patch(setText, prefix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateHubText)));
            if (assembly.GetType("HypnoCode.HubSettingsPage") is { } page)
            {
                if (AccessTools.DeclaredMethod(page, "Label") is { } label)
                    harmony.Patch(label, prefix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateHubText)));
                if (AccessTools.DeclaredMethod(page, "Row") is { } row)
                    harmony.Patch(row, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateHubRow)));
                var displayValue = new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName));
                if (AccessTools.DeclaredMethod(page, "KeyName") is { } keyName)
                    harmony.Patch(keyName, postfix: displayValue);
                var stepValue = new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateHubStepValue));
                foreach (var nested in page.GetNestedTypes(BindingFlags.NonPublic))
                {
                    foreach (var method in AccessTools.GetDeclaredMethods(nested))
                    {
                        if (method.Name.StartsWith("<Steps>g__Shown|", StringComparison.Ordinal) &&
                            AccessTools.DeclaredField(nested, "entry")?.FieldType == typeof(ConfigEntryBase))
                            harmony.Patch(method, postfix: stepValue);
                    }
                }
            }
            harmony.Patch(translate, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateNativeFallback)));
            if (assembly.GetType("ImmersiveTrader.TreasureRegistry") is { } cargo &&
                AccessTools.DeclaredMethod(cargo, "Register") is { } register)
                harmony.Patch(register, transpiler: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateTraderNames)));
            if (assembly.GetType("ImmersiveTrader.ShipUpgrades") is { } ships)
            {
                foreach (var nested in ships.GetNestedTypes(BindingFlags.NonPublic))
                    foreach (var method in AccessTools.GetDeclaredMethods(nested))
                        if (method.Name.StartsWith("<TraderNames>", StringComparison.Ordinal) && method.ReturnType == typeof(string))
                            harmony.Patch(method, transpiler: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateTraderNames)));
            }
            foreach (string name in new[] { "AddRow", "ShowDetails", "ShowStrip", "ShowSteps", "ShowStory", "StoryPages",
                "RefreshPage", "RefreshDungeons", "ShowLog", "RefreshContracts", "AddContractRow", "ContractCancel" })
            {
                if (window != null && AccessTools.DeclaredMethod(window, name) is { } method)
                    harmony.Patch(method, transpiler: patch);
            }
            if (window != null && AccessTools.DeclaredMethod(window, "NameOf") is { } nameOf)
                harmony.Patch(nameOf, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName)));
            if (hud != null && AccessTools.DeclaredMethod(hud, "ShowGiver") is { } showGiver)
                harmony.Patch(showGiver, transpiler: patch);
            if (hud != null && AccessTools.DeclaredMethod(hud, "AppendQuest") is { } appendQuest)
                harmony.Patch(appendQuest, transpiler: patch);
            if (hud != null && AccessTools.DeclaredMethod(hud, "TaskEntries") is { } taskEntries)
                harmony.Patch(taskEntries, transpiler: patch);
            if (assembly.GetType(QuestNamespace + "QuestObjectives") is { } objectives &&
                AccessTools.DeclaredMethod(objectives, "TextOf") is { } textOf)
                harmony.Patch(textOf, transpiler: patch, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName)));
            if (assembly.GetType("ImmersiveTrader.ContractTargetNames") is { } targets &&
                AccessTools.DeclaredMethod(targets, "DisplayName") is { } displayName)
                harmony.Patch(displayName, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName)));
            foreach (string component in new[] { "TraderNpc", "TraderNoticeBoard", "TraderCaravan" })
            {
                if (assembly.GetType("ImmersiveTrader.Components." + component) is not { } hoverable)
                    continue;
                if (AccessTools.DeclaredMethod(hoverable, "GetHoverText") is { } hoverText)
                    harmony.Patch(hoverText, transpiler: patch);
                if (component == "TraderNpc" && AccessTools.DeclaredMethod(hoverable, "GetHoverName") is { } hoverName)
                    harmony.Patch(hoverName, postfix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(TranslateName)));
            }
            if (window != null)
                InstallQuestRendering(harmony, window);
        }
        catch (Exception ex)
        {
            ValheimCNPlugin.Warn("未能启用沉浸式商人界面汉化：" + ex.Message);
        }
    }

    private static void InstallQuestRendering(Harmony harmony, Type window)
    {
        var rootGetter = AccessTools.PropertyGetter(window, "Root");
        if (rootGetter == null || rootGetter.ReturnType != typeof(RectTransform) ||
            AccessTools.DeclaredMethod(window, "Refresh") is not { } refresh)
            return;

        getQuestRoot = (Func<RectTransform>)rootGetter.CreateDelegate(typeof(Func<RectTransform>));
        harmony.Patch(refresh, prefix: new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(RememberQuestWindow)));
        harmony.Patch(AccessTools.PropertySetter(typeof(Text), nameof(Text.text)), postfix:
            new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(UseQuestChineseFont)));
        harmony.Patch(AccessTools.PropertyGetter(typeof(Text), nameof(Text.pixelsPerUnit)), postfix:
            new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(MatchQuestTextDensity)));
        harmony.Patch(AccessTools.Method(typeof(Graphic), nameof(Graphic.PixelAdjustPoint)), postfix:
            new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(AlignQuestText)));
        harmony.Patch(AccessTools.Method(typeof(Graphic), nameof(Graphic.GetPixelAdjustedRect)), postfix:
            new HarmonyMethod(typeof(ImmersiveTraderQuestText), nameof(AlignQuestImage)));
    }

    private static void RememberQuestWindow()
    {
        var root = getQuestRoot();
        if (questRoot == root)
            return;

        questRoot = root;
        questContent = questRoot != null ? questRoot.Find("Content") : null;
        if (questContent != null)
            foreach (var label in questContent.GetComponentsInChildren<Text>(true))
                UseQuestChineseFont(label);
    }

    private static bool IsQuestContent(Transform transform) => questContent != null &&
        questContent.gameObject.activeInHierarchy && transform.IsChildOf(questContent);

    private static void UseQuestChineseFont(Text __instance)
    {
        if (!IsQuestContent(__instance.transform) || !LocalizeCapture.ContainsCJK(__instance.text))
            return;

        // The native quest font is selected by testing Latin letters only.
        if (__instance.font != null && __instance.font.HasCharacter('任'))
            return;
        var font = UICore.GetFont();
        if (font != null && font.HasCharacter('任'))
            __instance.font = font;
    }

    private static void MatchQuestTextDensity(Text __instance, ref float __result)
    {
        if (!IsQuestContent(__instance.transform) || __instance.font == null || !__instance.font.dynamic)
            return;

        var canvas = __instance.canvas;
        if (canvas == null || canvas.renderMode == RenderMode.WorldSpace)
            return;

        float canvasScale = Mathf.Abs(canvas.transform.lossyScale.y);
        if (canvasScale > 0.001f)
        {
            // QuestWindow scales its panel to match the inventory canvas at 0.5–4 times the host canvas.
            float relativeScale = Mathf.Abs(__instance.transform.lossyScale.y) / canvasScale;
            __result *= Mathf.Clamp(relativeScale, 0.5f, 4f);
        }
    }

    private static void AlignQuestText(Graphic __instance, Vector2 __0, ref Vector2 __result)
    {
        if (__instance is not Text || !IsQuestContent(__instance.transform))
            return;

        var canvas = __instance.canvas;
        if (canvas != null && canvas.renderMode != RenderMode.WorldSpace && !canvas.pixelPerfect && canvas.scaleFactor > 0f)
            __result = RectTransformUtility.PixelAdjustPoint(__0, __instance.transform, canvas);
    }

    private static void AlignQuestImage(Graphic __instance, ref Rect __result)
    {
        if (questContent == null || !questContent.gameObject.activeInHierarchy || __instance is not Image ||
            (__instance.transform != questRoot && !__instance.transform.IsChildOf(questContent)))
            return;

        var canvas = __instance.canvas;
        if (canvas != null && canvas.renderMode != RenderMode.WorldSpace && !canvas.pixelPerfect && canvas.scaleFactor > 0f)
            __result = RectTransformUtility.PixelAdjustRect(__instance.rectTransform, canvas);
    }

    private static IEnumerable<CodeInstruction> TranslateDisplayText(IEnumerable<CodeInstruction> instructions)
    {
        var textSetter = AccessTools.PropertySetter(typeof(Text), nameof(Text.text));
        var translatedSetter = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(SetText));
        var translate = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(Translate));
        var translateActivity = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(TranslateActivityTitle));
        foreach (var instruction in instructions)
        {
            if (instruction.Calls(textSetter))
            {
                instruction.opcode = OpCodes.Call;
                instruction.operand = translatedSetter;
            }
            yield return instruction;

            // Translate catalog text before the window joins it with status, formatting and progress.
            if (instruction.operand is FieldInfo field && field.FieldType == typeof(string) &&
                ((instruction.opcode == OpCodes.Ldfld &&
                  (field.DeclaringType?.FullName == QuestNamespace + "QuestDef" ||
                   field.DeclaringType?.FullName == QuestNamespace + "ObjectiveDef") &&
                  field.Name is ("Title" or "Description" or "LockedText" or "ProgressText" or "CompleteText" or
                      "IntroVariant" or "LostText" or "LostEndText" or "Text" or "ReadTitle" or "ReadText" or
                      "Dialogue" or "Shout")) ||
                 (instruction.opcode == OpCodes.Ldsfld && field.DeclaringType?.FullName == QuestNamespace + "QuestWindow" &&
                  field.Name == "traderName")))
                yield return new CodeInstruction(OpCodes.Call, translate);
            if (instruction.operand is MethodInfo getter && (instruction.opcode == OpCodes.Call || instruction.opcode == OpCodes.Callvirt))
            {
                if (getter.DeclaringType?.FullName == TraderDefinitionType && getter.Name == "get_Name")
                    yield return new CodeInstruction(OpCodes.Call, translate);
                if (getter.DeclaringType?.FullName == ActivityDefinitionType && getter.Name == "get_Title")
                    yield return new CodeInstruction(OpCodes.Call, translateActivity);
            }
        }
    }

    private static void SetText(Text label, string text) => label.text = Translate(text);

    // Both the cargo origin and sail instructor list read the raw trader name before formatting.
    private static IEnumerable<CodeInstruction> TranslateTraderNames(IEnumerable<CodeInstruction> instructions)
    {
        var translate = AccessTools.Method(typeof(ImmersiveTraderQuestText), nameof(Translate));
        foreach (var instruction in instructions)
        {
            yield return instruction;
            if (instruction.opcode == OpCodes.Callvirt && instruction.operand is MethodInfo getter &&
                getter.DeclaringType?.FullName == TraderDefinitionType && getter.Name == "get_Name")
                yield return new CodeInstruction(OpCodes.Call, translate);
        }
    }

    private static void TranslateName(ref string __result) => __result = Translate(__result);

    private static string TranslateActivityTitle(string title)
    {
        title = Translate(title);
        // Native hunting titles can be cached with their English format before translation is available.
        return LocEngine.ShouldTranslate() && !string.IsNullOrEmpty(title) && !LocalizeCapture.ContainsCJK(title)
            ? translateFormattedText?.Invoke(title) ?? title
            : title;
    }

    private static void TranslateHubText(ref string __1)
    {
        if (LocEngine.ShouldTranslate() && !string.IsNullOrEmpty(__1))
            __1 = LocEngine.ConfigSection(PluginGuid, __1) ?? Translate(__1);
    }

    private static void TranslateHubStepValue(ConfigEntryBase ___entry, ref string __result)
    {
        if (!LocEngine.ShouldTranslate() || string.IsNullOrEmpty(__result))
            return;

        var definition = ___entry.Definition;
        __result = LocEngine.ConfigValueAtPath(PluginGuid, definition.Section, definition.Key, __result)
            ?? Translate(__result);
    }

    private static void TranslateHubRow(RectTransform __0, ConfigEntryBase __1, object[] __2)
    {
        if (!LocEngine.ShouldTranslate() || __0.childCount == 0 || __2[0] as string != PluginGuid)
            return;

        var definition = __1.Definition;
        var row = __0.GetChild(__0.childCount - 1);
        if (row.name != "Row " + definition.Key || row.childCount < 2)
            return;

        var name = row.GetChild(0).GetComponent<TMP_Text>();
        var description = row.GetChild(1).GetComponent<TMP_Text>();
        if (name != null && LocEngine.ConfigNameAtPath(PluginGuid, definition.Section, definition.Key) is { } translatedName)
            name.text = translatedName;
        if (description == null || __1.Description?.Description is not { Length: > 0 } source ||
            !description.text.StartsWith(source, StringComparison.Ordinal))
            return;

        string translated = LocEngine.ConfigDescriptionAtPath(PluginGuid, definition.Section, definition.Key) ?? Translate(source);
        string notes = description.text.Substring(source.Length);
        description.text = notes.Length == 0 ? translated : translated + " " + Translate(notes.Trim());
    }

    private static void TranslateNativeFallback(string __0, ref string __result)
    {
        if (string.IsNullOrEmpty(__0) || string.IsNullOrEmpty(__result) || !LocEngine.ShouldTranslate())
            return;

        if (__0 == __result)
            __result = FindDictionaryText(__0) ?? __result;
        // The native Chinese quest dialogue spells two names differently from its own NPC catalog.
        else if (__result.IndexOf("米德卡", StringComparison.Ordinal) >= 0 || __result.IndexOf("特罗尔达德", StringComparison.Ordinal) >= 0)
            __result = __result.Replace("米德卡", "米基").Replace("特罗尔达德", "特罗达德");
    }

    private static string Translate(string text)
    {
        if (string.IsNullOrEmpty(text) || !LocEngine.ShouldTranslate())
            return text;

        return FindDictionaryText(text) ?? nativeTranslation(text);
    }

    private static string FindDictionaryText(string text)
    {
        var dictionary = LocEngine.Get(PluginGuid);
        return dictionary != null && dictionary.Active && dictionary.GlobalExact.TryGetValue(text, out string translated)
            ? translated : null;
    }
}
