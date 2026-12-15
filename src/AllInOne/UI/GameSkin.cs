using System;
using System.Collections.Generic;
using Jotunn.Managers;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace AllInOne;

// IMGUI needs standalone textures. Resolve the same sprites that Valheim uses for
// its canvas controls, retaining their nine-slice borders even in a packed atlas.
internal static class GameSkin
{
	private static readonly List<Texture2D> copies = new();
	private static GUISkin skin;
	private static string language;
	private static InventoryGui inventory;
	private static Font unicode;
	internal static GUIStyle Wood, Inset, Slot, Checkbox, Checkmark, PortalRow, PortalSelected;
	internal static GUIStyle Title, Description, Row, Selected, Center, Warning, PortalName, Distance, Caption;
	internal static Color Gold => new(1f, .68f, .24f);

	internal readonly struct Scope : IDisposable
	{
		private readonly GUISkin previous;
		internal Scope(GUISkin next)
		{
			previous = GUI.skin;
			GUI.skin = next;
		}
		public void Dispose() => GUI.skin = previous;
	}

	internal static Scope Use()
	{
		Ensure();
		return new Scope(skin);
	}

	internal static void Reset()
	{
		if (skin) Object.Destroy(skin);
		skin = null;
		inventory = null;
		foreach (var copy in copies) if (copy) Object.Destroy(copy);
		copies.Clear();
	}

	internal static void Ensure()
	{
		if (skin && ReferenceEquals(inventory, InventoryGui.instance) && language == Loc.CurrentLanguage) return;
		Reset();
		inventory = InventoryGui.instance;
		language = Loc.CurrentLanguage;
		skin = Object.Instantiate(GUI.skin);
		skin.hideFlags = HideFlags.HideAndDontSave;

		// Custom drawers can also open at the main menu, before InventoryGui exists.
		var sprites = new Dictionary<string, Sprite>(StringComparer.OrdinalIgnoreCase);
		foreach (var sprite in Resources.FindObjectsOfTypeAll<Sprite>())
			if (sprite) sprites[sprite.name] = sprite;
		Sprite Find(params string[] names)
		{
			foreach (var name in names) if (sprites.TryGetValue(name, out var sprite) && sprite.texture) return sprite;
			return null;
		}

		var gui = GUIManager.Instance;
		if (language == "Chinese" && !unicode) unicode = GameplayWindows.LoadOSFont();
		var font = language == "Chinese" && unicode ? unicode : gui.AveriaSerif;
		var bold = language == "Chinese" && unicode ? unicode : gui.AveriaSerifBold;
		var cream = new Color(1f, .93f, .78f);
		skin.label = Text(font, 16, cream, TextAnchor.MiddleLeft);
		Title = Text(bold, 26, gui.ValheimOrange, TextAnchor.MiddleCenter);
		Description = Text(font, 14, new Color(.91f, .81f, .65f), TextAnchor.MiddleLeft);
		Description.wordWrap = true;
		Center = Text(font, 16, cream, TextAnchor.MiddleCenter);
		Warning = Text(font, 16, new Color(1f, .55f, .4f), TextAnchor.MiddleCenter);

		Caption = Text(font, 18, Gold, TextAnchor.MiddleLeft);
		PortalName = Text(font, 17, cream, TextAnchor.MiddleLeft);
		PortalName.richText = true;
		Distance = Text(font, 15, new Color(.92f, .8f, .59f), TextAnchor.MiddleRight);
		Checkbox = Surface(Find("checkbox", "sunken"), new Color(.12f, .07f, .03f), 4);
		Checkmark = Surface(Find("checkbox_marker"), Gold, 0);
		var wood = Find("woodpanel_settings", "woodpanel_crafting_240", "woodpanel_trophys");
		Wood = Surface(wood, new Color(.21f, .12f, .065f), 16);
		Inset = Surface(Find("sunken", "text_field", "panel_interior_bkg_128"), new Color(.09f, .055f, .03f), 6);
		Slot = Surface(Find("item_background_sunken", "item_background", "inventory_slot"), new Color(.19f, .12f, .07f), 6);
		var button = inventory ? inventory.m_takeAllButton : null;
		var normal = button && button.targetGraphic is Image image ? image.sprite : null;
		if (!normal) normal = Find("button_small", "button", "menu_button");
		var hover = button ? button.spriteState.highlightedSprite : null;
		if (!hover) hover = Find("button_small_highlight", "button_highlight");
		var press = button ? button.spriteState.pressedSprite : null;
		if (!press) press = Find("button_small_pressed");
		var action = Surface(normal, new Color(.36f, .21f, .1f), 7);
		action.font = bold;
		action.fontSize = 16;
		action.alignment = TextAnchor.MiddleCenter;
		action.padding = new RectOffset(6, 6, 4, 4);
		action.margin = new RectOffset(2, 2, 2, 2);
		action.normal.textColor = cream;
		action.hover.background = Extract(hover) ?? action.normal.background;
		action.hover.textColor = Color.white;
		action.active.background = Extract(press) ?? action.hover.background;
		action.active.textColor = Gold;
		action.focused = action.hover;
		action.onNormal = action.onHover = action.onActive = action.onFocused = action.active;
		skin.button = action;
		skin.box = new GUIStyle(Inset) { font = font, fontSize = 15, alignment = TextAnchor.MiddleCenter };
		skin.textField = new GUIStyle(Inset)
		{
			font = font, fontSize = 16, alignment = TextAnchor.MiddleLeft, stretchWidth = true, padding = new RectOffset(5, 5, 4, 4)
		};
		skin.textField.focused.textColor = Color.white;
		skin.settings.cursorColor = Gold;
		skin.settings.selectionColor = new Color(.78f, .43f, .09f, .65f);

		Row = new GUIStyle(skin.label) { padding = new RectOffset(12, 12, 0, 0) };
		Row.hover.background = Row.active.background = Solid(new Color(1f, .68f, .24f, .16f));
		Row.hover.textColor = Row.active.textColor = Color.white;
		Selected = new GUIStyle(Row);
		Selected.normal.background = Solid(new Color(1f, .58f, .08f, .26f));
		Selected.normal.textColor = Gold;
		// XPortal uses opaque grey rows even when other gameplay windows are translucent.
		PortalRow = Surface(null, new Color(.25f, .25f, .25f), 0);
		PortalSelected = Surface(null, new Color(.3f, .3f, .3f), 0);
		PortalRow.hover.background = PortalRow.active.background = PortalSelected.normal.background;
		var track = Surface(Find("scrollbar_bkg"), new Color(.11f, .065f, .03f), 3);
		var handle = Surface(Find("scrollbar_handle"), new Color(.87f, .58f, .25f), 4);
		skin.verticalScrollbar = new GUIStyle(track) { fixedWidth = 14, padding = new RectOffset(2, 2, 2, 2) };
		skin.verticalScrollbarThumb = new GUIStyle(handle) { fixedWidth = 10, stretchHeight = true };
		skin.verticalScrollbarUpButton = new GUIStyle();
		skin.verticalScrollbarDownButton = new GUIStyle();
		skin.scrollView = new GUIStyle();
		skin.horizontalSlider = new GUIStyle(track) { fixedHeight = 10 };
		skin.horizontalSliderThumb = new GUIStyle(handle) { fixedWidth = 12, fixedHeight = 16 };
		skin.toggle = new GUIStyle(Row) { padding = new RectOffset(32, 4, 5, 5), stretchWidth = true };
		skin.toggle.onNormal = skin.toggle.normal;
		skin.toggle.onHover = skin.toggle.hover;
		skin.toggle.onActive = skin.toggle.active;
		skin.toggle.onNormal.textColor = Gold;
	}

	internal static void DrawCheck(Rect area, bool value)
	{
		GUI.Label(area, GUIContent.none, Checkbox);
		if (!value) return;
		var before = GUI.color;
		GUI.color = Gold;
		GUI.Label(new Rect(area.x + 3, area.y + 3, area.width - 6, area.height - 6), GUIContent.none, Checkmark);
		GUI.color = before;
	}

	internal static bool Toggle(bool value, string caption)
	{
		bool next = GUILayout.Toggle(value, caption);
		if (Event.current.type == EventType.Repaint)
		{
			var area = GUILayoutUtility.GetLastRect();
			DrawCheck(new Rect(area.x + 4, area.center.y - 10, 20, 20), next);
		}
		return next;
	}

	private static GUIStyle Text(Font font, int size, Color color, TextAnchor alignment)
	{
		var style = new GUIStyle { font = font, fontSize = size, alignment = alignment, clipping = TextClipping.Clip };
		style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = color;
		return style;
	}

	private static GUIStyle Surface(Sprite sprite, Color fallback, int edge)
	{
		var background = sprite ? Extract(sprite) : null;
		if (!background) background = Solid(fallback);
		var border = sprite ? sprite.border : Vector4.zero;
		int Side(float value, int size) => Mathf.Min(value > 0 ? Mathf.RoundToInt(value) : edge, size / 2);
		var style = new GUIStyle
		{
			border = new RectOffset(Side(border.x, background.width), Side(border.z, background.width),
				Side(border.w, background.height), Side(border.y, background.height)),
			clipping = TextClipping.Clip
		};
		style.normal.background = style.hover.background = style.active.background = style.focused.background = background;
		style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = Color.white;
		return style;
	}

	private static Texture2D Solid(Color color)
	{
		var texture = new Texture2D(1, 1);
		texture.SetPixel(0, 0, color);
		texture.Apply();
		texture.hideFlags = HideFlags.HideAndDontSave;
		copies.Add(texture);
		return texture;
	}

	private static Texture2D Extract(Sprite sprite)
	{
		if (!sprite) return null;
		var source = sprite.texture;
		if (!source || sprite.packed && (sprite.packingMode == SpritePackingMode.Tight || sprite.packingRotation != SpritePackingRotation.None)) return null;
		var rect = sprite.textureRect;
		if (rect.width < 1 || rect.height < 1) return null;
		if (rect.width == source.width && rect.height == source.height) return source;
		var previous = RenderTexture.active;
		int width = Mathf.RoundToInt(rect.width), height = Mathf.RoundToInt(rect.height);
		var buffer = RenderTexture.GetTemporary(width, height, 0);
		try
		{
			var size = new Vector2(source.width, source.height);
			Graphics.Blit(source, buffer, rect.size / size, rect.position / size);
			RenderTexture.active = buffer;
			var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
			{
				wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave
			};
			copies.Add(texture);
			texture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
			texture.Apply(false, true);
			return texture;
		}
		finally
		{
			RenderTexture.active = previous;
			RenderTexture.ReleaseTemporary(buffer);
		}
	}
}
