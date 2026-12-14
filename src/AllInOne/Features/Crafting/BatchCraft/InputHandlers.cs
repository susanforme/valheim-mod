// Adapted from Azumatt AAA_Crafting 2.1.12. See Modules.md for provenance.
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace AzuAntiArthriticCrafting.Handlers
{
	public class RecipeHoverTooltip : MonoBehaviour, IPointerEnterHandler, IEventSystemHandler, IPointerExitHandler
	{
		public Selectable m_selectable;

		public GameObject m_tooltipPrefab;

		public RectTransform m_anchor;

		public Vector2 m_fixedPosition;

		public string m_text = "";

		public string m_topic = "";

		public GameObject m_gamepadFocusObject;

		public static RecipeHoverTooltip m_current;

		public static GameObject m_tooltip;

		public static GameObject m_hovered;

		public const float m_showDelay = 0f;

		public float m_showTimer;

		public void Awake()
		{
			m_selectable = GetComponent<Selectable>();
		}

		public void LateUpdate()
		{
			if (m_current == this && !m_tooltip.activeSelf)
			{
				m_showTimer += Time.deltaTime;
				if (m_showTimer > 0f || (ZInput.IsGamepadActive() && !ZInput.IsMouseActive()))
				{
					m_tooltip.SetActive(value: true);
				}
			}
			if (ZInput.IsGamepadActive() && !ZInput.IsMouseActive())
			{
				if (m_gamepadFocusObject != null)
				{
					if (m_gamepadFocusObject.activeSelf && m_current != this)
					{
						OnHoverStart(m_gamepadFocusObject);
					}
					else if (!m_gamepadFocusObject.activeSelf && m_current == this)
					{
						HideTooltip();
					}
				}
				else if ((bool)m_selectable)
				{
					if (EventSystem.current.currentSelectedGameObject == m_selectable.gameObject && m_current != this)
					{
						OnHoverStart(m_selectable.gameObject);
					}
					else if (EventSystem.current.currentSelectedGameObject != m_selectable.gameObject && m_current == this)
					{
						HideTooltip();
					}
				}
				if (!(m_current == this) || !(m_tooltip != null))
				{
					return;
				}
				if ((bool)m_anchor)
				{
					m_tooltip.transform.SetParent(m_anchor);
					m_tooltip.transform.localPosition = m_fixedPosition;
					return;
				}
				if (m_fixedPosition != Vector2.zero)
				{
					m_tooltip.transform.position = m_fixedPosition;
					return;
				}
				RectTransform rectTransform = base.gameObject.transform as RectTransform;
				Vector3[] array = new Vector3[4];
				if ((bool)rectTransform)
				{
					rectTransform.GetWorldCorners(array);
				}
				m_tooltip.transform.position = (array[1] + array[2]) / 2f;
				Utils.ClampUIToScreen(m_tooltip.transform.GetChild(0).transform as RectTransform);
			}
			else if (m_current == this)
			{
				if (!m_hovered || (m_tooltip.activeSelf && !RectTransformUtility.RectangleContainsScreenPoint(m_hovered.transform as RectTransform, ZInput.pointerPosition)))
				{
					HideTooltip();
					return;
				}
				m_tooltip.transform.position = ZInput.pointerPosition;
				Utils.ClampUIToScreen(m_tooltip.transform.GetChild(0).transform as RectTransform);
			}
		}

		public void OnDisable()
		{
			if (m_current == this)
			{
				HideTooltip();
			}
		}

		public void OnPointerEnter(PointerEventData eventData)
		{
			OnHoverStart(eventData.pointerEnter);
		}

		public void OnHoverStart(GameObject go)
		{
			if ((bool)m_current)
			{
				HideTooltip();
			}
			if (!m_tooltip && (!(m_text == "") || !(m_topic == "")) && !BatchCraftSettings.VanillaLike.IsOn())
			{
				m_tooltip = UnityEngine.Object.Instantiate(m_tooltipPrefab, base.transform.GetComponentInParent<Canvas>().transform);
				UpdateTextElements();
				Utils.ClampUIToScreen(m_tooltip.transform.GetChild(0).transform as RectTransform);
				m_hovered = go;
				m_current = this;
				m_tooltip.SetActive(value: false);
				m_showTimer = 0f;
			}
		}

		public void UpdateTextElements()
		{
			if ((bool)m_tooltip)
			{
				Transform transform = Utils.FindChild(m_tooltip.transform, "Text");
				if ((bool)transform)
				{
					transform.GetComponent<TMP_Text>().text = Localization.instance.Localize(m_text);
				}
				Transform transform2 = Utils.FindChild(m_tooltip.transform, "Topic");
				if ((bool)transform2)
				{
					transform2.GetComponent<TMP_Text>().text = Localization.instance.Localize(m_topic);
				}
			}
		}

		public void OnPointerExit(PointerEventData eventData)
		{
			if (!(m_current != this))
			{
				HideTooltip();
			}
		}

		public static void HideTooltip()
		{
			if ((bool)m_tooltip)
			{
				UnityEngine.Object.Destroy(m_tooltip);
				m_current = null;
				m_tooltip = null;
				m_hovered = null;
			}
		}

		public void Set(string topic, string text, RectTransform anchor = null, Vector2 fixedPosition = default(Vector2))
		{
			m_anchor = anchor;
			m_fixedPosition = fixedPosition;
			if (topic == m_topic && text == m_text)
			{
				return;
			}
			m_topic = topic;
			m_text = text;
			if (m_current == this && (bool)m_tooltip)
			{
				UpdateTextElements();
			}
			else
			{
				if (!m_selectable || ZInput.instance == null)
				{
					return;
				}
				RectTransform rectTransform = m_selectable.transform as RectTransform;
				if (!rectTransform || rectTransform.rect.Contains(rectTransform.InverseTransformPoint(ZInput.pointerPosition)))
				{
					List<RaycastResult> list = new List<RaycastResult>();
					EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current)
					{
						position = ZInput.pointerPosition
					}, list);
					if (list.Count > 0 && list[0].gameObject == m_selectable.gameObject)
					{
						OnHoverStart(m_selectable.gameObject);
					}
				}
			}
		}
	}
}
