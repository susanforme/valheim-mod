using System;
using BepInEx.Configuration;
using UnityEngine;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private ConfigEntry<int> automaticBackupMinutes;
    private ZNet backupSession;
    private long backupWorldId;
    private int backupInterval;
    private double nextBackup = double.PositiveInfinity;
    private bool sessionBackupRunning;

    private void InitializeAutomaticBackup()
    {
        automaticBackupMinutes = Config.Bind("备份", "自动备份间隔（分钟）", 0,
            "默认关闭。填 60 表示游玩时每小时备份一次，最多保留 3 份自动备份。");
    }

    private void UpdateAutomaticBackup()
    {
        if (automaticBackupMinutes == null)
            return;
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

        SyncWorldToolsSession();
        sessionBackupRunning = true;
        worldOperationStatus = CanMaintainWorld()
            ? "正在保存并备份当前世界与角色…"
            : "正在保存并备份当前角色…";
        RefreshWorldTools();
        StartCoroutine(SessionBackup.Run(automatic, (message, success) =>
        {
            sessionBackupRunning = false;
            if (success)
                Logger.LogInfo(message);
            else
                Logger.LogWarning(message);
            if (MessageHud.instance != null && SessionBackup.CanBackup())
                MessageHud.instance.ShowMessage(MessageHud.MessageType.TopLeft, message);
            worldOperationStatus = message;
            RefreshWorldTools();
        }));
    }
}
