// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using AllInOne.Display;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class QuickSlots
{
	private const int SlotCount = 8;

	private static readonly KeyCode[] NumberKeys = new KeyCode[8]
	{
		KeyCode.Alpha1,
		KeyCode.Alpha2,
		KeyCode.Alpha3,
		KeyCode.Alpha4,
		KeyCode.Alpha5,
		KeyCode.Alpha6,
		KeyCode.Alpha7,
		KeyCode.Alpha8
	};

	private static GUIStyle _countStyle;

	private static GUIStyle _hintStyle;

	private static GUIStyle _shadowStyle;

	private static readonly QualityLabel[] QualityLabels = new QualityLabel[SlotCount];
	private static readonly HudCount[] StackCounts = new HudCount[SlotCount];
	private static readonly (KeyCode Key, string Label)[] Hints = new (KeyCode, string)[SlotCount];

	private struct QualityLabel
	{
		private (int level, int revision, float size, string key, Font font, bool stacked) last;
		private GUIStyle style;
		private string text;
		private Rect bounds;

		internal void Draw(Rect slot, ItemDrop.ItemData item, string key)
		{
			if (Event.current.type != EventType.Repaint || !ItemIcon.ShowHotbarQuality(item)) return;
			var state = (item.m_quality, ItemIcon.Symbols.Revision, slot.width, key, _hintStyle.font, item.m_stack > 1);
			if (state != last)
			{
				last = state;
				var keySize = _hintStyle.CalcSize(new GUIContent(key));
				var area = new QualityArea(slot.width, slot.height, keySize.x, keySize.y, freeBottom: item.m_stack <= 1);
				style ??= new GUIStyle(_hintStyle) { alignment = TextAnchor.UpperRight, richText = false };
				style.font = _hintStyle.font;
				style.normal.textColor = DisplayModule.itemQualitySymbolColor.Value;
				style.fontSize = Mathf.Clamp(Mathf.RoundToInt(DisplayModule.itemQualitySymbolSize.Value), 1, 80);
				var stars = ItemIcon.Symbols.Stars(item.m_quality);
				text = stars ?? ItemIcon.Symbols.Numeric(item.m_quality);
				var size = style.CalcSize(new GUIContent(text));
				if (area.Scale(size.x, size.y) < .75f && item.m_quality > 1 && stars != null)
				{
					text = ItemIcon.Symbols.Numeric(item.m_quality);
					size = style.CalcSize(new GUIContent(text));
				}
				style.fontSize = Mathf.FloorToInt(style.fontSize * area.Scale(size.x, size.y));
				bounds = new Rect(area.Right - area.Width, area.Top, area.Width, area.Height);
			}
			if (style.fontSize > 0)
				OutlinedLabel(new Rect(slot.x + bounds.x, slot.y + bounds.y, bounds.width, bounds.height), text, style);
		}
	}

	internal static bool ModifierHeld
	{
		get
		{
			if (!Settings.Ready || AllInOnePlugin.QuickSlotsEnabled?.Value != true || Player.m_localPlayer == null || GetRow(Player.m_localPlayer.GetInventory()) < 0)
			{
				return false;
			}
			KeyCode mainKey = AllInOnePlugin.QuickSlotModifier.Value.MainKey;
			if (mainKey != KeyCode.None)
			{
				return Input.GetKey(mainKey);
			}
			return false;
		}
	}

	private static int GetRow(Inventory inventory) => EquipmentRow.Layout(inventory).QuickRow;

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.QuickSlotsEnabled.Value || GameplayWindows.AnyOpen || BuildCamera.IsActive)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || (Chat.instance != null && Chat.instance.HasFocus()) || Console.IsVisible() || TextInput.IsVisible())
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (inventory == null)
		{
			return;
		}
		int row = GetRow(inventory);
		if (row < 0) return;
		int num = Mathf.Min(8, inventory.GetWidth());
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			KeyCode keyCode = SlotKey(i);
			if (keyCode != KeyCode.None && AllInOnePlugin.QuickSlotKeys[i].Value.IsDown())
			{
				Use(localPlayer, inventory, i, row);
				num2 |= 1 << i;
			}
		}
		KeyCode mainKey = AllInOnePlugin.QuickSlotModifier.Value.MainKey;
		if (mainKey != KeyCode.None && !Input.GetKey(mainKey))
		{
			return;
		}
		for (int j = 0; j < num; j++)
		{
			if ((num2 & (1 << j)) == 0 && Input.GetKeyDown(NumberKeys[j]))
			{
				Use(localPlayer, inventory, j, row);
			}
		}
	}

	internal static KeyCode SlotKey(int i)
	{
		ConfigEntry<KeyboardShortcut>[] quickSlotKeys = AllInOnePlugin.QuickSlotKeys;
		if (quickSlotKeys == null || i >= quickSlotKeys.Length || quickSlotKeys[i] == null)
		{
			return KeyCode.None;
		}
		return quickSlotKeys[i].Value.MainKey;
	}

	private static void Use(Player player, Inventory inventory, int i, int row)
	{
		ItemDrop.ItemData itemAt = inventory.GetItemAt(i, row);
		if (itemAt == null)
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("quick_slot_empty", i + 1));
		}
		else
		{
			player.UseItem(inventory, itemAt, fromInventoryGui: false);
		}
	}

	private static string Hint(int i)
	{
		KeyCode keyCode = SlotKey(i);
		if (Hints[i].Label == null || Hints[i].Key != keyCode)
			Hints[i] = (keyCode, FormatHint(i, keyCode));
		return Hints[i].Label;
	}

	private static string FormatHint(int i, KeyCode keyCode)
	{
		if (keyCode == KeyCode.None)
		{
			return (i + 1).ToString();
		}
		string text = keyCode.ToString();
		if (text.StartsWith("Alpha"))
		{
			return text.Substring(5);
		}
		if (text.StartsWith("Keypad"))
		{
			return "N" + text.Substring(6);
		}
		if (text.StartsWith("Mouse"))
		{
			return "M" + text.Substring(5);
		}
		return text;
	}

	internal static void Draw()
	{
		if (!AllInOnePlugin.QuickSlotsEnabled.Value || !AllInOnePlugin.ShowQuickSlotBar.Value || (AllInOnePlugin.QuickSlotBarHideInInventory.Value && InventoryGui.IsVisible()))
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return;
		}
		Inventory inventory = localPlayer.GetInventory();
		if (inventory == null)
		{
			return;
		}
		EnsureStyles();
		int row = GetRow(inventory);
		if (row < 0) return;
		int num = Mathf.Min(8, inventory.GetWidth());
		float value = AllInOnePlugin.QuickSlotBarSize.Value;
		float num2 = 4f;
		float num3 = (float)num * (value + num2) - num2;
		int num4 = Mathf.RoundToInt(Mathf.Clamp(value * 0.24f, 10f, 20f));
		int num5 = Mathf.RoundToInt(Mathf.Clamp(value * 0.22f, 9f, 18f));
		_countStyle.fontSize = num4;
		_hintStyle.fontSize = num5;
		float num6 = AllInOnePlugin.QuickSlotBarX.Value * ((float)Screen.width - num3);
		float y = AllInOnePlugin.QuickSlotBarY.Value * ((float)Screen.height - value);
		Color color = new Color(1f, 1f, 1f, Mathf.Clamp01(AllInOnePlugin.QuickSlotBarOpacity.Value));
		for (int i = 0; i < num; i++)
		{
			Rect rect = new Rect(num6 + (float)i * (value + num2), y, value, value);
			if (color.a > 0f)
			{
				Color color2 = GUI.color;
				GUI.color = color;
				GUI.Label(rect, GUIContent.none, GameSkin.Slot);
				GUI.color = color2;
			}
			string hint = Hint(i);
			ItemDrop.ItemData itemAt = inventory.GetItemAt(i, row);
			if (itemAt != null)
			{
				DrawIcon(rect, itemAt);
				QualityLabels[i].Draw(rect, itemAt, hint);
				if (itemAt.m_stack > 1)
				{
					OutlinedLabel(new Rect(rect.x + 2f, rect.yMax - (float)num4 - 6f, rect.width - 5f, (float)num4 + 4f), StackCounts[i].Format(itemAt.m_stack), _countStyle);
				}
			}
			OutlinedLabel(new Rect(rect.x + 3f, rect.y + 2f, rect.width - 6f, (float)num5 + 4f), hint, _hintStyle);
		}
	}

	private static void DrawIcon(Rect slot, ItemDrop.ItemData item)
	{
		Sprite icon = item.GetIcon();
		if (!(icon == null) && !(icon.texture == null))
		{
			Rect textureRect = icon.textureRect;
			Texture2D texture = icon.texture;
			GUI.DrawTextureWithTexCoords(texCoords: new Rect(textureRect.x / (float)texture.width, textureRect.y / (float)texture.height, textureRect.width / (float)texture.width, textureRect.height / (float)texture.height), position: new Rect(slot.x + 3f, slot.y + 3f, slot.width - 6f, slot.height - 6f), image: texture);
		}
	}

	private static void OutlinedLabel(Rect rect, string text, GUIStyle style)
	{
		_shadowStyle.fontSize = style.fontSize;
		_shadowStyle.fontStyle = style.fontStyle;
		_shadowStyle.alignment = style.alignment;
		_shadowStyle.clipping = style.clipping;
		for (int i = 0; i < 4; i++)
		{
			float num = (((i & 1) == 0) ? (-1f) : 1f);
			float num2 = (((i & 2) == 0) ? (-1f) : 1f);
			GUI.Label(new Rect(rect.x + num, rect.y + num2, rect.width, rect.height), text, _shadowStyle);
		}
		GUI.Label(rect, text, style);
	}

	private static void EnsureStyles()
	{
		if (_countStyle == null || _countStyle.font != GUI.skin.label.font)
		{
			_countStyle = new GUIStyle(GUI.skin.label);
			_countStyle.alignment = TextAnchor.LowerRight;
			_countStyle.fontSize = 12;
			_countStyle.fontStyle = FontStyle.Bold;
			_countStyle.normal.textColor = Color.white;
			_countStyle.padding = new RectOffset(0, 0, 0, 0);
			_countStyle.clipping = TextClipping.Overflow;
			_countStyle.wordWrap = false;
		}
		if (_hintStyle == null || _hintStyle.font != GUI.skin.label.font)
		{
			_hintStyle = new GUIStyle(GUI.skin.label);
			_hintStyle.alignment = TextAnchor.UpperLeft;
			_hintStyle.clipping = TextClipping.Clip;
			_hintStyle.wordWrap = false;
			_hintStyle.fontSize = 11;
			_hintStyle.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_hintStyle.padding = new RectOffset(0, 0, 0, 0);
		}
		if (_shadowStyle == null || _shadowStyle.font != GUI.skin.label.font)
		{
			_shadowStyle = new GUIStyle(GUI.skin.label);
			_shadowStyle.padding = new RectOffset(0, 0, 0, 0);
			_shadowStyle.clipping = TextClipping.Overflow;
			_shadowStyle.wordWrap = false;
			_shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.9f);
		}
	}
}
