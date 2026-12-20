using System;
using EpicLoot.Config;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot;

internal class TraderPanelDrag : MonoBehaviour
{
	private class DragSurface : MonoBehaviour, IBeginDragHandler, IEventSystemHandler, IDragHandler, IEndDragHandler, IPointerEnterHandler, IPointerExitHandler
	{
		public TraderPanelDrag Owner;

		public bool IsHandle;

		public void OnBeginDrag(PointerEventData eventData)
		{
			Owner.BeginDrag(eventData);
		}

		public void OnDrag(PointerEventData eventData)
		{
			Owner.Drag(eventData);
		}

		public void OnEndDrag(PointerEventData eventData)
		{
			if (eventData.button == Owner._dragButton)
			{
				Owner.EndDrag();
			}
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			if (IsHandle)
			{
				Owner._handleHovered = true;
			}
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			if (IsHandle)
			{
				Owner._handleHovered = false;
			}
		}
	}

	private const float HandleSize = 26f;

	private const float HandleInset = 10f;

	private static readonly Color HandleColor = new Color(1f, 0.92f, 0.78f, 0.75f);

	private static readonly Color HandleActiveColor = new Color(1f, 0.75f, 0.35f, 1f);

	private static readonly Vector3[] Corners = new Vector3[4];

	private static Sprite _moveIcon;

	private RectTransform _panel;

	private RectTransform _handle;

	private Image _handleImage;

	private GameObject _modifierSurface;

	private Action<Vector2> _onMoved;

	private bool _handleHovered;

	private bool _dragging;

	private PointerEventData.InputButton _dragButton;

	private Vector2 _dragOffset;

	private static readonly Vector2[] ArrowHead = new Vector2[3]
	{
		new Vector2(0.52f, -0.27f),
		new Vector2(0.9f, 0f),
		new Vector2(0.52f, 0.27f)
	};

	private static readonly Vector2[] ArrowShaft = new Vector2[4]
	{
		new Vector2(0f, -0.08f),
		new Vector2(0.56f, -0.08f),
		new Vector2(0.56f, 0.08f),
		new Vector2(0f, 0.08f)
	};

	private const float IconOutline = 0.08f;

	private const float IconOutlineAlpha = 0.7f;

	private static Sprite MoveIcon
	{
		get
		{
			if (_moveIcon == null)
			{
				_moveIcon = BuildMoveIcon();
			}
			return _moveIcon;
		}
	}

	public static void Attach(RectTransform panel, Action<Vector2> onMoved)
	{
		if (!(panel.GetComponent<TraderPanelDrag>() != null))
		{
			TraderPanelDrag traderPanelDrag = panel.gameObject.AddComponent<TraderPanelDrag>();
			traderPanelDrag._panel = panel;
			traderPanelDrag._onMoved = onMoved;
			traderPanelDrag._modifierSurface = CreateModifierSurface(traderPanelDrag);
			traderPanelDrag._handle = CreateHandle(traderPanelDrag);
			traderPanelDrag._handleImage = traderPanelDrag._handle.GetComponent<Image>();
		}
	}

	private void Update()
	{
		bool key = ZInput.GetKey(ELConfig.TraderPanelDragKey.Value, logWarning: false);
		bool flag = key || _dragging;
		if (_modifierSurface.activeSelf != flag)
		{
			_modifierSurface.SetActive(flag);
			if (flag)
			{
				_modifierSurface.transform.SetAsLastSibling();
				_handle.SetAsLastSibling();
			}
		}
		_handleImage.color = (((_handleHovered || _dragging) | key) ? HandleActiveColor : HandleColor);
	}

	private void OnDisable()
	{
		if (_dragging)
		{
			EndDrag();
		}
		_handleHovered = false;
		if (_modifierSurface != null)
		{
			_modifierSurface.SetActive(value: false);
		}
	}

	private void BeginDrag(PointerEventData eventData)
	{
		if (eventData.button == PointerEventData.InputButton.Left && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_panel.parent, eventData.position, eventData.pressEventCamera, out var localPoint))
		{
			_dragOffset = _panel.anchoredPosition - localPoint;
			_dragButton = eventData.button;
			_dragging = true;
		}
	}

	private void Drag(PointerEventData eventData)
	{
		if (_dragging && eventData.button == _dragButton && RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_panel.parent, eventData.position, eventData.pressEventCamera, out var localPoint))
		{
			_panel.anchoredPosition = localPoint + _dragOffset;
			KeepHandleOnScreen(eventData.pressEventCamera);
		}
	}

	private void EndDrag()
	{
		if (_dragging)
		{
			_dragging = false;
			_onMoved?.Invoke(_panel.anchoredPosition);
		}
	}

	private void KeepHandleOnScreen(Camera eventCamera)
	{
		_handle.GetWorldCorners(Corners);
		Vector2 vector = RectTransformUtility.WorldToScreenPoint(eventCamera, Corners[0]);
		Vector2 vector2 = RectTransformUtility.WorldToScreenPoint(eventCamera, Corners[2]);
		Vector2 zero = Vector2.zero;
		if (vector.x < 0f)
		{
			zero.x = 0f - vector.x;
		}
		else if (vector2.x > (float)Screen.width)
		{
			zero.x = (float)Screen.width - vector2.x;
		}
		if (vector.y < 0f)
		{
			zero.y = 0f - vector.y;
		}
		else if (vector2.y > (float)Screen.height)
		{
			zero.y = (float)Screen.height - vector2.y;
		}
		if (!(zero == Vector2.zero))
		{
			RectTransform rect = (RectTransform)_panel.parent;
			if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, vector, eventCamera, out var localPoint) && RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, vector + zero, eventCamera, out var localPoint2))
			{
				_panel.anchoredPosition += localPoint2 - localPoint;
			}
		}
	}

	private static GameObject CreateModifierSurface(TraderPanelDrag owner)
	{
		RectTransform rectTransform = CreateChild("ModifierDragSurface", owner._panel);
		rectTransform.anchorMin = Vector2.zero;
		rectTransform.anchorMax = Vector2.one;
		rectTransform.offsetMin = Vector2.zero;
		rectTransform.offsetMax = Vector2.zero;
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.color = Color.clear;
		image.raycastTarget = true;
		rectTransform.gameObject.AddComponent<DragSurface>().Owner = owner;
		rectTransform.gameObject.SetActive(value: false);
		return rectTransform.gameObject;
	}

	private static RectTransform CreateHandle(TraderPanelDrag owner)
	{
		RectTransform rectTransform = CreateChild("MoveHandle", owner._panel);
		rectTransform.anchorMin = new Vector2(1f, 1f);
		rectTransform.anchorMax = new Vector2(1f, 1f);
		rectTransform.pivot = new Vector2(1f, 1f);
		rectTransform.anchoredPosition = new Vector2(-10f, -10f);
		rectTransform.sizeDelta = new Vector2(26f, 26f);
		Image image = rectTransform.gameObject.AddComponent<Image>();
		image.sprite = MoveIcon;
		image.preserveAspect = true;
		image.color = HandleColor;
		image.raycastTarget = true;
		DragSurface dragSurface = rectTransform.gameObject.AddComponent<DragSurface>();
		dragSurface.Owner = owner;
		dragSurface.IsHandle = true;
		return rectTransform;
	}

	private static RectTransform CreateChild(string name, RectTransform parent)
	{
		RectTransform rectTransform = (RectTransform)new GameObject(name, typeof(RectTransform))
		{
			layer = parent.gameObject.layer
		}.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		return rectTransform;
	}

	private static Sprite BuildMoveIcon()
	{
		float num = 1f / 32f;
		Color32[] array = new Color32[4096];
		for (int i = 0; i < 64; i++)
		{
			for (int j = 0; j < 64; j++)
			{
				float num2 = MoveIconDistance(new Vector2(((float)j + 0.5f) * num - 1f, ((float)i + 0.5f) * num - 1f));
				float num3 = Mathf.Clamp01(0.5f - num2 / num);
				float num4 = Mathf.Clamp01(0.5f - (num2 - 0.08f) / num) * 0.7f;
				float num5 = num3 + num4 * (1f - num3);
				float num6 = ((num5 > 0f) ? (num3 / num5) : 0f);
				array[i * 64 + j] = new Color(num6, num6, num6, num5);
			}
		}
		Texture2D texture2D = new Texture2D(64, 64, TextureFormat.RGBA32, mipChain: false);
		texture2D.name = "EpicLoot_MoveIcon";
		texture2D.wrapMode = TextureWrapMode.Clamp;
		texture2D.filterMode = FilterMode.Bilinear;
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return Sprite.Create(texture2D, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 100f);
	}

	private static float MoveIconDistance(Vector2 point)
	{
		float num = float.MaxValue;
		for (int i = 0; i < 4; i++)
		{
			num = Mathf.Min(num, ConvexDistance(point, ArrowHead));
			num = Mathf.Min(num, ConvexDistance(point, ArrowShaft));
			point = new Vector2(0f - point.y, point.x);
		}
		return num;
	}

	private static float ConvexDistance(Vector2 point, Vector2[] polygon)
	{
		float num = float.MinValue;
		for (int i = 0; i < polygon.Length; i++)
		{
			Vector2 vector = polygon[i];
			Vector2 vector2 = polygon[(i + 1) % polygon.Length];
			Vector2 normalized = new Vector2(vector2.y - vector.y, vector.x - vector2.x).normalized;
			num = Mathf.Max(num, Vector2.Dot(point - vector, normalized));
		}
		if (num <= 0f)
		{
			return num;
		}
		float num2 = float.MaxValue;
		for (int j = 0; j < polygon.Length; j++)
		{
			Vector2 vector3 = polygon[j];
			Vector2 vector4 = polygon[(j + 1) % polygon.Length] - vector3;
			float num3 = Mathf.Clamp01(Vector2.Dot(point - vector3, vector4) / vector4.sqrMagnitude);
			num2 = Mathf.Min(num2, Vector2.Distance(point, vector3 + num3 * vector4));
		}
		return num2;
	}
}
