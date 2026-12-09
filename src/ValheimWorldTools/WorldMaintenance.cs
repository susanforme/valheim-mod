using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private const string MonstrumLocations = "AltarAsmodeus_TW,AltarVrykolathas_TW,AltarSvalt_TW," +
        "Vegvisir_location_Svalt_TW,Vegvisir_location_Asmodeus_TW,Vegvisir_location_Vrykolathas_TW";
    private const string WizardryPlants = "Pickable_Mushroom_Witcheye_TW,Pickable_Mushroom_Deathcap_TW," +
        "Pickable_Mushroom_Wizardbutter_TW,Pickable_Mushroom_Devilstongue_TW";
    private const string OreMinesLocations = "BOM_FlintMine01,BOM_FlintMine02,BOM_CopperMine01,BOM_CopperMine02," +
        "BOM_TinMine01,BOM_TinMine02,BOM_CoalMine01,BOM_CoalMine02,BOM_IronMine01,BOM_IronMine02," +
        "BOM_SilverMine01,BOM_SilverMine02,BOM_BlackMetalMine01,BOM_BlackMetalMine02,BOM_FlametalMine01,BOM_FlametalMine02";
    private const string TraderPlugin = "p0kahontazz.immersivetrader";
    private const string UpgradeWorldPlugin = "upgrade_world";

    private static readonly (string Name, string Command)[] LocationScopes =
    {
        ("全部", "mwl_allbiomes"), ("青青草原", "mwl_meadows"),
        ("黑暗林山", "mwl_blackforest"), ("沼泽", "mwl_swamp"),
        ("雪山", "mwl_mountains"), ("平原", "mwl_plains"),
        ("迷雾之地", "mwl_mistlands"), ("灰烬之地", "mwl_ashlands")
    };

    private static readonly (string Name, string Plugin, string Command)[] WorldActions =
    {
        ("世界地点", "warpalicious.More_World_Locations_AIO", "mwl_allbiomes"),
        ("小 Boss 祭坛", "Therzie.Monstrum", "locations_add " + MonstrumLocations + " start"),
        ("魔法蘑菇", "Therzie.Wizardry", "vegetation_add " + WizardryPlants + " start"),
        ("商人营地与资源", TraderPlugin, "it world force"),
        ("矿洞", "blacks7ar.OreMines", "locations_add " + OreMinesLocations + " start")
    };

    private readonly List<string> commandOutput = new List<string>();
    private readonly Button[] worldActionButtons = new Button[WorldActions.Length];
    private readonly Button[] scopeButtons = new Button[LocationScopes.Length];
    private Text worldDescription;
    private Text worldOutput;
    private Text worldStatus;
    private Button worldRunButton;
    private Button worldBackupAndRunButton;
    private Button worldBackupButton;
    private Button traderStatusButton;
    private int worldAction;
    private int locationScope;
    private bool worldOperationRunning;
    private bool captureCommandOutput;
    private bool commandReportedError;
    private bool traderRefreshStarted;
    private string worldOperationStatus;
    private ZNet maintenanceWorld;
    private MethodInfo locationsGenerated;
    private FieldInfo terminalCommands;

    private void InitializeWorldTools()
    {
        locationsGenerated = AccessTools.PropertyGetter(typeof(ZoneSystem), "LocationsGenerated");
        terminalCommands = AccessTools.Field(typeof(Terminal), "commands");
        var settingsAwake = AccessTools.Method(typeof(Settings), "Awake");
        if (settingsAwake != null)
            harmony.Patch(settingsAwake, postfix: new HarmonyMethod(typeof(BackupPlugin), nameof(AddWorldSettingsTab)));
        var addString = AccessTools.Method(typeof(Terminal), nameof(Terminal.AddString), new[] { typeof(string) });
        if (addString != null)
            harmony.Patch(addString,
                prefix: new HarmonyMethod(typeof(BackupPlugin), nameof(TrackCommandResult)) { priority = Priority.First },
                postfix: new HarmonyMethod(typeof(BackupPlugin), nameof(CaptureConsoleOutput)));
    }

    private static bool CanMaintainWorld() => SessionBackup.CanBackup() && ZNet.instance.IsServer();

    private void BuildWorldTools(RectTransform panel)
    {
        EnsurePanelFont();
        worldDescription = MakeText(panel, "", 18, TextAnchor.MiddleLeft);
        Position(worldDescription.rectTransform, 0, 1, 1, 1, 12, -102, -12, -48);
        for (int i = 0; i < worldActionButtons.Length; i++)
        {
            int action = i;
            worldActionButtons[i] = MakeButton(panel, WorldActions[i].Name, () =>
            {
                worldAction = action;
                worldOperationStatus = null;
                RefreshWorldTools();
            }, out _);
            PlaceWorldButton(worldActionButtons[i], i, worldActionButtons.Length, -46, -8);
        }

        for (int i = 0; i < scopeButtons.Length; i++)
        {
            int scope = i;
            scopeButtons[i] = MakeButton(panel, LocationScopes[i].Name, () =>
            {
                locationScope = scope;
                worldOperationStatus = null;
                RefreshWorldTools();
            }, out _);
            int top = -108 - 41 * (i / 4);
            PlaceWorldButton(scopeButtons[i], i % 4, 4, top - 36, top);
        }

        worldOutput = MakeText(panel, "", 17, TextAnchor.LowerLeft);
        Position(worldOutput.rectTransform, 0, 0, 1, 1, 12, 92, -12, -187);
        worldStatus = MakeText(panel, "", 17, TextAnchor.MiddleLeft);
        Position(worldStatus.rectTransform, 0, 0, 1, 0, 12, 48, -12, 89);
        worldBackupButton = MakeButton(panel, "立即备份", () => StartSessionBackup(false), out _);
        worldBackupAndRunButton = MakeButton(panel, "备份并执行", () => StartWorldOperation(true), out _);
        worldRunButton = MakeButton(panel, "直接执行", () => StartWorldOperation(false), out _);
        traderStatusButton = MakeButton(panel, "查看商人状态", ShowTraderStatus, out _);
        Position((RectTransform)worldBackupButton.transform, 0, 0, 0.25f, 0, 12, 4, -4, 44);
        Position((RectTransform)traderStatusButton.transform, 0.25f, 0, 0.5f, 0, 4, 4, -4, 44);
        Position((RectTransform)worldBackupAndRunButton.transform, 0.5f, 0, 0.75f, 0, 4, 4, -4, 44);
        Position((RectTransform)worldRunButton.transform, 0.75f, 0, 1, 0, 4, 4, -12, 44);
    }

    private static void PlaceWorldButton(Button button, int column, int columns, int bottom, int top)
    {
        Position((RectTransform)button.transform, (float)column / columns, 1, (float)(column + 1) / columns, 1,
            column == 0 ? 12 : 4, bottom, column == columns - 1 ? -12 : -4, top);
    }

    private void RefreshWorldTools()
    {
        if (worldSettingsPage == null || !worldSettingsPage.gameObject.activeInHierarchy)
            return;

        SyncWorldToolsSession();
        bool busy = sessionBackupRunning || worldOperationRunning;
        string unavailable = GetCommandUnavailable(SelectedWorldCommand());
        worldBackupButton.interactable = !busy && SessionBackup.CanBackup();
        worldBackupAndRunButton.interactable = !busy && unavailable == null;
        worldRunButton.interactable = !busy && unavailable == null;
        traderStatusButton.gameObject.SetActive(worldAction == 3);
        traderStatusButton.interactable = !busy && worldAction == 3 && GetCommandUnavailable("it status") == null;
        for (int i = 0; i < worldActionButtons.Length; i++)
        {
            worldActionButtons[i].interactable = !busy;
            worldActionButtons[i].targetGraphic.color = i == worldAction ? SelectedColor : ButtonColor;
        }
        for (int i = 0; i < scopeButtons.Length; i++)
        {
            scopeButtons[i].gameObject.SetActive(worldAction == 0);
            scopeButtons[i].interactable = !busy;
            scopeButtons[i].targetGraphic.color = i == locationScope ? SelectedColor : ButtonColor;
        }

        string detail = worldAction switch
        {
            0 => "补生成所选生态区的遗迹等地点。全部也包含港口、地牢和商人。",
            1 => "补生成三个小 Boss 的祭坛和指路石，沿用 Upgrade World 的基地保护。",
            2 => "给已生成的区域补四种野生魔法蘑菇。",
            3 => "补缺失的商人地点，已探索区域会在玩家接近时更新植被与未取走的箱子内容。",
            _ => "在旧世界补生成 OreMines 的矿洞，沿用 Upgrade World 的基地保护。"
        };
        worldDescription.text = $"当前世界  {ZNet.instance?.GetWorldName()}\n{detail}";
        worldOutput.text = string.Join("\n", commandOutput);
        worldStatus.text = worldOperationStatus ?? unavailable ?? "选择要执行的维护项目。";
    }

    private void SyncWorldToolsSession()
    {
        if (maintenanceWorld == ZNet.instance || worldOperationRunning || sessionBackupRunning)
            return;

        maintenanceWorld = ZNet.instance;
        commandOutput.Clear();
        worldOperationStatus = null;
    }

    private string SelectedWorldCommand() => worldAction == 0 ? LocationScopes[locationScope].Command : WorldActions[worldAction].Command;

    private string GetCommandUnavailable(string command)
    {
        if (!CanMaintainWorld())
            return "世界维护命令仅限房主。你可以备份自己的角色。";
        if (!Chainloader.PluginInfos.ContainsKey(WorldActions[worldAction].Plugin))
            return "当前整合包未加载对应 MOD。";
        if (worldAction != 3 && !Chainloader.PluginInfos.ContainsKey(UpgradeWorldPlugin))
            return "当前整合包未加载 Upgrade World。";
        if (global::Console.instance == null || FindConsoleCommand(command) == null ||
            (worldAction == 0 && FindConsoleCommand("locations_add") == null))
            return "游戏尚未注册此快捷命令，请检查所需 MOD 是否已加载。";
        return null;
    }

    private Terminal.ConsoleCommand FindConsoleCommand(string command)
    {
        int separator = command.IndexOf(' ');
        string name = separator < 0 ? command : command.Substring(0, separator);
        return terminalCommands?.GetValue(null) is IDictionary commands ? commands[name] as Terminal.ConsoleCommand : null;
    }

    private void StartWorldOperation(bool backup)
    {
        if (!CanMaintainWorld() || sessionBackupRunning || worldOperationRunning)
            return;

        int action = worldAction;
        string command = SelectedWorldCommand();
        string unavailable = GetCommandUnavailable(command);
        if (unavailable != null)
        {
            worldOperationStatus = unavailable;
            RefreshWorldTools();
            return;
        }

        maintenanceWorld = ZNet.instance;
        worldOperationRunning = true;
        sessionBackupRunning = backup;
        commandOutput.Clear();
        worldOperationStatus = backup ? "正在保存并备份当前世界…" : "正在执行…";
        RefreshWorldTools();
        StartCoroutine(RunWorldOperation(command, action == 3, backup));
    }

    private static Type GetPluginType(string guid, string name) => Chainloader.PluginInfos.TryGetValue(guid, out var plugin)
        && plugin.Instance != null ? plugin.Instance.GetType().Assembly.GetType(name) : null;

    private static bool ExternalGenerationBusy(MethodInfo operationsGetter, FieldInfo campsRunning) =>
        (operationsGetter?.Invoke(null, null) as IList)?.Count > 0 || campsRunning?.GetValue(null) is true;

    private IEnumerator RunWorldOperation(string command, bool trader, bool backup)
    {
        ZNet network = maintenanceWorld;
        try
        {
            using var routine = GenerateWorldContent(network, command, trader, backup);
            while (true)
            {
                bool moved;
                try
                {
                    moved = routine.MoveNext();
                }
                catch (Exception ex)
                {
                    Logger.LogError(ex);
                    worldOperationStatus = "补生成失败：" + ex.GetBaseException().Message;
                    break;
                }
                if (!moved)
                    break;
                yield return routine.Current;
            }
        }
        finally
        {
            captureCommandOutput = false;
            sessionBackupRunning = false;
            worldOperationRunning = false;
            if (network == ZNet.instance && CanMaintainWorld() && Menu.IsActive())
                Game.Pause();
            RefreshWorldTools();
        }
    }

    private IEnumerator<object> GenerateWorldContent(ZNet network, string command, bool trader, bool backup)
    {
        if (ZoneSystem.instance == null || locationsGenerated?.Invoke(ZoneSystem.instance, null) is not true)
        {
            worldOperationStatus = "世界正在加载，请稍后再试。";
            yield break;
        }

        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        var operationsGetter = GetPluginType(UpgradeWorldPlugin, "UpgradeWorld.Executor")?.GetMethod(
            "GetOperations", flags, null, Type.EmptyTypes, null);
        var campsRunning = GetPluginType(TraderPlugin, "ImmersiveTrader.ExistingWorldCampGeneration")?.GetField("_running", flags);
        if ((trader ? campsRunning == null : operationsGetter == null) || ExternalGenerationBusy(operationsGetter, campsRunning))
        {
            worldOperationStatus = "已有补生成任务，或当前 MOD 版本无法确认任务状态。";
            yield break;
        }

        long worldId = network.GetWorldUID();
        if (backup)
        {
            bool saved = false;
            string backupMessage = null;
            yield return SessionBackup.Run(false, (message, success) => { backupMessage = message; saved = success; });
            sessionBackupRunning = false;
            if (!saved)
            {
                worldOperationStatus = backupMessage ?? "备份未完成。";
                yield break;
            }
            if (!CanMaintainWorld() || network != ZNet.instance || worldId != network.GetWorldUID() ||
                ExternalGenerationBusy(operationsGetter, campsRunning))
            {
                worldOperationStatus = "已备份。当前世界或任务状态已变化，请重新选择。";
                yield break;
            }

            worldOperationStatus = "已备份，正在执行…";
            RefreshWorldTools();
        }
        Game.Unpause();
        commandReportedError = false;
        traderRefreshStarted = false;
        if (!RunConsoleCommand(command))
        {
            worldOperationStatus = (backup ? "已备份。" : "") + "当前会话无法执行该命令，请查看游戏日志。";
            yield break;
        }

        var operations = new List<object>();
        if (!trader && operationsGetter.Invoke(null, null) is IList queue)
            foreach (object operation in queue)
                operations.Add(operation);

        if (trader ? !traderRefreshStarted : operations.Count == 0)
        {
            worldOperationStatus = "未确认命令启动。请查看下方输出或游戏日志。";
            yield break;
        }

        while (network == ZNet.instance && CanMaintainWorld() && ExternalGenerationBusy(operationsGetter, campsRunning))
            yield return new WaitForSecondsRealtime(0.2f);

        if (network != ZNet.instance || !CanMaintainWorld())
            worldOperationStatus = "已离开世界，本次任务结果未确认。";
        else if (commandReportedError || operations.Exists(operation =>
            AccessTools.Property(operation.GetType(), "ExecutionFailed")?.GetValue(operation) is true))
            worldOperationStatus = backup ? "执行中出现错误。请查看输出，执行前的备份可用于恢复。" : "执行中出现错误，请查看输出。";
        else
            worldOperationStatus = trader ? "更新已登记，区域会在玩家接近时更新。" : "生成队列已结束，请查看实际放置结果。";
    }

    private void ShowTraderStatus()
    {
        if (!CanMaintainWorld() || worldOperationRunning || sessionBackupRunning || global::Console.instance == null)
            return;
        commandOutput.Clear();
        worldOperationStatus = RunConsoleCommand("it status") ? "商人状态已查询。" : "当前会话无法查询商人状态。";
        RefreshWorldTools();
    }

    private bool RunConsoleCommand(string command)
    {
        var terminal = global::Console.instance;
        var entry = FindConsoleCommand(command);
        // The MWL shortcut forwards to Upgrade World's cheat-gated locations_add command.
        var operation = command.StartsWith("mwl_", StringComparison.Ordinal) ? FindConsoleCommand("locations_add") : entry;
        if (!CanMaintainWorld() || terminal == null || entry == null || operation == null)
            return false;

        bool enableDevCommands = (entry.IsCheat || operation.IsCheat) && !terminal.IsCheatsEnabled();
        try
        {
            if (enableDevCommands)
                terminal.TryRunCommand("devcommands");
            if (!entry.IsValid(terminal) || (operation != entry && !operation.IsValid(terminal)))
                return false;
            captureCommandOutput = true;
            terminal.TryRunCommand(command);
            return true;
        }
        finally
        {
            captureCommandOutput = false;
            if (enableDevCommands && terminal.IsCheatsEnabled())
                terminal.TryRunCommand("devcommands");
        }
    }

    private static void TrackCommandResult(string __0)
    {
        var plugin = instance;
        if (plugin == null || __0 == null || (!plugin.captureCommandOutput && !plugin.worldOperationRunning))
            return;

        string line = StripConsoleMarkup(__0);
        if (line.StartsWith("World refresh ", StringComparison.Ordinal) && line.Contains(" started."))
            plugin.traderRefreshStarted = true;
        if (line.StartsWith("Error", StringComparison.OrdinalIgnoreCase) ||
            line.StartsWith("Operation failed", StringComparison.OrdinalIgnoreCase) || line.Contains(" FAILED"))
            plugin.commandReportedError = true;
    }

    private static string StripConsoleMarkup(string text) => Regex.Replace(text, "</?(?:color|size|b|i)(?:=[^>]*)?>", "").Trim();

    private static void CaptureConsoleOutput(string __0)
    {
        var plugin = instance;
        if (plugin == null || __0 == null || (!plugin.captureCommandOutput && !plugin.worldOperationRunning))
            return;
        string line = StripConsoleMarkup(__0);
        if (line.Length == 0)
            return;
        if (plugin.commandOutput.Count == 4)
            plugin.commandOutput.RemoveAt(0);
        plugin.commandOutput.Add(line.Length <= 145 ? line : line.Substring(0, 144) + "…");
        if (plugin.worldOutput != null && plugin.worldOutput.gameObject.activeInHierarchy)
            plugin.worldOutput.text = string.Join("\n", plugin.commandOutput);
    }
}
