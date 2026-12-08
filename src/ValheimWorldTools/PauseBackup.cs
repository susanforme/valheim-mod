using System;
using BepInEx.Configuration;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private ConfigEntry<int> automaticBackupMinutes;
    private ZNet backupSession;
    private long backupWorldId;
    private int backupInterval;
    private double nextBackup = double.PositiveInfinity;
    private bool sessionBackupRunning;

    private Menu pauseMenu;
    private Button pauseBackupButton;
    private string pauseBackupResult;
    private double pauseBackupResultUntil;

    private void InitializePauseBackup()
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
            return;

        automaticBackupMinutes = Config.Bind("备份", "自动备份间隔（分钟）", 0,
            "默认关闭。填 60 表示游玩时每小时备份一次，最多保留 3 份自动备份。");
        var addButton = new HarmonyMethod(typeof(BackupPlugin), nameof(AddPauseBackupButton)) { priority = Priority.Last };
        foreach (string name in new[] { "Start", nameof(Menu.Show) })
        {
            var target = AccessTools.Method(typeof(Menu), name);
            if (target != null)
                harmony.Patch(target, postfix: addButton);
        }
        var updateNavigation = AccessTools.Method(typeof(Menu), "UpdateNavigation");
        if (updateNavigation != null)
            harmony.Patch(updateNavigation, postfix:
                new HarmonyMethod(typeof(BackupPlugin), nameof(UpdatePauseNavigation)) { priority = Priority.Last });
    }

    private static void AddPauseBackupButton(Menu __instance)
    {
        var plugin = instance;
        var entries = __instance.menuEntriesParent ?? __instance.m_menuDialog?.Find("MenuEntries") as RectTransform;
        if (plugin == null || entries == null)
            return;

        if (plugin.pauseMenu != __instance || plugin.pauseBackupButton == null)
        {
            var template = entries.Find("Settings")?.GetComponent<Button>() ?? __instance.saveButton;
            if (template == null)
                return;

            plugin.RemovePauseBackupButton();
            var button = Instantiate(template, entries, false);
            button.name = "ValheimWorldTools_PauseButton";
            if (template.transform.parent == entries)
                button.transform.SetSiblingIndex(template.transform.GetSiblingIndex() + 1);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() =>
            {
                if (CanMaintainWorld())
                    plugin.OpenWorldTools();
                else
                    plugin.StartSessionBackup(false);
            });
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
        if (pauseBackupResult != null && now >= pauseBackupResultUntil)
        {
            pauseBackupResult = null;
            RefreshPauseBackupButton();
        }

        var net = ZNet.instance;
        if (net == null || Game.instance == null || Game.instance.IsShuttingDown() ||
            ZNet.GetConnectionStatus() != ZNet.ConnectionStatus.Connected || string.IsNullOrEmpty(net.GetWorldName()))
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
        pauseBackupResult = null;
        RefreshPauseBackupButton();
        if (worldToolsPanel)
        {
            worldOperationStatus = "正在保存并备份当前世界与角色…";
            RefreshWorldTools();
        }
        StartCoroutine(SessionBackup.Run(automatic, (message, success) =>
        {
            sessionBackupRunning = false;
            pauseBackupResult = success ? "备份完成" : "备份失败";
            pauseBackupResultUntil = Time.realtimeSinceStartupAsDouble + 4d;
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

        bool host = ZNet.instance != null && ZNet.instance.IsServer();
        string label = sessionBackupRunning ? "正在备份…" : host ? "世界维护 · 快捷命令" : pauseBackupResult ?? "立即备份";
        if (button.GetComponentInChildren<TMP_Text>(true) is TMP_Text tmp)
            tmp.text = label;
        else if (button.GetComponentInChildren<Text>(true) is Text text)
            text.text = label;
    }
}
