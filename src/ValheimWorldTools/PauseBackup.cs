using System;
using System.Reflection;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private const string PauseButtonLabel = "世界维护 · 快捷命令";
    private static readonly FieldInfo PauseDialog = AccessTools.Field(typeof(Menu), "m_menuDialog");
    private static readonly FieldInfo PauseEntries = AccessTools.Field(typeof(Menu), "menuEntriesParent");

    private ConfigEntry<int> automaticBackupMinutes;
    private ZNet backupSession;
    private long backupWorldId;
    private int backupInterval;
    private double nextBackup = double.PositiveInfinity;
    private bool sessionBackupRunning;

    private Menu pauseMenu;
    private Button pauseBackupButton;

    private void InitializePauseBackup()
    {
        automaticBackupMinutes = Config.Bind("备份", "自动备份间隔（分钟）", 0,
            "默认关闭。填 60 表示游玩时每小时备份一次，最多保留 3 份自动备份。");
        harmony.Patch(AccessTools.Method(typeof(Menu), nameof(Menu.Show)), postfix:
            new HarmonyMethod(typeof(BackupPlugin), nameof(AddPauseBackupButton)) { priority = Priority.Last });
        if (AccessTools.Method(typeof(Menu), "UpdateNavigation") is { } navigation)
            harmony.Patch(navigation, postfix:
                new HarmonyMethod(typeof(BackupPlugin), nameof(UpdatePauseNavigation))
                {
                    priority = Priority.Last,
                    after = new[] { "_shudnal.ConfigurationManager" }
                });
    }

    private static void AddPauseBackupButton(Menu __instance)
    {
        var plugin = instance;
        if (plugin == null)
            return;

        var dialog = PauseDialog?.GetValue(__instance);
        var root = dialog as Transform ?? (dialog as GameObject)?.transform ?? __instance.transform;
        var entries = root.Find("MenuEntries") as RectTransform ?? PauseEntries?.GetValue(__instance) as RectTransform;
        if (entries == null)
        {
            foreach (var candidate in root.GetComponentsInChildren<RectTransform>(true))
            {
                if (candidate.name == "MenuEntries" && candidate.Find("Continue") != null)
                {
                    entries = candidate;
                    break;
                }
            }
        }
        if (entries == null)
            return;

        if (plugin.pauseMenu != __instance || plugin.pauseBackupButton == null ||
            plugin.pauseBackupButton.transform.parent != entries)
        {
            var continueEntry = entries.Find("Continue");
            var template = entries.Find("Settings")?.GetComponentInChildren<Button>(true) ??
                continueEntry?.GetComponentInChildren<Button>(true);
            if (template == null)
                return;

            plugin.RemovePauseBackupButton();
            var button = Instantiate(template, entries, false);
            button.name = "ValheimWorldTools_PauseButton";
            if (continueEntry != null)
                button.transform.SetSiblingIndex(continueEntry.GetSiblingIndex() + 1);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(plugin.OpenWorldTools);
            if (button.GetComponentInChildren<TMP_Text>(true) is TMP_Text tmp)
                tmp.text = PauseButtonLabel;
            else if (button.GetComponentInChildren<Text>(true) is Text text)
                text.text = PauseButtonLabel;
            plugin.pauseMenu = __instance;
            plugin.pauseBackupButton = button;
            button.gameObject.SetActive(true);
            LayoutRebuilder.MarkLayoutForRebuild(entries);
        }
        plugin.RefreshPauseBackupButton();
    }

    private static void UpdatePauseNavigation(Menu __instance)
    {
        var plugin = instance;
        if (plugin != null && plugin.pauseMenu == __instance)
            plugin.LinkPauseNavigation();
    }

    private void LinkPauseNavigation()
    {
        var button = pauseBackupButton;
        if (button == null || !button.IsActive() || !button.interactable)
            return;

        var entries = button.transform.parent;
        Button previous = null;
        for (int i = button.transform.GetSiblingIndex() - 1; i >= 0; i--)
        {
            var candidate = entries.GetChild(i).GetComponent<Button>();
            if (candidate != null && candidate.IsActive() && candidate.interactable &&
                candidate.navigation.mode == Navigation.Mode.Explicit)
            {
                previous = candidate;
                break;
            }
        }
        if (previous == null)
            return;

        var previousNavigation = previous.navigation;
        var next = previousNavigation.selectOnDown;
        if (next == button)
            return;
        UnlinkPauseNavigation();
        button.navigation = new Navigation
        {
            mode = Navigation.Mode.Explicit,
            selectOnUp = previous,
            selectOnDown = next
        };
        previousNavigation.selectOnDown = button;
        previous.navigation = previousNavigation;
        if (next != null)
        {
            var nextNavigation = next.navigation;
            nextNavigation.selectOnUp = button;
            next.navigation = nextNavigation;
        }
    }

    private void UnlinkPauseNavigation()
    {
        var button = pauseBackupButton;
        if (button == null)
            return;

        var previous = button.navigation.selectOnUp;
        var next = button.navigation.selectOnDown;
        if (previous != null && previous.navigation.selectOnDown == button)
        {
            var navigation = previous.navigation;
            navigation.selectOnDown = next;
            previous.navigation = navigation;
        }
        if (next != null && next.navigation.selectOnUp == button)
        {
            var navigation = next.navigation;
            navigation.selectOnUp = previous;
            next.navigation = navigation;
        }
        if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject)
            EventSystem.current.SetSelectedGameObject((next ?? previous)?.gameObject);
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    private void RemovePauseBackupButton()
    {
        if (pauseBackupButton != null)
        {
            UnlinkPauseNavigation();
            Destroy(pauseBackupButton.gameObject);
        }
        pauseBackupButton = null;
        pauseMenu = null;
    }

    private void UpdateAutomaticBackup()
    {
        if (automaticBackupMinutes == null)
            return;
        if (pauseBackupButton != null && pauseBackupButton.IsActive() &&
            pauseBackupButton.interactable != (!sessionBackupRunning && SessionBackup.CanBackup()))
            RefreshPauseBackupButton();

        double now = Time.realtimeSinceStartupAsDouble;
        var net = ZNet.instance;
        if (!SessionBackup.CanBackup() || string.IsNullOrEmpty(net.GetWorldName()))
        {
            backupSession = null;
            nextBackup = double.PositiveInfinity;
            return;
        }

        long worldId = net.GetWorldUID();
        int minutes = automaticBackupMinutes.Value;
        if (net != backupSession || worldId != backupWorldId || minutes != backupInterval)
        {
            backupSession = net;
            backupWorldId = worldId;
            backupInterval = minutes;
            nextBackup = double.PositiveInfinity;
        }
        if (minutes <= 0)
            return;

        if (double.IsPositiveInfinity(nextBackup) && SessionBackup.CanBackup())
            nextBackup = now + minutes * 60d;
        else if (now >= nextBackup && !sessionBackupRunning && !worldOperationRunning && SessionBackup.CanBackup())
        {
            nextBackup = now + minutes * 60d;
            StartSessionBackup(true);
        }
    }

    private void StartSessionBackup(bool automatic)
    {
        if (sessionBackupRunning || worldOperationRunning || !SessionBackup.CanBackup())
            return;

        sessionBackupRunning = true;
        RefreshPauseBackupButton();
        if (worldToolsPanel)
        {
            worldOperationStatus = CanMaintainWorld()
                ? "正在保存并备份当前世界与角色…"
                : "正在保存并备份当前角色…";
            RefreshWorldTools();
        }
        StartCoroutine(SessionBackup.Run(automatic, (message, success) =>
        {
            sessionBackupRunning = false;
            RefreshPauseBackupButton();
            if (success)
                Logger.LogInfo(message);
            else
                Logger.LogWarning(message);
            if (MessageHud.instance != null && SessionBackup.CanBackup())
                MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, message);
            if (!automatic && worldToolsPanel)
            {
                worldOperationStatus = message;
                RefreshWorldTools();
            }
        }));
    }

    private void RefreshPauseBackupButton()
    {
        var button = pauseBackupButton;
        if (button == null)
            return;

        bool available = !sessionBackupRunning && SessionBackup.CanBackup();
        if (!available && button.interactable)
            UnlinkPauseNavigation();
        button.interactable = available;
        if (button.interactable)
            LinkPauseNavigation();
    }
}
