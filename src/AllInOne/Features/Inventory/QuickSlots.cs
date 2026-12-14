// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using BepInEx.Configuration;
using HarmonyLib;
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

	private static Texture2D _slotBg;

	internal static bool ModifierHeld
	{
		get
		{
			if (AllInOnePlugin.QuickSlotsEnabled == null || !AllInOnePlugin.QuickSlotsEnabled.Value)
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

	internal static int GetRow(Inventory inventory)
	{
		int value = AllInOnePlugin.QuickSlotRowFromBottom.Value;
		return Mathf.Clamp(EquipmentRow.TargetHeight(inventory) - value, 1, inventory.GetHeight() - 1);
	}

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.QuickSlotsEnabled.Value || ConfigWindow.AnyOpen || BuildCamera.IsActive)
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
		int num = Mathf.Min(8, inventory.GetWidth());
		int num2 = 0;
		for (int i = 0; i < num; i++)
		{
			KeyCode keyCode = SlotKey(i);
			if (keyCode != KeyCode.None && Input.GetKeyDown(keyCode))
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
			player.Message(MessageHud.MessageType.Center, Loc.F("quick_slot_empty", "Quick slot {0} is empty", i + 1));
		}
		else
		{
			player.UseItem(inventory, itemAt, fromInventoryGui: false);
		}
	}

	private static string Hint(int i)
	{
		KeyCode keyCode = SlotKey(i);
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
		Color color = new Color(0f, 0f, 0f, Mathf.Clamp01(AllInOnePlugin.QuickSlotBarOpacity.Value));
		for (int i = 0; i < num; i++)
		{
			Rect rect = new Rect(num6 + (float)i * (value + num2), y, value, value);
			if (color.a > 0f)
			{
				Color color2 = GUI.color;
				GUI.color = color;
				GUI.DrawTexture(rect, _slotBg);
				GUI.color = color2;
			}
			ItemDrop.ItemData itemAt = inventory.GetItemAt(i, row);
			if (itemAt != null)
			{
				DrawIcon(rect, itemAt);
				if (itemAt.m_stack > 1)
				{
					OutlinedLabel(new Rect(rect.x + 2f, rect.yMax - (float)num4 - 6f, rect.width - 5f, (float)num4 + 4f), itemAt.m_stack.ToString(), _countStyle);
				}
			}
			OutlinedLabel(new Rect(rect.x + 3f, rect.y + 2f, rect.width - 6f, (float)num5 + 4f), Hint(i), _hintStyle);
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
		if (_slotBg == null)
		{
			_slotBg = new Texture2D(1, 1);
			_slotBg.SetPixel(0, 0, Color.white);
			_slotBg.Apply();
		}
		if (_countStyle == null)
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
		if (_hintStyle == null)
		{
			_hintStyle = new GUIStyle(GUI.skin.label);
			_hintStyle.alignment = TextAnchor.UpperLeft;
			_hintStyle.clipping = TextClipping.Clip;
			_hintStyle.wordWrap = false;
			_hintStyle.fontSize = 11;
			_hintStyle.normal.textColor = new Color(1f, 0.83f, 0.45f);
			_hintStyle.padding = new RectOffset(0, 0, 0, 0);
		}
		if (_shadowStyle == null)
		{
			_shadowStyle = new GUIStyle(GUI.skin.label);
			_shadowStyle.padding = new RectOffset(0, 0, 0, 0);
			_shadowStyle.clipping = TextClipping.Overflow;
			_shadowStyle.wordWrap = false;
			_shadowStyle.normal.textColor = new Color(0f, 0f, 0f, 0.9f);
		}
	}
}

[HarmonyPatch(typeof(Player), "UseHotbarItem")]
internal static class Patch_Player_UseHotbarItem
{
	private static bool Prefix()
	{
		return !QuickSlots.ModifierHeld;
	}
}
