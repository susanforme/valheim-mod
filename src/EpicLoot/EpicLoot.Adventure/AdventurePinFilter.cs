using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

public class AdventurePinFilter
{
	public readonly GameObject instance;

	public readonly Image icon;

	public readonly Image selected;

	public readonly Minimap.PinType pinType;

	private readonly Minimap _minimap;

	public bool Visible => _minimap.m_visibleIconTypes[(int)pinType];

	public bool Active
	{
		get
		{
			if (instance != null)
			{
				return instance.activeSelf;
			}
			return false;
		}
	}

	public AdventurePinFilter(Minimap minimap, Minimap.PinType type, Sprite sprite, string tooltip)
	{
		_minimap = minimap;
		pinType = type;
		Transform transform = minimap.m_selectedIconBoss.transform;
		GameObject gameObject = transform.parent.gameObject;
		int siblingIndex = transform.GetSiblingIndex();
		instance = Object.Instantiate(gameObject, gameObject.transform.parent);
		instance.name = $"AdventurePinFilter{type}";
		instance.transform.SetAsLastSibling();
		icon = instance.GetComponent<Image>();
		icon.sprite = sprite;
		icon.color = Color.white;
		selected = instance.transform.GetChild(siblingIndex).GetComponent<Image>();
		selected.enabled = false;
		UIGamePad[] componentsInChildren = instance.GetComponentsInChildren<UIGamePad>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.Destroy(componentsInChildren[i]);
		}
		MouseClick componentInChildren = instance.GetComponentInChildren<MouseClick>(includeInactive: true);
		if (componentInChildren != null)
		{
			ClearListeners(componentInChildren.m_leftClick);
			ClearListeners(componentInChildren.m_middleClick);
			ClearListeners(componentInChildren.m_rightClick);
			componentInChildren.m_leftClick.AddListener(OnPressed);
			componentInChildren.m_rightClick.AddListener(ToggleFilter);
		}
		Button componentInChildren2 = instance.GetComponentInChildren<Button>(includeInactive: true);
		if (componentInChildren2 != null)
		{
			ClearListeners(componentInChildren2.onClick);
			if (componentInChildren == null)
			{
				componentInChildren2.onClick.AddListener(OnPressed);
			}
		}
		UITooltip componentInChildren3 = instance.GetComponentInChildren<UITooltip>(includeInactive: true);
		if (componentInChildren3 != null)
		{
			componentInChildren3.m_text = Localization.instance.Localize(tooltip);
		}
		Reposition();
	}

	public void SetActive(bool active)
	{
		instance.SetActive(active);
		if (active)
		{
			icon.color = (Visible ? Color.white : Color.gray);
		}
		else if (_minimap.m_selectedType == pinType)
		{
			_minimap.SelectIcon(Minimap.PinType.Icon0);
		}
	}

	public void Destroy()
	{
		_minimap.m_selectedIcons.Remove(pinType);
		Object.Destroy(instance);
	}

	private void ToggleFilter()
	{
		_minimap.ToggleIconFilter(pinType);
	}

	private void OnPressed()
	{
		if (ZInput.HasDoubleTapped())
		{
			_minimap.ToggleIconFilter(pinType);
		}
	}

	private void Reposition()
	{
		if (instance.transform is RectTransform rectTransform && !(rectTransform.parent.GetComponent<LayoutGroup>() != null) && _minimap.m_selectedIconDeath.transform.parent is RectTransform rectTransform2 && _minimap.m_selectedIconBoss.transform.parent is RectTransform rectTransform3 && rectTransform.parent.GetChild(rectTransform.GetSiblingIndex() - 1) is RectTransform rectTransform4)
		{
			rectTransform.anchoredPosition = rectTransform4.anchoredPosition + (rectTransform3.anchoredPosition - rectTransform2.anchoredPosition);
		}
	}

	private static void ClearListeners(UnityEventBase unityEvent)
	{
		if (unityEvent != null)
		{
			for (int i = 0; i < unityEvent.GetPersistentEventCount(); i++)
			{
				unityEvent.SetPersistentListenerState(i, UnityEventCallState.Off);
			}
			unityEvent.RemoveAllListeners();
		}
	}
}
