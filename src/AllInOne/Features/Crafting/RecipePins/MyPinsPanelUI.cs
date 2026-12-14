// Adapted from KadrioS RecipePinner 1.7.0. See Modules.md for provenance.
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace AllInOne.RecipePins;

internal class MyPinsPanelUI : MonoBehaviour
{
	public RectTransform PanelRect;

	public Image BgImage;

	public Transform PinListRoot;

	public Button GroupButton;

	public Button ConfirmButton;

	public Button CancelButton;

	public Button ClearButton;

	public Button CloseButton;

	public ControlsInfoPanel ControlsPanel;

	public Text EmptyText;

	public List<MyPinItemUI> PinItems = new List<MyPinItemUI>();

	private Coroutine _layoutCoroutine;

	public void SetActive(bool active)
	{
		base.gameObject.SetActive(active);
	}

	public void RefreshLayout()
	{
		if (base.gameObject.activeInHierarchy)
		{
			if (_layoutCoroutine != null)
			{
				StopCoroutine(_layoutCoroutine);
			}
			_layoutCoroutine = StartCoroutine(FixLayout());
		}
	}

	private void OnDisable()
	{
		_layoutCoroutine = null;
	}

	private IEnumerator FixLayout()
	{
		yield return null;
		if (PinListRoot != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(PinListRoot as RectTransform);
		}
		if (PanelRect != null)
		{
			LayoutRebuilder.ForceRebuildLayoutImmediate(PanelRect);
		}
	}
}
