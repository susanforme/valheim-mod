using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ValheimWorldTools;

public sealed partial class BackupPlugin
{
    private static readonly Color SettingsGold = new(1f, 0.75f, 0.36f);
    private static readonly Color SettingsText = new(0.95f, 0.92f, 0.86f);
    private static readonly Color SettingsMuted = new(0.79f, 0.76f, 0.70f);
    private static readonly Color SettingsRule = new(0.91f, 0.62f, 0.25f, 0.48f);
    private static readonly Color SettingsChoice = new(0.08f, 0.07f, 0.06f, 0.64f);
    private static readonly Color SettingsChoiceSelected = new(0.43f, 0.29f, 0.14f, 0.92f);

    private readonly Button[] worldActionButtons = new Button[WorldActions.Length];
    private readonly Button[] scopeButtons = new Button[LocationScopes.Length];
    private ScrollRect worldDetails;
    private RectTransform scopePanel;
    private TMP_Text worldName;
    private TMP_Text worldTitle;
    private TMP_Text worldDescription;
    private TMP_Text worldOutputTitle;
    private TMP_Text worldOutput;
    private TMP_Text worldStatus;
    private Button worldRunButton;
    private Button worldBackupAndRunButton;
    private Button worldBackupButton;
    private Button traderStatusButton;

    private void BuildWorldTools(RectTransform page, TMP_Text nativeText, Button nativeButton)
    {
        var sidebar = MakeRect(page, "Maintenance projects");
        Position(sidebar, 0, 0, 0.27f, 1, 4, 4, -14, -4);
        var divider = MakeImage(page, "Column divider", SettingsRule);
        divider.raycastTarget = false;
        Position(divider.rectTransform, 0.27f, 0, 0.27f, 1, -1, 6, 0, -6);

        var worldLabel = MakeSettingsText(sidebar, nativeText, "当前世界", 16, SettingsGold, TextAlignmentOptions.BottomLeft);
        Position(worldLabel.rectTransform, 0, 1, 1, 1, 4, -24, -4, -4);
        worldName = MakeSettingsText(sidebar, nativeText, "", 20, SettingsText, TextAlignmentOptions.MidlineLeft);
        worldName.textWrappingMode = TextWrappingModes.NoWrap;
        worldName.overflowMode = TextOverflowModes.Ellipsis;
        Position(worldName.rectTransform, 0, 1, 1, 1, 4, -53, -4, -24);

        var projectList = MakeRect(sidebar, "Projects");
        Position(projectList, 0, 0, 1, 1, 0, 52, 0, -60);
        var projectLayout = projectList.gameObject.AddComponent<VerticalLayoutGroup>();
        projectLayout.spacing = 5;
        projectLayout.childControlWidth = true;
        projectLayout.childControlHeight = true;
        projectLayout.childForceExpandHeight = false;
        for (int i = 0; i < worldActionButtons.Length; i++)
        {
            int action = i;
            var button = MakeSettingsButton(projectList, nativeText, WorldActions[i].Name, () => SelectWorldAction(action),
                alignment: TextAlignmentOptions.MidlineLeft);
            var row = button.gameObject.AddComponent<LayoutElement>();
            row.minHeight = 24;
            row.preferredHeight = 38;
            worldActionButtons[i] = button;
        }

        worldBackupButton = MakeSettingsButton(sidebar, nativeText, "立即备份", () => StartSessionBackup(false), nativeButton);
        Position((RectTransform)worldBackupButton.transform, 0, 0, 1, 0, 0, 0, 0, 38);

        var details = MakeRect(page, "Project details");
        Position(details, 0.27f, 0, 1, 1, 16, 4, -4, -4);
        var content = CreateWorldDetailsScroll(details);
        worldTitle = MakeSettingsText(content, nativeText, "", 25, SettingsGold);
        var titleRule = MakeImage(content, "Heading rule", SettingsRule);
        titleRule.raycastTarget = false;
        titleRule.gameObject.AddComponent<LayoutElement>().preferredHeight = 1;
        worldDescription = MakeSettingsText(content, nativeText, "", 17, SettingsText);

        scopePanel = MakeRect(content, "Biome selection");
        scopePanel.gameObject.AddComponent<LayoutElement>().preferredHeight = 100;
        var scopeLabel = MakeSettingsText(scopePanel, nativeText, "生态区", 16, SettingsGold);
        Position(scopeLabel.rectTransform, 0, 1, 1, 1, 0, -23, 0, 0);
        for (int i = 0; i < scopeButtons.Length; i++)
        {
            int scope = i;
            var button = MakeSettingsButton(scopePanel, nativeText, LocationScopes[i].Name, () =>
            {
                locationScope = scope;
                worldOperationStatus = null;
                RefreshWorldTools();
            });
            float left = (i % 4) * 0.25f;
            float top = -27 - 37 * (i / 4);
            Position((RectTransform)button.transform, left, 1, left + 0.25f, 1, 0, top - 32, -6, top);
            scopeButtons[i] = button;
        }

        worldStatus = MakeSettingsText(content, nativeText, "", 17, SettingsText);
        worldOutputTitle = MakeSettingsText(content, nativeText, "命令输出", 16, SettingsGold);
        worldOutput = MakeSettingsText(content, nativeText, "", 16, SettingsMuted);

        var footerRule = MakeImage(details, "Action divider", SettingsRule);
        footerRule.raycastTarget = false;
        Position(footerRule.rectTransform, 0, 0, 1, 0, 0, 48, 0, 49);
        traderStatusButton = MakeSettingsButton(details, nativeText, "查看商人状态", ShowTraderStatus, nativeButton);
        worldBackupAndRunButton = MakeSettingsButton(details, nativeText, "备份并执行", () => StartWorldOperation(true), nativeButton);
        worldRunButton = MakeSettingsButton(details, nativeText, "直接执行", () => StartWorldOperation(false), nativeButton);
        Position((RectTransform)traderStatusButton.transform, 0, 0, 0.34f, 0, 0, 0, -6, 38);
        Position((RectTransform)worldBackupAndRunButton.transform, 0.34f, 0, 0.68f, 0, 0, 0, -6, 38);
        Position((RectTransform)worldRunButton.transform, 0.68f, 0, 1, 0, 0, 0, 0, 38);
    }

    private RectTransform CreateWorldDetailsScroll(RectTransform details)
    {
        var host = MakeRect(details, "Scrollable details");
        Position(host, 0, 0, 1, 1, 0, 54, 0, 0);
        var viewport = MakeImage(host, "Viewport", Color.clear);
        Position(viewport.rectTransform, 0, 0, 1, 1, 0, 0, -12, 0);
        viewport.gameObject.AddComponent<RectMask2D>();

        var content = MakeRect(viewport.transform, "Content");
        content.pivot = new Vector2(0.5f, 1);
        Position(content, 0, 1, 1, 1, 0, 0, 0, 0);
        var layout = content.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 10;
        layout.padding = new RectOffset(0, 2, 2, 12);
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandHeight = false;
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        var track = MakeImage(host, "Scrollbar", SettingsChoice);
        Position(track.rectTransform, 1, 0, 1, 1, -6, 0, 0, 0);
        var thumb = MakeImage(track.transform, "Thumb", SettingsRule);
        Stretch(thumb.rectTransform);
        var scrollbar = track.gameObject.AddComponent<Scrollbar>();
        scrollbar.targetGraphic = thumb;
        scrollbar.handleRect = thumb.rectTransform;
        scrollbar.direction = Scrollbar.Direction.BottomToTop;
        scrollbar.navigation = new Navigation { mode = Navigation.Mode.None };

        worldDetails = host.gameObject.AddComponent<ScrollRect>();
        worldDetails.viewport = viewport.rectTransform;
        worldDetails.content = content;
        worldDetails.horizontal = false;
        worldDetails.movementType = ScrollRect.MovementType.Clamped;
        worldDetails.scrollSensitivity = 42f;
        worldDetails.verticalScrollbar = scrollbar;
        worldDetails.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return content;
    }

    private void SelectWorldAction(int action)
    {
        if (worldAction == action)
            return;

        worldAction = action;
        worldOperationStatus = null;
        worldDetails.StopMovement();
        worldDetails.content.anchoredPosition = Vector2.zero;
        RefreshWorldTools();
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
        worldRunButton.interactable = worldBackupAndRunButton.interactable;
        traderStatusButton.gameObject.SetActive(WorldActions[worldAction].Plugin == TraderPlugin);
        traderStatusButton.interactable = !busy && traderStatusButton.gameObject.activeSelf &&
            GetCommandUnavailable("it status") == null;

        for (int i = 0; i < worldActionButtons.Length; i++)
            UpdateChoice(worldActionButtons[i], i == worldAction, !busy);

        scopePanel.gameObject.SetActive(worldAction == 0);
        for (int i = 0; i < scopeButtons.Length; i++)
            UpdateChoice(scopeButtons[i], i == locationScope, !busy);

        worldName.text = ZNet.instance?.GetWorldName() ?? "";
        worldTitle.text = WorldActions[worldAction].Name;
        worldDescription.text = WorldActions[worldAction].Detail;
        string statusText = worldOperationStatus ?? unavailable;
        worldStatus.text = statusText ?? "";
        worldStatus.gameObject.SetActive(!string.IsNullOrEmpty(statusText));
        worldStatus.color = worldOperationStatus == null && unavailable != null ? SettingsGold : SettingsText;
        RefreshWorldOutput();

        LinkSettingsButton(worldSettingsBack, worldBackupButton);
        LinkSettingsButton(worldSettingsOk, worldRunButton.interactable ? worldRunButton : worldBackupButton);
        var events = EventSystem.current;
        if (ZInput.IsGamepadActive() && events?.currentSelectedGameObject is GameObject selected &&
            selected.transform.IsChildOf(worldSettingsPage) && selected.GetComponent<Button>() is Button button &&
            (!button.isActiveAndEnabled || !button.interactable))
            events.SetSelectedGameObject(worldSettingsBack?.gameObject);
    }

    private static void UpdateChoice(Button button, bool selected, bool available)
    {
        button.interactable = available;
        button.targetGraphic.color = selected ? SettingsChoiceSelected : SettingsChoice;
    }

    private void RefreshWorldOutput()
    {
        if (worldSettingsPage == null || !worldSettingsPage.gameObject.activeInHierarchy)
            return;

        bool visible = commandOutput.Count > 0;
        worldOutputTitle.gameObject.SetActive(visible);
        worldOutput.gameObject.SetActive(visible);
        worldOutput.text = string.Join("\n", commandOutput);
    }

    private static Button MakeSettingsButton(Transform parent, TMP_Text nativeText, string title, Action onClick,
        Button nativeButton = null, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var image = MakeImage(parent, title, SettingsChoice);
        var button = image.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        if (nativeButton != null && nativeButton.targetGraphic is Image nativeImage)
        {
            image.color = nativeImage.color;
            image.sprite = nativeImage.sprite;
            image.type = nativeImage.type;
            image.pixelsPerUnitMultiplier = nativeImage.pixelsPerUnitMultiplier;
            button.colors = nativeButton.colors;
            if (nativeButton.transition == Selectable.Transition.SpriteSwap)
            {
                button.transition = Selectable.Transition.SpriteSwap;
                button.spriteState = nativeButton.spriteState;
            }
        }
        button.onClick.AddListener(() => onClick());
        var label = MakeSettingsText(image.transform, nativeText, title, 17, SettingsText, alignment);
        Position(label.rectTransform, 0, 0, 1, 1, 8, 1, -8, -1);
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.enableAutoSizing = true;
        label.fontSizeMin = 12;
        label.fontSizeMax = 17;
        return button;
    }

    private static TMP_Text MakeSettingsText(Transform parent, TMP_Text nativeText, string title, float size,
        Color color, TextAlignmentOptions alignment = TextAlignmentOptions.TopLeft)
    {
        var label = MakeRect(parent, "Text").gameObject.AddComponent<TextMeshProUGUI>();
        if (nativeText != null && nativeText.font != null)
        {
            label.font = nativeText.font;
            label.fontSharedMaterial = nativeText.fontSharedMaterial;
        }
        label.fontSize = size;
        label.color = color;
        label.alignment = alignment;
        label.richText = false;
        label.raycastTarget = false;
        label.text = title;
        return label;
    }
}
