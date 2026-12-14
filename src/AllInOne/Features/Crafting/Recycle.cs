// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Text;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Recycle
{
	internal sealed class Refund
	{
		internal string Prefab;

		internal string Token;

		internal int Amount;
	}

	internal sealed class Plan
	{
		internal bool Ok;

		internal string Error;

		internal int Consume;

		internal List<Refund> Refunds;
	}

	private static readonly Dictionary<string, Recipe> RecipeCache = new Dictionary<string, Recipe>();

	private static ObjectDB _cachedFor;

	private static ItemDrop.ItemData _target;

	private static float _startTime;

	private static string _blocked;

	private static bool _all;

	private static bool _armed = true;

	private static AccessTools.FieldRef<InventoryGrid, List<InventoryElement>> _elementsRef;

	private static AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> _dragItemRef;

	private static Texture2D _barBg;

	private static Texture2D _barFill;

	private static GUIStyle _label;

	internal static Plan Build(ItemDrop.ItemData item, bool all)
	{
		Plan plan = new Plan();
		if (item == null || item.m_shared == null)
		{
			plan.Error = Loc.T("no_item", "No item");
			return plan;
		}
		if (item.m_equipped)
		{
			plan.Error = Loc.T("equipped", "Equipped");
			return plan;
		}
		if (ObjectDB.instance == null)
		{
			plan.Error = Loc.T("ready", "Not ready");
			return plan;
		}
		Recipe recipe = FindRecipe(item);
		if (recipe == null || recipe.m_resources == null || recipe.m_resources.Length == 0)
		{
			plan.Error = Loc.T("craftable", "Not craftable");
			return plan;
		}
		if (recipe.m_requireOnlyOneIngredient)
		{
			plan.Error = Loc.T("cannot_be_broken_down", "Cannot be broken down");
			return plan;
		}
		int num = Mathf.Max(1, recipe.m_amount);
		int num2 = item.m_stack / num;
		if (num2 < 1)
		{
			plan.Error = Loc.F("needs_n_at_a_time", "Needs {0} at a time", num);
			return plan;
		}
		if (!all)
		{
			num2 = 1;
		}
		float num3 = Mathf.Clamp(AllInOnePlugin.RecycleRate.Value / 100f, 0f, 3f);
		int num4 = Mathf.Max(1, item.m_quality);
		List<Refund> list = new List<Refund>();
		for (int i = 0; i < recipe.m_resources.Length; i++)
		{
			Piece.Requirement requirement = recipe.m_resources[i];
			if (requirement != null && !(requirement.m_resItem == null) && !requirement.m_upgraderResource)
			{
				int num5 = 0;
				for (int j = 1; j <= num4; j++)
				{
					num5 += requirement.GetAmount(j);
				}
				int num6 = Mathf.FloorToInt((float)(num5 * num2) * num3);
				if (num6 > 0)
				{
					list.Add(new Refund
					{
						Prefab = requirement.m_resItem.gameObject.name,
						Token = requirement.m_resItem.m_itemData.m_shared.m_name,
						Amount = num6
					});
				}
			}
		}
		if (list.Count == 0)
		{
			plan.Error = Loc.T("nothing_recover", "Nothing to recover");
			return plan;
		}
		plan.Ok = true;
		plan.Consume = num2 * num;
		plan.Refunds = list;
		return plan;
	}

	private static Recipe FindRecipe(ItemDrop.ItemData item)
	{
		if ((object)_cachedFor != ObjectDB.instance)
		{
			RecipeCache.Clear();
			_cachedFor = ObjectDB.instance;
		}
		string name = item.m_shared.m_name;
		if (RecipeCache.TryGetValue(name, out var value))
		{
			return value;
		}
		Recipe recipe = ObjectDB.instance.GetRecipe(item);
		RecipeCache[name] = recipe;
		return recipe;
	}

	private static bool HasSpace(Inventory inventory, ItemDrop.ItemData item, Plan plan)
	{
		int num = inventory.GetEmptySlots();
		if (plan.Consume >= item.m_stack)
		{
			num++;
		}
		List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
		for (int i = 0; i < plan.Refunds.Count; i++)
		{
			Refund refund = plan.Refunds[i];
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(refund.Prefab);
			if (itemPrefab == null)
			{
				continue;
			}
			ItemDrop component = itemPrefab.GetComponent<ItemDrop>();
			if (component == null || component.m_itemData == null || component.m_itemData.m_shared == null)
			{
				continue;
			}
			int num2 = Mathf.Max(1, component.m_itemData.m_shared.m_maxStackSize);
			string name = component.m_itemData.m_shared.m_name;
			int num3 = 0;
			for (int j = 0; j < allItems.Count; j++)
			{
				ItemDrop.ItemData itemData = allItems[j];
				if (itemData != null && itemData.m_shared != null && !(itemData.m_shared.m_name != name) && itemData.m_quality == 1 && itemData != item)
				{
					num3 += Mathf.Max(0, num2 - itemData.m_stack);
				}
			}
			int num4 = refund.Amount - num3;
			if (num4 > 0)
			{
				num -= Mathf.CeilToInt((float)num4 / (float)num2);
				if (num < 0)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static void Clear()
	{
		_target = null;
		_blocked = null;
	}

	internal static void HandleInput()
	{
		if (AllInOnePlugin.RecycleEnabled == null || !AllInOnePlugin.RecycleEnabled.Value)
		{
			Clear();
			return;
		}
		if (ConfigWindow.AnyOpen)
		{
			Clear();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			Clear();
		}
		else if (!InventoryGui.IsVisible())
		{
			Clear();
		}
		else if (Chat.instance != null && Chat.instance.HasFocus())
		{
			Clear();
		}
		else if (Console.IsVisible())
		{
			Clear();
		}
		else if (TextInput.IsVisible())
		{
			Clear();
		}
		else if (IsDragging())
		{
			Clear();
		}
		else if (!KeyHeld(AllInOnePlugin.RecycleKey.Value))
		{
			_armed = true;
			Clear();
		}
		else
		{
			if (!_armed)
			{
				return;
			}
			ItemDrop.ItemData hoveredItem = GetHoveredItem(localPlayer);
			if (hoveredItem == null)
			{
				Clear();
				return;
			}
			if (SlotLock.IsLocked(hoveredItem.m_gridPos))
			{
				Clear();
				return;
			}
			bool flag = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
			if (hoveredItem != _target || flag != _all)
			{
				_target = hoveredItem;
				_all = flag;
				_startTime = Time.time;
				_blocked = null;
				Plan plan = Build(hoveredItem, flag);
				if (!plan.Ok)
				{
					_blocked = plan.Error;
				}
			}
			if (_blocked == null)
			{
				float num = Mathf.Max(0.1f, AllInOnePlugin.RecycleHoldSeconds.Value);
				if (!(Time.time - _startTime < num))
				{
					Execute(localPlayer, _target, _all);
					_armed = false;
					Clear();
				}
			}
		}
	}

	private static bool KeyHeld(KeyboardShortcut key)
	{
		if (key.MainKey == KeyCode.None || !Input.GetKey(key.MainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in key.Modifiers)
		{
			if (!Input.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}

	private static void Execute(Player player, ItemDrop.ItemData item, bool all)
	{
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return;
		}
		Plan plan = Build(item, all);
		if (!plan.Ok)
		{
			player.Message(MessageHud.MessageType.Center, plan.Error);
			return;
		}
		if (!HasSpace(inventory, item, plan))
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("enough_room", "Not enough room"));
			return;
		}
		string name = item.m_shared.m_name;
		if (!inventory.RemoveItem(item, plan.Consume))
		{
			AllInOnePlugin.Log.LogWarning("Recycle failed: " + name + " could not be removed.");
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < plan.Refunds.Count; i++)
		{
			Refund refund = plan.Refunds[i];
			inventory.AddItem(refund.Prefab, refund.Amount, 1, 0, 0L, "", new Vector2i(-1, -1), cheated: false);
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(", ");
			}
			stringBuilder.Append(refund.Token).Append(" x").Append(refund.Amount);
		}
		player.Message(MessageHud.MessageType.Center, Localization.instance.Localize(Loc.T("broke_down", "Broke down ") + name + " > " + stringBuilder));
		AllInOnePlugin.Log.LogInfo("Recycled: " + name + " x" + plan.Consume);
	}

	private static bool IsDragging()
	{
		if (InventoryGui.instance == null)
		{
			return false;
		}
		if (_dragItemRef == null)
		{
			_dragItemRef = AccessTools.FieldRefAccess<InventoryGui, ItemDrop.ItemData>("m_dragItem");
		}
		if (_dragItemRef == null)
		{
			return false;
		}
		return _dragItemRef(InventoryGui.instance) != null;
	}

	private static ItemDrop.ItemData GetHoveredItem(Player player)
	{
		InventoryGui instance = InventoryGui.instance;
		if (instance == null || instance.m_playerGrid == null)
		{
			return null;
		}
		Inventory inventory = player.GetInventory();
		if (inventory == null)
		{
			return null;
		}
		if (_elementsRef == null)
		{
			_elementsRef = AccessTools.FieldRefAccess<InventoryGrid, List<InventoryElement>>("m_elements");
		}
		if (_elementsRef == null)
		{
			return null;
		}
		List<InventoryElement> list = _elementsRef(instance.m_playerGrid);
		if (list == null)
		{
			return null;
		}
		Vector3 pointerPosition = ZInput.pointerPosition;
		for (int i = 0; i < list.Count; i++)
		{
			InventoryElement inventoryElement = list[i];
			if (inventoryElement == null)
			{
				continue;
			}
			RectTransform elementRectTransform = inventoryElement.GetElementRectTransform();
			if (!(elementRectTransform == null))
			{
				Vector2 point = elementRectTransform.InverseTransformPoint(pointerPosition);
				if (elementRectTransform.rect.Contains(point))
				{
					Vector2i position = inventoryElement.Position;
					return inventory.GetItemAt(position.x, position.y);
				}
			}
		}
		return null;
	}

	private static void EnsureStyles()
	{
		if (_barBg == null)
		{
			_barBg = Solid(new Color(0f, 0f, 0f, 0.75f));
			_barFill = Solid(new Color(1f, 0.78f, 0.35f, 0.95f));
		}
		if (_label == null)
		{
			_label = new GUIStyle(GUI.skin.label);
			_label.fontSize = 13;
			_label.alignment = TextAnchor.MiddleLeft;
			_label.normal.textColor = Color.white;
		}
	}

	private static Texture2D Solid(Color color)
	{
		Texture2D texture2D = new Texture2D(1, 1);
		texture2D.SetPixel(0, 0, color);
		texture2D.Apply();
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		return texture2D;
	}

	internal static void Draw()
	{
		if (_target != null && AllInOnePlugin.RecycleEnabled != null && AllInOnePlugin.RecycleEnabled.Value)
		{
			EnsureStyles();
			Vector2 vector = UiScale.Pointer();
			float num = vector.x + 20f;
			float y = vector.y;
			if (_blocked != null)
			{
				GUIStyle gUIStyle = new GUIStyle(_label);
				gUIStyle.normal.textColor = new Color(1f, 0.55f, 0.45f);
				Vector2 vector2 = gUIStyle.CalcSize(new GUIContent(_blocked));
				GUI.DrawTexture(new Rect(num - 4f, y - 11f, vector2.x + 8f, 22f), _barBg);
				GUI.Label(new Rect(num, y - 10f, vector2.x, 20f), _blocked, gUIStyle);
			}
			else
			{
				float num2 = Mathf.Max(0.1f, AllInOnePlugin.RecycleHoldSeconds.Value);
				float num3 = Mathf.Clamp01((Time.time - _startTime) / num2);
				string text = Localization.instance.Localize(Loc.T("breaking_down", "Breaking down ") + _target.m_shared.m_name) + (_all ? (" x" + _target.m_stack) : "");
				float num4 = Mathf.Max(130f, _label.CalcSize(new GUIContent(text)).x + 8f);
				GUI.DrawTexture(new Rect(num - 4f, y - 26f, num4 + 8f, 44f), _barBg);
				GUI.Label(new Rect(num, y - 24f, num4, 20f), text, _label);
				GUI.DrawTexture(new Rect(num, y, num4, 8f), _barBg);
				GUI.DrawTexture(new Rect(num, y, num4 * num3, 8f), _barFill);
			}
		}
	}

	internal static void AppendTooltip(ItemDrop.ItemData item, ref string tooltip)
	{
		if (AllInOnePlugin.RecycleEnabled == null || !AllInOnePlugin.RecycleEnabled.Value)
		{
			return;
		}
		Plan plan = Build(item, all: false);
		if (!plan.Ok)
		{
			return;
		}
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.Append("\n\n<color=#FFC85A>").Append(Loc.T("break_down", "Break down")).Append(" [")
			.Append(AllInOnePlugin.RecycleKey.Value.MainKey.ToString())
			.Append("]</color>: ");
		for (int i = 0; i < plan.Refunds.Count; i++)
		{
			if (i > 0)
			{
				stringBuilder.Append(", ");
			}
			stringBuilder.Append(plan.Refunds[i].Token).Append(" x").Append(plan.Refunds[i].Amount);
		}
		tooltip += stringBuilder.ToString();
	}
}

[HarmonyPatch(typeof(ItemDrop.ItemData), "GetTooltip", new Type[]
{
	typeof(ItemDrop.ItemData),
	typeof(int),
	typeof(bool),
	typeof(float),
	typeof(int),
	typeof(bool)
})]
internal static class Patch_ItemData_GetTooltip
{
	private static void Postfix(ItemDrop.ItemData item, bool crafting, ref string __result)
	{
		if (!crafting)
		{
			Recycle.AppendTooltip(item, ref __result);
		}
	}
}
