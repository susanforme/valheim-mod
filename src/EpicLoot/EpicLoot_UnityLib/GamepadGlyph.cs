using TMPro;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class GamepadGlyph : MonoBehaviour
{
	public string ZInputKey;

	private TMP_Text _text;

	public void Awake()
	{
		_text = GetComponent<TMP_Text>();
	}

	public void OnEnable()
	{
		Refresh();
		ZInput.OnInputLayoutChanged += Refresh;
	}

	public void OnDisable()
	{
		ZInput.OnInputLayoutChanged -= Refresh;
	}

	public void Refresh()
	{
		Localize(_text, string.IsNullOrEmpty(ZInputKey) ? name : ZInputKey);
	}

	public static void Localize(TMP_Text text, string zinputKey)
	{
		if (!(text == null) && ZInput.instance != null)
		{
			text.text = Localization.instance.Localize(ZInput.instance.GetBoundKeyString(zinputKey, emptyStringOnMissing: true));
		}
	}

	public static void LocalizeHints(GameObject root)
	{
		UIGamePad[] componentsInChildren = root.GetComponentsInChildren<UIGamePad>(includeInactive: true);
		foreach (UIGamePad uIGamePad in componentsInChildren)
		{
			if (!(uIGamePad.m_hint == null) && !string.IsNullOrEmpty(uIGamePad.m_zinputKey))
			{
				TMP_Text componentInChildren = uIGamePad.m_hint.GetComponentInChildren<TMP_Text>(includeInactive: true);
				if (componentInChildren != null && componentInChildren.GetComponent<GamepadGlyph>() == null)
				{
					Localize(componentInChildren, uIGamePad.m_zinputKey);
				}
			}
		}
	}
}
