using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AllInOne.Storage;

// Use the inventory's artwork without cloning the split stack controller, bindings or button events.
internal sealed class TrashDialog
{
	private static TrashDialog current;
	private static int closedFrame = -1;
	private readonly GameObject overlay;
	private readonly Player player;
	private readonly Action confirm;
	private readonly TMP_Text cancelLabel, destroyLabel;
	private bool destroySelected;

	internal static bool Open => current != null && current.overlay;
	internal static bool BlocksInput => Open || closedFrame == Time.frameCount;

	internal static void Show(Sprite icon, string message, Action confirm)
	{
		if (BlocksInput || !InventoryGui.instance || !InventoryGui.IsVisible()) return;
		current = new TrashDialog(icon, message, confirm);
		current.overlay.SetActive(true);
	}

	private TrashDialog(Sprite icon, string message, Action confirm)
	{
		player = Player.m_localPlayer;
		this.confirm = confirm;
		var gui = InventoryGui.instance;
		var root = Rect(gui.transform, "AllInOne.TrashDialog", 0, 0, 0, 0);
		overlay = root.gameObject;
		overlay.SetActive(false);
		root.anchorMin = Vector2.zero;
		root.anchorMax = Vector2.one;
		var shade = overlay.AddComponent<Image>();
		shade.color = new Color(0, 0, 0, .5f);
		shade.raycastTarget = true;
		var panel = Rect(root, "Panel", 0, 0, 420, 194);
		var background = panel.gameObject.AddComponent<Image>();
		var style = gui.m_player.Find("Bkg")?.GetComponent<Image>();
		if (style)
		{
			background.sprite = style.sprite;
			background.type = style.type;
			background.color = style.color;
			background.pixelsPerUnitMultiplier = style.pixelsPerUnitMultiplier;
		}
		else background.color = new Color(.13f, .1f, .07f, 1f);
		var picture = Rect(panel, "Icon", -147, 30, 62, 62).gameObject.AddComponent<Image>();
		picture.sprite = icon;
		picture.preserveAspect = true;
		Label(panel, message, 39, 30, 280, 88);
		cancelLabel = Choice(panel, -94, Loc.T("cancel"), () => Close(false));
		destroyLabel = Choice(panel, 94, Loc.T("token.quickstackstore_trashconfirmationokaybutton"), () => Close(true));
		Select(false);
	}

	private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
	{
		var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
		rect.gameObject.layer = parent.gameObject.layer;
		rect.SetParent(parent, false);
		rect.anchoredPosition = new Vector2(x, y);
		rect.sizeDelta = new Vector2(width, height);
		return rect;
	}

	private static TMP_Text Label(RectTransform parent, string text, float x, float y, float width, float height)
	{
		var label = Rect(parent, "Text", x, y, width, height).gameObject.AddComponent<TextMeshProUGUI>();
		var source = InventoryGui.instance.m_containerName;
		label.font = source.font;
		label.fontSharedMaterial = source.fontSharedMaterial;
		label.alignment = TextAlignmentOptions.Center;
		label.enableAutoSizing = true;
		label.fontSizeMin = 12;
		label.fontSizeMax = 22;
		label.richText = false;
		label.raycastTarget = false;
		label.text = text;
		return label;
	}

	private static TMP_Text Choice(RectTransform panel, float x, string text, UnityEngine.Events.UnityAction action)
	{
		var rect = Rect(panel, "Choice", x, -48, 166, 46);
		var image = rect.gameObject.AddComponent<Image>();
		var template = InventoryGui.instance.m_takeAllButton;
		if (template.targetGraphic is Image style)
		{
			image.sprite = style.sprite;
			image.type = style.type;
			image.color = style.color;
		}
		else image.color = new Color(.3f, .24f, .16f);
		var button = rect.gameObject.AddComponent<Button>();
		button.targetGraphic = image;
		button.colors = template.colors;
		button.navigation = new Navigation { mode = Navigation.Mode.None };
		button.onClick.AddListener(action);
		return Label(rect, text, 0, 0, 150, 40);
	}

	private void Select(bool destroy)
	{
		destroySelected = destroy;
		cancelLabel.color = destroy ? Color.white : new Color(1, .8f, .3f);
		destroyLabel.color = destroy ? new Color(1, .8f, .3f) : new Color(1, .45f, .32f);
	}

	internal static void Cancel() => current?.Close(false);

	private void Close(bool destroy)
	{
		// Destroy is deferred by Unity. Invalidate both buttons before invoking any inventory code.
		if (current != this) return;
		current = null;
		closedFrame = Time.frameCount;
		if (!overlay) return;
		overlay.SetActive(false);
		Object.Destroy(overlay);
		if (destroy && Valid()) confirm();
	}

	private bool Valid() => Settings.Ready && player && player == Player.m_localPlayer &&
		!player.IsDead() && !player.IsTeleporting() && InventoryGui.instance && InventoryGui.IsVisible() &&
		Application.isFocused && !Menu.IsVisible() && !Console.IsVisible() && !GameplayWindows.AnyOpen;

	internal static bool HandleInput()
	{
		if (current == null) return closedFrame != Time.frameCount;
		if (!Open || !current.Valid() || Input.GetKeyDown(KeyCode.Escape) ||
			ZInput.GetButtonDown("Inventory") || ZInput.GetButtonDown("JoyButtonB"))
			Cancel();
		else if (ZInput.IsGamepadActive())
		{
			if (ZInput.GetButtonDown("JoyDPadLeft")) current.Select(false);
			else if (ZInput.GetButtonDown("JoyDPadRight")) current.Select(true);
			else if (ZInput.GetButtonDown("JoyButtonA")) current.Close(current.destroySelected);
		}
		return false;
	}
}
