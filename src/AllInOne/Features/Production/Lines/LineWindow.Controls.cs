using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

internal static partial class LineWindow
{
    // Parent directly to the inventory's canvas. GuiScaler already accounts for
    // the player's accessibility setting and both dimensions of the screen.
    internal static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
        rect.gameObject.layer = parent.gameObject.layer;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        Place(rect, x, y, w, h);
        return rect;
    }

    private static void Place(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }

    internal static TMP_Text Label(RectTransform parent, string text, float x, float y, float w, float h,
        float size = 20, TextAlignmentOptions alignment = TextAlignmentOptions.Center)
    {
        var label = Rect(parent, "Text", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        var source = InventoryGui.instance.m_containerName;
        label.font = source.font;
        label.fontSharedMaterial = source.fontSharedMaterial;
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.richText = false;
        label.raycastTarget = false;
        label.color = source.color;
        label.alignment = alignment;
        label.fontSize = size;
        label.text = text;
        return label;
    }

    // Copy only visuals, never craft/take-all click or controller handlers.
    internal static void Skin(Image image, Image source)
    {
        if (!source) { image.color = new Color(.1f, .06f, .03f, .96f); return; }
        image.sprite = source.sprite;
        image.type = source.type;
        image.material = source.material;
        image.color = source.color;
        image.pixelsPerUnitMultiplier = source.pixelsPerUnitMultiplier;
    }

    internal static void Style(Button button, Button template)
    {
        Skin((Image)button.targetGraphic, template.targetGraphic as Image);
        button.transition = template.transition;
        button.spriteState = template.spriteState;
        button.colors = template.colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
    }

    // Rebind just the visible page. Switching lines or refreshing a station
    // must not instantiate a full inventory worth of GameObjects each time.
    private sealed class Cell
    {
        internal RectTransform Root;
        internal TMP_Text Text;
        internal Image Icon;
        internal Button Button;
        internal UITooltip Tip;
        internal Action Action;
        internal Image Selected;
        internal Button Recipe;

        internal Cell(RectTransform parent)
        {
            Root = Rect(parent, "Entry", 0, 0, 1, 1);
            var image = Root.gameObject.AddComponent<Image>();
            Button = Root.gameObject.AddComponent<Button>();
            Button.targetGraphic = image;
            var prefab = InventoryGui.instance.m_recipeElementPrefab;
            if (prefab)
            {
                Recipe = prefab.GetComponent<Button>();
                var selected = prefab.transform.Find("selected")?.GetComponent<Image>();
                if (selected)
                {
                    var border = Rect(Root, "Selected", 0, 0, 0, 0);
                    border.anchorMin = Vector2.zero;
                    border.anchorMax = Vector2.one;
                    Selected = border.gameObject.AddComponent<Image>();
                    Skin(Selected, selected);
                    Selected.raycastTarget = false;
                }
            }
            Button.onClick.AddListener(() => { if (Active) Action?.Invoke(); });
            Text = Label(Root, "", 0, 0, 1, 1);
            Icon = Rect(Root, "Icon", 0, 0, 1, 1).gameObject.AddComponent<Image>();
            Icon.preserveAspect = true;
            Icon.raycastTarget = false;
            var tooltip = InventoryGui.instance.m_repairButton.GetComponent<UITooltip>();
            if (tooltip && tooltip.m_tooltipPrefab)
            {
                Tip = Root.gameObject.AddComponent<UITooltip>();
                Tip.m_tooltipPrefab = tooltip.m_tooltipPrefab;
            }
        }
    }

    private static readonly List<Cell> Cells = new();
    private static int used;
    private static TMP_Text CellAt(float x, float y, float width, float height, string caption, Action action = null,
        Sprite icon = null, bool gold = false, float size = 20, string tip = null, bool recipe = false)
    {
        if (used == Cells.Count) Cells.Add(new Cell(controls));
        var cell = Cells[used++];
        var button = cell.Button;
        Place(cell.Root, x, y, width, height);
        cell.Action = action;
        if (action != null)
        {
            bool useRow = (recipe || icon) && cell.Recipe && cell.Recipe.targetGraphic is Image;
            Style(button, useRow ? cell.Recipe : InventoryGui.instance.m_takeAllButton);
        }
        if (cell.Selected) cell.Selected.enabled = (recipe || icon) && gold && action != null;
        button.enabled = button.targetGraphic.enabled = action != null;
        cell.Icon.enabled = icon;
        cell.Icon.sprite = icon;
        float left = icon ? height + 2 : 5;
        if (icon) Place(cell.Icon.rectTransform, 6, 4, height - 8, height - 8);
        Place(cell.Text.rectTransform, left, 0, width - left - 5, height);
        var label = cell.Text;
        label.text = caption;
        label.fontSize = Mathf.Max(size, Mathf.Min(24, 15 / Mathf.Max(.2f, ui.scaleFactor)));
        label.color = gold ? Jotunn.Managers.GUIManager.Instance.ValheimOrange : Color.white;
        label.alignment = icon ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        if (cell.Tip)
        {
            cell.Tip.enabled = action != null && (tip != null || caption.Length * label.fontSize > width - left);
            cell.Tip.m_text = (tip ?? caption).Replace("<", "‹").Replace(">", "›");
        }
        cell.Root.gameObject.SetActive(true);
        return label;
    }

    private static void FinishCells()
    {
        for (int i = used; i < Cells.Count; i++)
        {
            Cells[i].Action = null;
            Cells[i].Root.gameObject.SetActive(false);
        }
    }
}
