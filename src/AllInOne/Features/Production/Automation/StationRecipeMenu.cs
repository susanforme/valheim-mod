using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne;

// Build a single list on demand. Keep the pictured station and revision, never
// re-target a selection if the player turns or another player edits the furnace.
internal static class StationRecipeMenu
{
	private const float Row = 48;
	private static RectTransform root;
	private static ZDO station;
	private static ZDOID target;
	private static int revision, closedFrame = -1;

	internal static bool BlockInput => station != null || closedFrame >= 0 && closedFrame == Time.frameCount;

	internal static void Close()
	{
		if (station == null) return;
		closedFrame = Time.frameCount;
		station = null;
		if (root)
		{
			root.gameObject.SetActive(false);
			Object.Destroy(root.gameObject);
		}
		root = null;
	}

	internal static bool Tick()
	{
		if (station == null)
		{
			if (BlockInput) return true;
			closedFrame = -1;
			return false;
		}
		var player = Player.m_localPlayer;
		if (!player || player.IsDead() || player.IsTeleporting() || !root || !InventoryGui.instance ||
			!station.IsValid() || station.m_uid != target || !ZNetScene.instance.FindInstance(target) ||
			!WorldAccess.Within(player.transform.position, station.GetPosition(), StationState.Reach) ||
			Menu.IsVisible() || ConfigActions.ManagerOpen || Console.IsVisible() || InventoryGui.IsVisible() ||
			TextInput.IsVisible() || UnifiedPopup.IsVisible() || Chat.instance && Chat.instance.HasFocus() ||
			Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(1) || AllInOnePlugin.StationRecipeKey.Value.IsDown())
			Close();
		else if (StationState.Revision(station) != revision)
		{
			Close();
			player.Message(MessageHud.MessageType.Center, Loc.T("production.toggle.denied"));
		}
		return true;
	}

	internal static bool Known(ItemDrop item) => item && Player.m_localPlayer &&
		Player.m_localPlayer.IsKnownMaterial(item.m_itemData.m_shared.m_name);

	internal static ItemDrop Find(string id) => !string.IsNullOrEmpty(id) && ObjectDB.instance &&
		ObjectDB.instance.GetItemPrefab(id) is { } prefab && prefab.TryGetComponent(out ItemDrop item) ? item : null;

	private static void Choose(string input)
	{
		var record = station;
		if (record == null || !record.IsValid() || record.m_uid != target) return;
		Close();
		if (input.Length != 0 && !Known(Find(input)))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, Loc.T("production.recipe.unknown"));
			return;
		}
		if (input != record.GetString(SaveKeys.StationInput))
			StationToggle.Submit(record, revision, input, null);
	}

	internal static void Show(Smelter furnace, ZDO record)
	{
		var gui = InventoryGui.instance;
		if (!gui || UnifiedPopup.IsVisible() || !PrivateArea.CheckAccess(record.GetPosition(), 0f, true)) return;
		var canvas = (RectTransform)gui.m_player.GetComponentInParent<Canvas>(true).rootCanvas.transform;
		var seen = new HashSet<string>();
		var choices = new List<ItemDrop> { null };
		foreach (var recipe in furnace.m_conversion)
			if (recipe != null && Known(recipe.m_from) && recipe.m_to && seen.Add(recipe.m_from.gameObject.name))
				choices.Add(recipe.m_from);

		string current = record.GetString(SaveKeys.StationInput);
		if (choices.Count == 1 || current.Length > 0 && !seen.Contains(current))
		{
			Player.m_localPlayer.Message(MessageHud.MessageType.Center, current.Length == 0
				? Loc.T("production.recipe.none") : Loc.T("production.recipe.unknown"));
			if (current.Length == 0) return;
		}
		station = record;
		target = record.m_uid;
		revision = StationState.Revision(record);
		float width = Mathf.Min(408, canvas.rect.width - 32);
		float height = Mathf.Min(Row * choices.Count, canvas.rect.height - 152, Row * 10);
		root = LineWindow.Rect(canvas, "AllInOne.StationInput", 0, 0, width, height + 120);
		root.anchorMin = root.anchorMax = root.pivot = Vector2.one * .5f;
		LineWindow.Skin(root.gameObject.AddComponent<Image>(), gui.m_player.Find("Bkg")?.GetComponent<Image>());
		var name = PieceLabel.StationName(record);
		var title = name.Length == 0 ? Loc.T("production.recipe.name") :
			PieceLabel.Format(Loc.GameText(furnace.GetComponent<Piece>().m_name), name);
		LineWindow.Label(root, title, 12, 6, width - 24, 44, 24);
		var cancel = ButtonAt(root, 16, height + 60, width - 32, gui.m_takeAllButton);
		LineWindow.Label((RectTransform)cancel.transform, Loc.T("cancel"), 0, 0, width - 32, Row - 4);
		cancel.onClick.AddListener(Close);

		width -= 32;
		var view = LineWindow.Rect(root, "Choices", 16, 52, width, height);
		view.gameObject.AddComponent<RectMask2D>();
		var scroll = view.gameObject.AddComponent<ScrollRect>();
		scroll.viewport = view;
		scroll.horizontal = false;
		scroll.movementType = ScrollRect.MovementType.Clamped;
		var nativeScroll = gui.m_recipeListRoot.GetComponentInParent<ScrollRect>(true);
		scroll.scrollSensitivity = nativeScroll ? nativeScroll.scrollSensitivity : Row;
		scroll.content = LineWindow.Rect(view, "Inputs", 0, 0, width, Row * choices.Count);
		var template = gui.m_recipeElementPrefab ? gui.m_recipeElementPrefab.GetComponent<Button>() : null;
		if (!template || !template.targetGraphic) template = gui.m_takeAllButton;
		for (int i = 0; i < choices.Count; i++)
		{
			var item = choices[i];
			string input = item ? item.gameObject.name : "";
			var button = ButtonAt(scroll.content, 0, i * Row, width, template);
			var row = (RectTransform)button.transform;
			button.onClick.AddListener(() => Choose(input));
			var icon = LineWindow.Rect(row, "Icon", 8, 3, 38, 38).gameObject.AddComponent<Image>();
			icon.preserveAspect = true;
			icon.raycastTarget = false;
			icon.sprite = item ? item.m_itemData.GetIcon() : furnace.GetComponent<Piece>().m_icon;
			icon.enabled = icon.sprite;
			string text = item ? Loc.GameText(item.m_itemData.m_shared.m_name) : Loc.T("production.recipe.any");
			var label = LineWindow.Label(row, text, 52, 0, width - 62, Row - 4, 21, TextAlignmentOptions.Left);
			if (input != current) continue;
			label.color = Jotunn.Managers.GUIManager.Instance.ValheimOrange;
			var mark = LineWindow.Rect(row, "Selected", 0, 0, 4, Row - 4).gameObject.AddComponent<Image>();
			mark.color = label.color;
			mark.raycastTarget = false;
			float offset = Mathf.Clamp((i + .5f) * Row - height / 2, 0, Row * choices.Count - height);
			scroll.content.anchoredPosition = Vector2.up * offset;
		}
	}

	private static Button ButtonAt(Transform parent, float x, float y, float width, Button template)
	{
		var row = LineWindow.Rect(parent, "Button", x, y, width, Row - 4).gameObject;
		var button = row.AddComponent<Button>();
		button.targetGraphic = row.AddComponent<Image>();
		LineWindow.Style(button, template);
		return button;
	}
}
