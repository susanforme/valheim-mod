using System;
using System.Collections.Generic;
using EpicLoot.Config;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot.ShardStones;

internal sealed class ShardSlotPanel
{
	private sealed class DragHandle : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler
	{
		public ShardSlotPanel Panel;

		public void OnBeginDrag(PointerEventData eventData)
		{
			Panel?.BeginDrag(eventData);
		}

		public void OnDrag(PointerEventData eventData)
		{
			Panel?.Drag(eventData);
		}

		public void OnEndDrag(PointerEventData eventData)
		{
			Panel?.EndDrag();
		}

		private void OnDisable()
		{
			Panel?.EndDrag();
		}
	}

	private const float Pad = 10f;

	private const float TitleTop = 6f;

	private const float TitleHeight = 30f;

	private const float TitleGap = 2f;

	private const float TitleFontSize = 20f;

	private const int PlayerGridGroup = 1;

	private static readonly Vector2 DefaultOffset = new Vector2(10f, -40f);

	private const float PanelGap = 14f;

	private const float ScreenMargin = 4f;

	private const float MinObstacleSize = 4f;

	private const float BackdropFraction = 0.9f;

	private const float LayoutCheckInterval = 0.25f;

	private static ShardSlotPanel _current;

	private readonly InventoryGui _gui;

	private readonly RectTransform _root;

	private readonly RectTransform _playerPanel;

	private readonly TMP_Text _title;

	private readonly UIGroupHandler _group;

	private readonly Vector3[] _corners = new Vector3[4];

	private readonly List<Rect> _obstacles = new List<Rect>();

	private Vector2 _autoOffset;

	private bool _hasAutoOffset;

	private int _layoutSignature;

	private float _nextLayoutCheck;

	private bool _dragging;

	private Vector2 _dragStartPointer;

	private Vector2 _dragStartTopLeft;

	public InventoryGrid Grid { get; }

	public bool IsAlive => _root != null;

	public bool IsShown
	{
		get
		{
			if (IsAlive)
			{
				return _root.gameObject.activeSelf;
			}
			return false;
		}
	}

	public bool HasFocus
	{
		get
		{
			if (IsAlive)
			{
				return _group.IsActive;
			}
			return false;
		}
	}

	private ShardSlotPanel(InventoryGui gui, RectTransform root, InventoryGrid grid, TMP_Text title, UIGroupHandler group)
	{
		_gui = gui;
		_root = root;
		_playerPanel = gui.m_player;
		_title = title;
		_group = group;
		Grid = grid;
	}

	public static ShardSlotPanel Get(InventoryGui gui)
	{
		if (gui == null)
		{
			return null;
		}
		if (_current != null && _current.IsAlive && _current._gui == gui)
		{
			return _current;
		}
		_current = Build(gui);
		return _current;
	}

	private static ShardSlotPanel Build(InventoryGui gui)
	{
		InventoryGrid playerGrid = gui.m_playerGrid;
		RectTransform player = gui.m_player;
		if (playerGrid == null || playerGrid.m_elementPrefab == null || player == null)
		{
			EpicLoot.LogWarning("The inventory window has no player grid to build the shard slot panel from; shard slots cannot be opened.");
			return null;
		}
		Transform transform = ((player.parent != null) ? player.parent : player);
		GameObject gameObject = new GameObject("EpicLoot_ShardSlots", typeof(RectTransform));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(transform, worldPositionStays: false);
		rectTransform.anchorMin = new Vector2(0f, 1f);
		rectTransform.anchorMax = new Vector2(0f, 1f);
		rectTransform.pivot = new Vector2(0f, 1f);
		if (transform != player)
		{
			rectTransform.SetSiblingIndex(player.GetSiblingIndex() + 1);
		}
		GameObject gameObject2 = null;
		Transform transform2 = player.Find("Bkg");
		if (transform2 != null)
		{
			gameObject2 = UnityEngine.Object.Instantiate(transform2.gameObject, rectTransform);
			gameObject2.name = "Bkg";
			gameObject2.SetActive(value: true);
			gameObject2.transform.SetAsFirstSibling();
		}
		if (gameObject2 == null || gameObject2.GetComponent<Graphic>() == null)
		{
			gameObject2 = new GameObject("DragSurface", typeof(RectTransform), typeof(Image));
			RectTransform rectTransform2 = (RectTransform)gameObject2.transform;
			rectTransform2.SetParent(rectTransform, worldPositionStays: false);
			rectTransform2.anchorMin = Vector2.zero;
			rectTransform2.anchorMax = Vector2.one;
			rectTransform2.offsetMin = Vector2.zero;
			rectTransform2.offsetMax = Vector2.zero;
			rectTransform2.SetAsFirstSibling();
			gameObject2.GetComponent<Image>().color = Color.clear;
		}
		gameObject2.GetComponent<Graphic>().raycastTarget = true;
		DragHandle dragHandle = gameObject2.AddComponent<DragHandle>();
		GameObject gameObject3 = null;
		Transform transform3 = player.Find("selected_frame");
		if (transform3 != null)
		{
			gameObject3 = UnityEngine.Object.Instantiate(transform3.gameObject, rectTransform);
			gameObject3.name = "selected_frame";
			gameObject3.SetActive(value: false);
		}
		TMP_Text tMP_Text = null;
		if (gui.m_containerName != null)
		{
			GameObject gameObject4 = UnityEngine.Object.Instantiate(gui.m_containerName.gameObject, rectTransform);
			gameObject4.name = "Title";
			gameObject4.SetActive(value: true);
			RectTransform rectTransform3 = (RectTransform)gameObject4.transform;
			rectTransform3.anchorMin = new Vector2(0f, 1f);
			rectTransform3.anchorMax = new Vector2(1f, 1f);
			rectTransform3.pivot = new Vector2(0.5f, 1f);
			rectTransform3.anchoredPosition = new Vector2(0f, -6f);
			rectTransform3.sizeDelta = new Vector2(0f, 30f);
			ContentSizeFitter[] components = gameObject4.GetComponents<ContentSizeFitter>();
			for (int i = 0; i < components.Length; i++)
			{
				UnityEngine.Object.Destroy(components[i]);
			}
			tMP_Text = gameObject4.GetComponent<TMP_Text>();
			if (tMP_Text != null)
			{
				tMP_Text.enableAutoSizing = false;
				tMP_Text.fontSize = 20f;
				tMP_Text.textWrappingMode = TextWrappingModes.NoWrap;
				tMP_Text.overflowMode = TextOverflowModes.Ellipsis;
				tMP_Text.alignment = TextAlignmentOptions.Center;
				tMP_Text.raycastTarget = false;
			}
		}
		GameObject gameObject5 = new GameObject("Grid", typeof(RectTransform));
		RectTransform rectTransform4 = (RectTransform)gameObject5.transform;
		rectTransform4.SetParent(rectTransform, worldPositionStays: false);
		rectTransform4.anchorMin = new Vector2(0f, 1f);
		rectTransform4.anchorMax = new Vector2(0f, 1f);
		rectTransform4.pivot = new Vector2(0f, 1f);
		rectTransform4.anchoredPosition = new Vector2(10f, -38f);
		RectTransform rectTransform5 = (RectTransform)new GameObject("Root", typeof(RectTransform)).transform;
		rectTransform5.SetParent(rectTransform4, worldPositionStays: false);
		rectTransform5.anchorMin = Vector2.zero;
		rectTransform5.anchorMax = Vector2.one;
		rectTransform5.pivot = new Vector2(0f, 1f);
		rectTransform5.offsetMin = Vector2.zero;
		rectTransform5.offsetMax = Vector2.zero;
		UIGroupHandler uIGroupHandler = gameObject.AddComponent<UIGroupHandler>();
		uIGroupHandler.m_groupPriority = 1;
		uIGroupHandler.m_enableWhenActiveAndGamepad = gameObject3;
		InventoryGrid inventoryGrid = gameObject5.AddComponent<InventoryGrid>();
		inventoryGrid.m_elementPrefab = playerGrid.m_elementPrefab;
		inventoryGrid.m_elementSpace = playerGrid.m_elementSpace;
		inventoryGrid.m_gridRoot = rectTransform5;
		inventoryGrid.m_tooltipAnchor = playerGrid.m_tooltipAnchor;
		inventoryGrid.m_uiGroup = uIGroupHandler;
		inventoryGrid.m_onSelected = (Action<InventoryGrid, ItemDrop.ItemData, Vector2i, InventoryGrid.Modifier>)Delegate.Combine(inventoryGrid.m_onSelected, new Action<InventoryGrid, ItemDrop.ItemData, Vector2i, InventoryGrid.Modifier>(gui.OnSelectedItem));
		inventoryGrid.m_onRightClick = (Action<InventoryGrid, ItemDrop.ItemData, Vector2i>)Delegate.Combine(inventoryGrid.m_onRightClick, new Action<InventoryGrid, ItemDrop.ItemData, Vector2i>(gui.OnRightClickItem));
		inventoryGrid.m_onReleased = (Action<InventoryGrid, ItemDrop.ItemData, Vector2i>)Delegate.Combine(inventoryGrid.m_onReleased, new Action<InventoryGrid, ItemDrop.ItemData, Vector2i>(gui.OnReleasedItem));
		inventoryGrid.m_onEnter = (Action<InventoryGrid, Vector2i>)Delegate.Combine(inventoryGrid.m_onEnter, new Action<InventoryGrid, Vector2i>(gui.OnEnterElement));
		inventoryGrid.OnSetTouchSelection = (Action<InventoryGrid>)Delegate.Combine(inventoryGrid.OnSetTouchSelection, new Action<InventoryGrid>(gui.SetTouchSelection));
		inventoryGrid.CanDropDragOntoItem = (Func<ItemDrop.ItemData, bool>)Delegate.Combine(inventoryGrid.CanDropDragOntoItem, new Func<ItemDrop.ItemData, bool>(gui.CanDropDragOntoItem));
		gameObject.SetActive(value: false);
		return dragHandle.Panel = new ShardSlotPanel(gui, rectTransform, inventoryGrid, tMP_Text, uIGroupHandler);
	}

	public void Show(string title, int sockets)
	{
		if (IsAlive)
		{
			int num = Mathf.Max(1, sockets);
			float elementSpace = Grid.m_elementSpace;
			float num2 = 20f + (float)num * elementSpace;
			float y = 38f + elementSpace + 10f;
			_root.sizeDelta = new Vector2(num2, y);
			((RectTransform)Grid.transform).sizeDelta = new Vector2(num2 - 20f, elementSpace);
			if (_title != null)
			{
				_title.text = title;
			}
			_hasAutoOffset = false;
			Place();
			_root.gameObject.SetActive(value: true);
			RegisterGroup();
		}
	}

	public void Hide()
	{
		if (IsAlive)
		{
			UnregisterGroup();
			_root.gameObject.SetActive(value: false);
		}
	}

	public void Focus()
	{
		if (IsAlive)
		{
			_gui.SetActiveGroup(_group, false);
		}
	}

	public void Place()
	{
		if (IsAlive && !(_playerPanel == null) && !_dragging)
		{
			RectTransform parent = (RectTransform)_root.parent;
			Vector2 vector = PlayerCorner(parent);
			Vector2 vector2;
			if (ELConfig.ShardSlotPanelPlacement != null && ELConfig.ShardSlotPanelPlacement.Value == ShardSlotPanelPlacement.Manual)
			{
				vector2 = ELConfig.ShardSlotPanelOffset.Value;
			}
			else
			{
				PlaceAutomatically(parent, vector);
				vector2 = _autoOffset;
			}
			SetTopLeft(parent, ClampToScreen(parent, vector + vector2));
		}
	}

	private void PlaceAutomatically(RectTransform parent, Vector2 corner)
	{
		float unscaledTime = Time.unscaledTime;
		if (_hasAutoOffset && unscaledTime < _nextLayoutCheck)
		{
			return;
		}
		_nextLayoutCheck = unscaledTime + 0.25f;
		int num = LayoutSignature(parent);
		if (!_hasAutoOffset || num != _layoutSignature)
		{
			_layoutSignature = num;
			CollectObstacles(parent);
			Vector2 sizeDelta = _root.sizeDelta;
			Rect rect = ScreenBounds(parent, sizeDelta);
			Vector2 topLeft = corner + _autoOffset;
			if (!_hasAutoOffset || !(topLeft.x >= rect.xMin) || !(topLeft.x <= rect.xMax) || !(topLeft.y >= rect.yMin) || !(topLeft.y <= rect.yMax) || !IsFree(PanelRect(topLeft, sizeDelta)))
			{
				_autoOffset = FindFreeSpot(parent, corner, sizeDelta) - corner;
				_hasAutoOffset = true;
				EpicLoot.Log($"[ShardSlotPanel] Placed at {_autoOffset} from the inventory panel's corner, clear of " + $"{_obstacles.Count} other panel parts.");
			}
		}
	}

	private Vector2 FindFreeSpot(RectTransform parent, Vector2 corner, Vector2 size)
	{
		Vector2 preferred = corner + DefaultOffset;
		Rect rect = ScreenBounds(parent, size);
		List<float> list = new List<float>
		{
			preferred.x,
			corner.x + 14f,
			corner.x - size.x,
			rect.xMin,
			rect.xMax
		};
		List<float> list2 = new List<float>
		{
			preferred.y,
			corner.y - 14f,
			rect.yMin,
			rect.yMax
		};
		if (TryRectInSpace(parent, _playerPanel, out var rect2))
		{
			list.Add(rect2.xMin);
			list2.Add(rect2.yMax);
		}
		foreach (Rect obstacle in _obstacles)
		{
			list.Add(obstacle.xMax + 14f);
			list.Add(obstacle.xMin - 14f - size.x);
			list2.Add(obstacle.yMin - 14f);
			list2.Add(obstacle.yMax + 14f + size.y);
		}
		list.Sort((float a, float b) => Mathf.Abs(a - preferred.x).CompareTo(Mathf.Abs(b - preferred.x)));
		list2.Sort((float a, float b) => Mathf.Abs(a - preferred.y).CompareTo(Mathf.Abs(b - preferred.y)));
		Vector2 result = ClampToScreen(parent, preferred);
		float num = float.MaxValue;
		foreach (float item in list)
		{
			float num2 = item - preferred.x;
			if (num2 * num2 >= num)
			{
				break;
			}
			if (item < rect.xMin || item > rect.xMax)
			{
				continue;
			}
			foreach (float item2 in list2)
			{
				float num3 = item2 - preferred.y;
				float num4 = num2 * num2 + num3 * num3;
				if (num4 >= num)
				{
					break;
				}
				if (!(item2 < rect.yMin) && !(item2 > rect.yMax) && IsFree(PanelRect(new Vector2(item, item2), size)))
				{
					result = new Vector2(item, item2);
					num = num4;
					break;
				}
			}
		}
		return result;
	}

	private bool IsFree(Rect panel)
	{
		Rect rect = Rect.MinMaxRect(panel.xMin - 13.5f, panel.yMin - 13.5f, panel.xMax + 13.5f, panel.yMax + 13.5f);
		foreach (Rect obstacle in _obstacles)
		{
			if (rect.Overlaps(obstacle))
			{
				return false;
			}
		}
		return true;
	}

	private void CollectObstacles(RectTransform parent)
	{
		_obstacles.Clear();
		Rect rect = parent.rect;
		Rect clip = new Rect(-1.7014117E+38f, -1.7014117E+38f, float.MaxValue, float.MaxValue);
		foreach (Transform item in parent)
		{
			if (item != _root)
			{
				Collect(parent, item, clip, rect);
			}
		}
	}

	private void Collect(RectTransform parent, Transform node, Rect clip, Rect screen)
	{
		if (!IsShownSubtree(node))
		{
			return;
		}
		AddGraphic(parent, node, clip, screen);
		clip = ClipBy(parent, node, clip);
		foreach (Transform item in node)
		{
			Collect(parent, item, clip, screen);
		}
	}

	private static bool IsShownSubtree(Transform node)
	{
		if (!node.gameObject.activeSelf)
		{
			return false;
		}
		CanvasGroup component = node.GetComponent<CanvasGroup>();
		if (!(component == null) && component.enabled)
		{
			return component.alpha > 0.01f;
		}
		return true;
	}

	private void AddGraphic(RectTransform parent, Transform node, Rect clip, Rect screen)
	{
		Graphic component = node.GetComponent<Graphic>();
		if (component == null || !component.enabled || component.color.a <= 0.01f || (component is TMP_Text tMP_Text && string.IsNullOrEmpty(tMP_Text.text)) || !TryRectInSpace(parent, component.rectTransform, out var rect) || (rect.width >= screen.width * 0.9f && rect.height >= screen.height * 0.9f))
		{
			return;
		}
		rect = Rect.MinMaxRect(Mathf.Max(rect.xMin, clip.xMin), Mathf.Max(rect.yMin, clip.yMin), Mathf.Min(rect.xMax, clip.xMax), Mathf.Min(rect.yMax, clip.yMax));
		if (rect.width < 4f || rect.height < 4f)
		{
			return;
		}
		foreach (Rect obstacle in _obstacles)
		{
			if (rect.xMin >= obstacle.xMin && rect.xMax <= obstacle.xMax && rect.yMin >= obstacle.yMin && rect.yMax <= obstacle.yMax)
			{
				return;
			}
		}
		_obstacles.Add(rect);
	}

	private Rect ClipBy(RectTransform parent, Transform node, Rect clip)
	{
		RectMask2D component = node.GetComponent<RectMask2D>();
		Mask component2 = node.GetComponent<Mask>();
		if ((component == null || !component.enabled) && (component2 == null || !component2.enabled))
		{
			return clip;
		}
		if (!TryRectInSpace(parent, (RectTransform)node, out var rect))
		{
			return clip;
		}
		return Rect.MinMaxRect(Mathf.Max(rect.xMin, clip.xMin), Mathf.Max(rect.yMin, clip.yMin), Mathf.Min(rect.xMax, clip.xMax), Mathf.Min(rect.yMax, clip.yMax));
	}

	private int LayoutSignature(RectTransform parent)
	{
		int num = 17;
		num = num * 31 + Mathf.RoundToInt(parent.rect.width);
		num = num * 31 + Mathf.RoundToInt(parent.rect.height);
		num = num * 31 + Mathf.RoundToInt(_root.sizeDelta.x);
		foreach (Transform item in parent)
		{
			if (item == _root)
			{
				continue;
			}
			num = num * 31 + Fingerprint(item);
			if (!IsShownSubtree(item))
			{
				continue;
			}
			foreach (Transform item2 in item)
			{
				num = num * 31 + Fingerprint(item2);
			}
		}
		return num;
	}

	private static int Fingerprint(Transform node)
	{
		if (!IsShownSubtree(node) || !(node is RectTransform { localPosition: var localPosition, rect: { size: var size } } rectTransform))
		{
			return 0;
		}
		return (((Mathf.RoundToInt(localPosition.x) * 31 + Mathf.RoundToInt(localPosition.y)) * 31 + Mathf.RoundToInt(size.x)) * 31 + Mathf.RoundToInt(size.y)) * 31 + Mathf.RoundToInt(rectTransform.localScale.x * 100f) + 1;
	}

	private bool TryRectInSpace(RectTransform parent, RectTransform target, out Rect rect)
	{
		rect = default;
		if (target == null)
		{
			return false;
		}
		target.GetWorldCorners(_corners);
		float num = float.MaxValue;
		float num2 = float.MaxValue;
		float num3 = float.MinValue;
		float num4 = float.MinValue;
		Vector3[] corners = _corners;
		foreach (Vector3 position in corners)
		{
			Vector3 vector = parent.InverseTransformPoint(position);
			num = Mathf.Min(num, vector.x);
			num2 = Mathf.Min(num2, vector.y);
			num3 = Mathf.Max(num3, vector.x);
			num4 = Mathf.Max(num4, vector.y);
		}
		rect = Rect.MinMaxRect(num, num2, num3, num4);
		if (!float.IsNaN(rect.width) && !float.IsNaN(rect.height) && rect.width > 0f)
		{
			return rect.height > 0f;
		}
		return false;
	}

	private Vector2 PlayerCorner(RectTransform parent)
	{
		_playerPanel.GetWorldCorners(_corners);
		return parent.InverseTransformPoint(_corners[3]);
	}

	private static Rect PanelRect(Vector2 topLeft, Vector2 size)
	{
		return new Rect(topLeft.x, topLeft.y - size.y, size.x, size.y);
	}

	private static Rect ScreenBounds(RectTransform parent, Vector2 size)
	{
		Rect rect = parent.rect;
		float num = rect.xMin + 4f;
		float num2 = rect.yMax - 4f;
		float xmax = Mathf.Max(num, rect.xMax - 4f - size.x);
		float ymin = Mathf.Min(num2, rect.yMin + 4f + size.y);
		return Rect.MinMaxRect(num, ymin, xmax, num2);
	}

	private Vector2 ClampToScreen(RectTransform parent, Vector2 topLeft)
	{
		Rect rect = ScreenBounds(parent, _root.sizeDelta);
		return new Vector2(Mathf.Clamp(topLeft.x, rect.xMin, rect.xMax), Mathf.Clamp(topLeft.y, rect.yMin, rect.yMax));
	}

	private Vector2 TopLeft(RectTransform parent)
	{
		Rect rect = parent.rect;
		return new Vector2(rect.xMin + _root.anchoredPosition.x, rect.yMax + _root.anchoredPosition.y);
	}

	private void SetTopLeft(RectTransform parent, Vector2 topLeft)
	{
		Rect rect = parent.rect;
		Vector2 vector = new Vector2(topLeft.x - rect.xMin, topLeft.y - rect.yMax);
		if (_root.anchoredPosition != vector)
		{
			_root.anchoredPosition = vector;
		}
	}

	private void BeginDrag(PointerEventData data)
	{
		if (IsShown && data.button == PointerEventData.InputButton.Left)
		{
			RectTransform rectTransform = (RectTransform)_root.parent;
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera, out _dragStartPointer))
			{
				_dragStartTopLeft = TopLeft(rectTransform);
				_dragging = true;
			}
		}
	}

	private void Drag(PointerEventData data)
	{
		RectTransform rectTransform = (RectTransform)_root.parent;
		if (_dragging && RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, data.position, data.pressEventCamera, out var localPoint))
		{
			SetTopLeft(rectTransform, ClampToScreen(rectTransform, _dragStartTopLeft + localPoint - _dragStartPointer));
		}
	}

	private void EndDrag()
	{
		if (_dragging)
		{
			_dragging = false;
			if (IsAlive && !(_playerPanel == null))
			{
				RectTransform parent = (RectTransform)_root.parent;
				Vector2 vector = TopLeft(parent) - PlayerCorner(parent);
				ELConfig.ShardSlotPanelOffset.Value = new Vector2(Mathf.Round(vector.x), Mathf.Round(vector.y));
				ELConfig.ShardSlotPanelPlacement.Value = ShardSlotPanelPlacement.Manual;
			}
		}
	}

	private void RegisterGroup()
	{
		if (Array.IndexOf(_gui.m_uiGroups, _group) < 0)
		{
			UIGroupHandler[] array = new UIGroupHandler[_gui.m_uiGroups.Length + 1];
			_gui.m_uiGroups.CopyTo(array, 0);
			array[array.Length - 1] = _group;
			_gui.m_uiGroups = array;
		}
		int num = _gui.m_activeGroup;
		if (num == 0 && !_gui.IsContainerOpen())
		{
			num = 1;
		}
		_gui.SetActiveGroup(num, false);
	}

	private void UnregisterGroup()
	{
		int num = Array.IndexOf(_gui.m_uiGroups, _group);
		if (num >= 0)
		{
			if (_gui.m_activeGroup == num)
			{
				_gui.SetActiveGroup(1, false);
			}
			List<UIGroupHandler> list = new List<UIGroupHandler>(_gui.m_uiGroups);
			list.RemoveAt(num);
			_gui.m_uiGroups = list.ToArray();
			if (_gui.m_activeGroup > num)
			{
				_gui.m_activeGroup--;
			}
		}
	}
}
