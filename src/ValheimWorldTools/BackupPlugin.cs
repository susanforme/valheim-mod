using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using BepInEx;
using HarmonyLib;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimWorldTools;

[BepInPlugin(PluginId, "Valheim World Tools", "1.2.7")]
public sealed partial class BackupPlugin : BaseUnityPlugin
{
    private enum SaveSourceFilter { All, Local, SteamCloud }
    private enum SaveConfirmation { None, Restore, Delete }

    private const string PluginId = "Anonymous.ValheimWorldTools";
    private const string MenuButtonName = "ValheimWorldTools_Button";
    private const float RowHeight = 52f;
    private static readonly Color PanelColor = new Color(0.10f, 0.13f, 0.15f, 1f);
    private static readonly Color ButtonColor = new Color(0.20f, 0.31f, 0.33f, 1f);
    private static readonly Color SelectedColor = new Color(0.27f, 0.45f, 0.46f, 1f);
    private static readonly Color CloudRowColor = new Color(0.20f, 0.29f, 0.43f, 1f);
    private static readonly Color SelectedCloudRowColor = new Color(0.30f, 0.43f, 0.62f, 1f);
    private static readonly string[] FilterTitles = { "角色", "世界", "全部来源", "本地", "Steam 云" };
    private static BackupPlugin instance;

    private Harmony harmony;
    private Font font;
    private GameObject overlay;
    private GameObject menuList;
    private Button menuButton;
    private Button closeButton;
    private Button backupsTab;
    private Button liveTab;
    private Button actionButton;
    private Text actionText;
    private Button deleteButton;
    private Text deleteText;
    private Text status;
    private Text entriesCount;
    private readonly Button[] filterButtons = new Button[FilterTitles.Length];
    private readonly Text[] filterLabels = new Text[FilterTitles.Length];
    private ScrollRect scroll;
    private RectTransform rows;
    private IReadOnlyList<SaveEntry> loadedEntries = Array.Empty<SaveEntry>();
    private SaveEntry selected;
    private Image selectedRow;
    private Task job;
    private Action finishJob;
    private bool showBackups;
    private bool showWorlds;
    private SaveSourceFilter sourceFilter;
    private SaveConfirmation confirmation;
    private bool restoreQueued;
    private bool entriesReady;

    private void Awake()
    {
        instance = this;
        harmony = new Harmony(PluginId);
        var menuPatch = new HarmonyMethod(typeof(BackupPlugin), nameof(AddMenuButton))
        {
            after = new[] { "Anonymous.ValheimCN" }
        };
        harmony.Patch(AccessTools.Method(typeof(FejdStartup), "Awake"), postfix: menuPatch);
        foreach (string name in new[] { "UpdateKeyboard", "UpdateGamepad" })
        {
            var target = AccessTools.Method(typeof(FejdStartup), name);
            if (target != null)
                harmony.Patch(target, prefix: new HarmonyMethod(typeof(BackupPlugin), nameof(AllowGameMenuInput)));
        }
        InitializeAutomaticBackup();
        InitializeWorldTools();
    }

    private void OnDestroy()
    {
        ClosePanel();
        if (menuButton != null)
            Destroy(menuButton.gameObject);
        if (font != null)
            Destroy(font);
        harmony?.UnpatchSelf();
        instance = null;
    }

    private static bool AllowGameMenuInput() => instance == null || instance.overlay == null;

    private static void AddMenuButton(FejdStartup __instance, GameObject ___m_menuList)
    {
        var plugin = instance;
        if (plugin == null || ___m_menuList == null || ___m_menuList.transform.Find(MenuButtonName) != null)
            return;

        var buttons = ___m_menuList.GetComponentsInChildren<Button>();
        if (buttons.Length == 0)
            return;

        Button highest = buttons[0];
        foreach (Button button in buttons)
            if (((RectTransform)button.transform).anchoredPosition.y > ((RectTransform)highest.transform).anchoredPosition.y)
                highest = button;

        var clone = Instantiate(highest, ___m_menuList.transform, false);
        clone.name = MenuButtonName;
        var highestRect = (RectTransform)highest.transform;
        var cloneRect = (RectTransform)clone.transform;
        cloneRect.anchoredPosition = highestRect.anchoredPosition + Vector2.up * (highestRect.rect.height + 28f);
        if (clone.GetComponentInChildren<TMP_Text>() is TMP_Text tmp)
            tmp.text = "存档备份";
        else if (clone.GetComponentInChildren<Text>() is Text text)
            text.text = "存档备份";
        clone.onClick = new Button.ButtonClickedEvent();
        clone.onClick.AddListener(plugin.OpenPanel);

        // FejdStartup collects its keyboard shortcuts before Harmony postfixes run.
        var buttonsField = AccessTools.Field(typeof(FejdStartup), "m_menuButtons");
        if (buttonsField?.GetValue(__instance) is Button[] menuButtons)
        {
            var withBackup = new Button[menuButtons.Length + 1];
            withBackup[0] = clone;
            Array.Copy(menuButtons, 0, withBackup, 1, menuButtons.Length);
            buttonsField.SetValue(__instance, withBackup);
        }

        plugin.menuList = ___m_menuList;
        plugin.menuButton = clone;
    }

    private void Update()
    {
        UpdateAutomaticBackup();

        if (overlay != null && (menuList == null || !menuList.activeInHierarchy))
            ClosePanel();

        if (job?.IsCompleted == true)
        {
            Task completed = job;
            Action finish = finishJob;
            job = null;
            finishJob = null;
            try
            {
                if (overlay != null)
                    finish();
                else if (completed.Exception != null)
                    Logger.LogError(completed.Exception);
            }
            catch (Exception ex)
            {
                ShowStatus(ex.Message);
                Logger.LogError(ex);
            }
            finally
            {
                UpdateButtons();
            }
        }

        if (overlay != null && job == null && !sessionBackupRunning &&
            (ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB")))
            ClosePanel();
    }

    private void LateUpdate()
    {
        if (overlay == null || !entriesReady || scroll == null)
            return;

        float extraHeight = rows.rect.height - scroll.viewport.rect.height;
        if (extraHeight <= 0f)
            return;

        float wheel = ZInput.GetMouseScrollWheel();
        float step = wheel == 0f ? 0f : Mathf.Sign(wheel) * (2f * RowHeight);
        if (ZInput.GetKeyDown(KeyCode.PageUp))
            step += scroll.viewport.rect.height;
        if (ZInput.GetKeyDown(KeyCode.PageDown))
            step -= scroll.viewport.rect.height;
        if (step != 0f)
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + step / extraHeight);
        }
    }

    private void OpenPanel()
    {
        if (overlay != null || job != null)
            return;

        var panel = CreatePanel("存档备份");

        backupsTab = MakeButton(panel.transform, "查看备份", () => LoadEntries(true), out _);
        Position((RectTransform)backupsTab.transform, 0, 1, 0.5f, 1, 24, -112, -5, -68);
        liveTab = MakeButton(panel.transform, "立即备份", () => LoadEntries(false), out _);
        Position((RectTransform)liveTab.transform, 0.5f, 1, 1, 1, 5, -112, -24, -68);

        for (int i = 0; i < FilterTitles.Length; i++)
        {
            int index = i;
            var filter = MakeButton(panel.transform, FilterTitles[i], () => ChangeFilter(index), out filterLabels[i]);
            filterButtons[i] = filter;
            filterLabels[i].fontSize = 17;
            Position((RectTransform)filter.transform, i * 0.2f, 1, (i + 1) * 0.2f, 1,
                i == 0 ? 24 : i == 2 ? 14 : 6, -158, i == 4 ? -24 : -6, -120);
        }

        entriesCount = MakeText(panel.transform, "", 15, TextAnchor.MiddleLeft);
        Position(entriesCount.rectTransform, 0, 1, 1, 1, 24, -187, -24, -162);
        CreateSaveList(panel.transform);

        status = MakeText(panel.transform, "", 17, TextAnchor.MiddleLeft);
        Position(status.rectTransform, 0, 0, 1, 0, 24, 14, -382, 115);
        actionButton = MakeButton(panel.transform, "选择恢复", ActivateSelection, out actionText);
        Position((RectTransform)actionButton.transform, 1, 0, 1, 0, -190, 22, -24, 69);
        deleteButton = MakeButton(panel.transform, "删除整份备份", DeleteSelection, out deleteText);
        Position((RectTransform)deleteButton.transform, 1, 0, 1, 0, -368, 22, -202, 69);

        EventSystem.current?.SetSelectedGameObject(closeButton.gameObject);
        LoadEntries(true);
    }

    private void CreateSaveList(Transform panel)
    {
        var list = MakeRect(panel, "SaveList");
        Position(list, 0, 0, 1, 1, 24, 122, -24, -191);

        var viewport = MakeImage(list, "Viewport", new Color(0.06f, 0.08f, 0.09f, 1f)).rectTransform;
        Position(viewport, 0, 0, 1, 1, 0, 0, -22, 0);
        viewport.gameObject.AddComponent<RectMask2D>();
        rows = MakeRect(viewport, "Rows");
        rows.pivot = new Vector2(0.5f, 1);
        Position(rows, 0, 1, 1, 1, 0, 0, 0, 0);

        var track = MakeImage(list, "Scrollbar", new Color(0.06f, 0.08f, 0.09f, 1f));
        Position(track.rectTransform, 1, 0, 1, 1, -16, 0, 0, 0);
        var slidingArea = MakeRect(track.transform, "SlidingArea");
        Position(slidingArea, 0, 0, 1, 1, 2, 2, -2, -2);
        var thumb = MakeImage(slidingArea, "Handle", SelectedColor);
        Stretch(thumb.rectTransform);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.handleRect = thumb.rectTransform;
        scrollbar.targetGraphic = thumb;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;

        scroll = list.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = rows;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        // The game wheel is polled in LateUpdate, including when the menu does not forward UI scroll events.
        scroll.scrollSensitivity = 0f;
        scroll.verticalScrollbar = scrollbar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
    }

    private void EnsurePanelFont() =>
        font ??= Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Noto Sans CJK SC", "Arial" }, 20);

    private RectTransform CreatePanel(string heading)
    {
        EnsurePanelFont();
        overlay = new GameObject("ValheimWorldTools_Canvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 31000;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);
        scaler.matchWidthOrHeight = 0.5f;

        var shade = MakeImage(overlay.transform, "Backdrop", new Color(0f, 0f, 0f, 0.72f));
        Stretch(shade.rectTransform);
        var panel = MakeImage(shade.transform, "Panel", PanelColor);
        Position(panel.rectTransform, 0.10f, 0.08f, 0.90f, 0.92f, 0, 0, 0, 0);

        var title = MakeText(panel.transform, heading, 32, TextAnchor.MiddleLeft);
        Position(title.rectTransform, 0, 1, 1, 1, 24, -58, -150, -10);
        closeButton = MakeButton(panel.transform, "关闭", ClosePanel, out _);
        Position((RectTransform)closeButton.transform, 1, 1, 1, 1, -128, -57, -24, -15);
        return panel.rectTransform;
    }

    private void ClosePanel()
    {
        if (overlay == null)
            return;
        Destroy(overlay);
        overlay = null;
        if (menuButton != null && menuButton.gameObject.activeInHierarchy)
            EventSystem.current?.SetSelectedGameObject(menuButton.gameObject);
    }

    private void LoadEntries(bool backups, string message = null)
    {
        showBackups = backups;
        selected = null;
        selectedRow = null;
        confirmation = SaveConfirmation.None;
        entriesReady = false;
        loadedEntries = Array.Empty<SaveEntry>();
        FillRows();
        ShowStatus(message ?? "正在读取存档…");
        RunJob<IReadOnlyList<SaveEntry>>(backups ? BackupStore.ListBackups : BackupStore.ListLive, entries =>
        {
            loadedEntries = entries;
            entriesReady = true;
            FillRows();
            string restoreStatus = RestoreLauncher.Status();
            ShowStatus(message ?? (string.IsNullOrWhiteSpace(restoreStatus)
                ? backups ? "选择要恢复或删除的备份。" : "选择要备份的角色或世界。"
                : restoreStatus));
        });
    }

    private void ChangeFilter(int index)
    {
        if (job != null || !entriesReady || index == (showWorlds ? 1 : 0) || index == 2 + (int)sourceFilter)
            return;

        if (index < 2)
            showWorlds = index == 1;
        else
            sourceFilter = (SaveSourceFilter)(index - 2);

        selected = null;
        selectedRow = null;
        confirmation = SaveConfirmation.None;
        FillRows();
        if (!restoreQueued)
            ShowStatus(showBackups ? "选择要恢复或删除的备份。" : "选择要备份的角色或世界。");
        UpdateButtons();
    }

    private void FillRows()
    {
        for (int i = rows.childCount - 1; i >= 0; i--)
        {
            GameObject child = rows.GetChild(i).gameObject;
            child.SetActive(false);
            Destroy(child);
        }

        var visible = new List<SaveEntry>();
        int worldCount = 0;
        int localCount = 0;
        int cloudCount = 0;
        foreach (SaveEntry entry in loadedEntries)
        {
            if (entry.IsWorld)
                worldCount++;
            if (entry.IsWorld != showWorlds)
                continue;
            if (entry.IsSteamCloud)
                cloudCount++;
            else
                localCount++;
            if (sourceFilter == SaveSourceFilter.All || entry.IsSteamCloud == (sourceFilter == SaveSourceFilter.SteamCloud))
                visible.Add(entry);
        }
        int[] counts = { loadedEntries.Count - worldCount, worldCount, localCount + cloudCount, localCount, cloudCount };
        for (int i = 0; i < filterLabels.Length; i++)
        {
            filterLabels[i].text = entriesReady ? $"{FilterTitles[i]} · {counts[i]}" : FilterTitles[i];
            bool activeFilter = i == (showWorlds ? 1 : 0) || i == 2 + (int)sourceFilter;
            filterButtons[i].targetGraphic.color = activeFilter ? SelectedColor : ButtonColor;
        }
        entriesCount.text = entriesReady
            ? $"当前筛选 {visible.Count} 条 / 总计 {loadedEntries.Count} 条    ·    可用滚轮、滚动条或 Page Up / Page Down"
            : "";

        rows.sizeDelta = new Vector2(0, visible.Count * RowHeight);
        rows.anchoredPosition = Vector2.zero;
        scroll.StopMovement();
        if (visible.Count == 0)
        {
            if (entriesReady)
            {
                rows.sizeDelta = new Vector2(0, RowHeight);
                Text empty = MakeText(rows, showBackups ? "当前分类没有可读取的备份。" : "当前分类没有可备份的存档。",
                    20, TextAnchor.MiddleCenter);
                Stretch(empty.rectTransform);
            }
            return;
        }

        for (int i = 0; i < visible.Count; i++)
        {
            SaveEntry entry = visible[i];
            Image row = null;
            string label = $"  {entry.Name}\n  {entry.Source}    {entry.Timestamp:yyyy-MM-dd HH:mm}";
            Button button = MakeButton(rows, label, () => SelectEntry(entry, row), out Text text);
            row = (Image)button.targetGraphic;
            row.color = RowColor(entry, false);
            text.fontSize = 17;
            text.alignment = TextAnchor.MiddleLeft;
            Position(text.rectTransform, 0, 0, 1, 1, 8, 1, -8, -1);
            Position(row.rectTransform, 0, 1, 1, 1, 4, -(i + 1) * RowHeight + 2, -4, -i * RowHeight - 2);
        }
    }

    private static Color RowColor(SaveEntry entry, bool highlighted) => entry.IsSteamCloud
        ? highlighted ? SelectedCloudRowColor : CloudRowColor
        : highlighted ? SelectedColor : ButtonColor;

    private void SelectEntry(SaveEntry entry, Image row)
    {
        if (!entriesReady || job != null)
            return;
        if (selectedRow != null)
            selectedRow.color = RowColor(selected, false);
        selected = entry;
        selectedRow = row;
        selectedRow.color = RowColor(entry, true);
        confirmation = SaveConfirmation.None;
        ShowStatus($"已选中 {entry.Kind} {entry.Name}\n{entry.Source}    {entry.Timestamp:yyyy-MM-dd HH:mm}");
        UpdateButtons();
    }

    private void ActivateSelection()
    {
        if (selected == null || job != null || restoreQueued)
            return;

        SaveEntry entry = selected;
        if (!showBackups)
        {
            ShowStatus($"正在备份 {entry.Name}…");
            RunJob(() => BackupStore.CreateBackup(entry), path =>
                LoadEntries(true, "备份已完成：" + Path.GetFileName(path)));
            return;
        }

        if (confirmation != SaveConfirmation.Restore)
        {
            confirmation = SaveConfirmation.Restore;
            ShowStatus($"将恢复 {entry.Kind} {entry.Name}（{entry.Timestamp:yyyy-MM-dd HH:mm}）到本地。"
                + "\n游戏完全退出后开始，先备份当前存档。");
            UpdateButtons();
            return;
        }

        ShowStatus("正在提交恢复请求…");
        RunJob(() => RestoreLauncher.Queue(entry), _ =>
        {
            restoreQueued = true;
            confirmation = SaveConfirmation.None;
            ShowStatus("已排队。请正常退出游戏，恢复将在退出后执行。再次打开本面板可查看结果。");
        });
    }

    private void DeleteSelection()
    {
        if (!showBackups || selected == null || job != null || restoreQueued)
            return;

        SaveEntry entry = selected;
        string name = BackupStore.SnapshotName(entry);
        if (confirmation != SaveConfirmation.Delete)
        {
            confirmation = SaveConfirmation.Delete;
            ShowStatus($"将永久删除整份备份 {name}\n包括其中的所有角色、世界及安装备份文件。当前存档不受影响。");
            UpdateButtons();
            return;
        }

        confirmation = SaveConfirmation.None;
        ShowStatus($"正在删除备份 {name}…");
        RunJob(() => RestoreLauncher.DeleteSnapshot(entry), deleted => LoadEntries(true, "已删除备份：" + deleted), ex =>
        {
            Logger.LogError(ex);
            LoadEntries(true, ex.Message);
        });
    }

    private void RunJob<T>(Func<T> work, Action<T> finish, Action<Exception> fail = null)
    {
        Task<T> task = Task.Run(work);
        job = task;
        finishJob = () =>
        {
            if (fail != null && task.IsFaulted)
                fail(task.Exception.GetBaseException());
            else
                finish(task.GetAwaiter().GetResult());
        };
        UpdateButtons();
    }

    private void ShowStatus(string message)
    {
        if (status != null)
            status.text = message ?? "";
    }

    private void UpdateButtons()
    {
        if (overlay == null)
            return;
        bool idle = job == null;
        closeButton.interactable = idle;
        backupsTab.interactable = idle && !showBackups;
        liveTab.interactable = idle && showBackups;
        foreach (Button button in filterButtons)
            button.interactable = idle && entriesReady;
        actionButton.interactable = idle && selected != null && !restoreQueued;
        actionText.text = showBackups ? confirmation == SaveConfirmation.Restore ? "确认恢复" : "选择恢复" : "备份所选存档";
        deleteButton.gameObject.SetActive(showBackups);
        deleteButton.interactable = idle && selected != null && !restoreQueued;
        deleteText.text = confirmation == SaveConfirmation.Delete ? "确认永久删除" : "删除整份备份";
    }

    private Button MakeButton(Transform parent, string title, Action onClick, out Text text)
    {
        Image image = MakeImage(parent, title, ButtonColor);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(() => onClick());
        text = MakeText(image.transform, title, 20, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        return button;
    }

    private Text MakeText(Transform parent, string text, int size, TextAnchor anchor)
    {
        Text label = MakeRect(parent, "Text").gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = size;
        label.color = new Color(0.93f, 0.96f, 0.96f);
        label.alignment = anchor;
        label.supportRichText = false;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    private static Image MakeImage(Transform parent, string name, Color color)
    {
        Image image = MakeRect(parent, name).gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static RectTransform MakeRect(Transform parent, string name)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static void Stretch(RectTransform rect) => Position(rect, 0, 0, 1, 1, 0, 0, 0, 0);

    private static void Position(RectTransform rect, float x1, float y1, float x2, float y2,
        float left, float bottom, float right, float top)
    {
        rect.anchorMin = new Vector2(x1, y1);
        rect.anchorMax = new Vector2(x2, y2);
        rect.offsetMin = new Vector2(left, bottom);
        rect.offsetMax = new Vector2(right, top);
    }
}
