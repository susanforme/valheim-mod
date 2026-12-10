using System;
using System.Linq;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private const string WorldTabTitle = "世界维护";
    private RectTransform worldSettingsPage;
    private Button worldSettingsBack;
    private Button worldSettingsOk;

    private static void AddWorldSettingsTab(Settings __instance)
    {
        var plugin = instance;
        if (plugin == null || !SessionBackup.CanBackup() || !Menu.IsActive())
            return;

        var tabs = __instance.GetComponentInChildren<TabHandler>();
        if (tabs == null)
            return;

        // This page runs actions. Keep it out of the game's list of pages to save or reset.
        var activeChanged = AccessTools.Field(typeof(TabHandler), nameof(TabHandler.ActiveTabChanged))?.GetValue(tabs) as Action<int>;
        var nativeOpen = activeChanged?.GetInvocationList().OfType<Action<int>>()
            .FirstOrDefault(handler => ReferenceEquals(handler.Target, __instance) ||
                handler.Method.DeclaringType?.DeclaringType == typeof(Settings));
        var template = tabs.m_tabs.FirstOrDefault(tab => tab.m_page != null && tab.m_button != null && tab.m_button.gameObject.activeSelf);
        if (nativeOpen == null || template == null)
        {
            plugin.Logger.LogWarning("无法在此版本的游戏设置中添加世界维护。");
            return;
        }

        var row = (RectTransform)template.m_button.transform.parent;
        var existing = tabs.m_tabs.Select(tab => tab.m_button)
            .Where(button => button != null && button.gameObject.activeSelf && button.transform.parent == row)
            .Select(button => (RectTransform)button.transform)
            .OrderBy(rect => rect.localPosition.x).ToArray();
        var button = Instantiate(template.m_button, row, false);
        button.name = "ValheimWorldTools_Tab";
        button.onClick = new Button.ButtonClickedEvent();
        button.interactable = true;
        button.transform.SetSiblingIndex(existing[existing.Length - 1].GetSiblingIndex() + 1);
        foreach (var behaviour in button.GetComponentsInChildren<MonoBehaviour>(true))
            if (behaviour != null && behaviour.GetType().Name is "Localize" or "UIGamePad" or "UITooltip" or "SettingsTooltip")
                DestroyImmediate(behaviour);
        if (button.transform.Find("KeyHint") is Transform clonedHint && clonedHint != null)
            DestroyImmediate(clonedHint.gameObject);
        if (existing[existing.Length - 1].Find("KeyHint") is Transform rightHint && rightHint != null)
            rightHint.SetParent(button.transform, false);
        if (button.transform.Find("Selected") is Transform selected && selected != null)
            selected.gameObject.SetActive(false);
        foreach (var label in button.GetComponentsInChildren<TMP_Text>(true))
            if (label.transform.parent.name != "KeyHint")
                label.text = WorldTabTitle;
        FitSettingsTabs(row, existing, (RectTransform)button.transform);

        var templatePage = template.m_page;
        var page = MakeRect(templatePage.parent, "ValheimWorldTools_SettingsPage");
        page.anchorMin = templatePage.anchorMin;
        page.anchorMax = templatePage.anchorMax;
        page.pivot = templatePage.pivot;
        page.sizeDelta = templatePage.sizeDelta;
        page.anchoredPosition = templatePage.anchoredPosition;
        page.localScale = templatePage.localScale;
        page.SetSiblingIndex(tabs.m_tabs.Where(tab => tab.m_page != null && tab.m_page.parent == page.parent)
            .Max(tab => tab.m_page.GetSiblingIndex()) + 1);
        page.gameObject.SetActive(false);
        plugin.worldSettingsPage = page;
        var backButton = AccessTools.Field(typeof(Settings), "m_backButton")?.GetValue(__instance) as Button;
        var okButton = AccessTools.Field(typeof(Settings), "m_okButton")?.GetValue(__instance) as Button;
        plugin.worldSettingsBack = backButton;
        plugin.worldSettingsOk = okButton;
        plugin.BuildWorldTools(page, template.m_button.GetComponentInChildren<TMP_Text>(true), okButton ?? backButton);

        var tab = new TabHandler.Tab { m_button = button, m_page = page, m_onClick = new UnityEvent() };
        tabs.m_tabs.Add(tab);
        tabs.ActiveTabChanged -= nativeOpen;
        tabs.ActiveTabChanged += index =>
        {
            if (ReferenceEquals(tabs.m_tabs[index], tab))
            {
                plugin.RefreshWorldTools();
                if (ZInput.IsGamepadActive())
                {
                    var target = plugin.worldActionButtons[plugin.worldAction];
                    EventSystem.current?.SetSelectedGameObject(target.interactable ? target.gameObject : backButton?.gameObject);
                }
                return;
            }
            nativeOpen(index);
        };
    }

    private static void LinkSettingsButton(Button button, Button target)
    {
        if (button == null)
            return;

        var navigation = button.navigation;
        navigation.selectOnUp = target != null && target.interactable ? target : null;
        button.navigation = navigation;
    }

    private static void FitSettingsTabs(RectTransform row, RectTransform[] existing, RectTransform added)
    {
        if (row.GetComponent<LayoutGroup>() == null)
        {
            var corners = new Vector3[4];
            existing[0].GetWorldCorners(corners);
            float left = row.InverseTransformPoint(corners[0]).x;
            existing[existing.Length - 1].GetWorldCorners(corners);
            float right = row.InverseTransformPoint(corners[2]).x;
            float width = (right - left) / (existing.Length + 1);
            if (width > 2f)
            {
                int index = 0;
                foreach (var rect in existing.Append(added))
                {
                    rect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width - 2f);
                    var position = rect.localPosition;
                    position.x = left + width * (index++ + rect.pivot.x);
                    rect.localPosition = position;
                }
            }
        }
        foreach (var rect in existing.Append(added))
            foreach (var label in rect.GetComponentsInChildren<TMP_Text>(true))
                if (label.transform.parent.name != "KeyHint")
                {
                    label.fontSizeMax = label.fontSize;
                    label.fontSizeMin = 11f;
                    label.enableAutoSizing = true;
                    label.textWrappingMode = TextWrappingModes.NoWrap;
                }
    }
}
