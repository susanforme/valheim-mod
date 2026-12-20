using System.Collections.Generic;
using EpicLoot.Adventure.Feature;
using EpicLoot.Compendium;
using EpicLoot.Crafting;
using HarmonyLib;
using JetBrains.Annotations;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace EpicLoot.Adventure;

public class MerchantPanelGamepad
{
	private class ListHints
	{
		public TMP_Text Prev;

		public TMP_Text Next;

		public TMP_Text MainAction;

		public TMP_Text SecondaryAction;
	}

	[HarmonyPatch(typeof(StoreGui), "UpdateRecipeGamepadInput")]
	private static class StoreGui_UpdateRecipeGamepadInput_Patch
	{
		[UsedImplicitly]
		private static bool Prefix()
		{
			MerchantPanel instance = MerchantPanel.Instance;
			if (!(instance == null) && instance.gameObject.activeSelf && instance.Gamepad != null)
			{
				return !instance.Gamepad.IsFocused;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(StoreGui), "Update")]
	private static class StoreGui_Update_Patch
	{
		[UsedImplicitly]
		private static bool Prefix()
		{
			MerchantPanel instance = MerchantPanel.Instance;
			if (instance == null || !instance.gameObject.activeSelf || instance.Gamepad == null)
			{
				return true;
			}
			if (InventoryGui.IsVisible())
			{
				return true;
			}
			return !instance.Gamepad.UpdateDialogs();
		}
	}

	public const string NextListButton = "JoyTabRight";

	public const string PrevListButton = "JoyTabLeft";

	public const string MainActionButton = "JoyButtonA";

	public const string SecondaryActionButton = "JoyButtonX";

	public const string DialogConfirmButton = "JoyButtonA";

	public const string DialogCancelButton = "JoyButtonB";

	private const int Unfocused = -1;

	private const float GlyphSize = 28f;

	private readonly MerchantPanel _panel;

	private readonly List<IMerchantListPanel> _lists;

	private readonly List<ListHints> _hints = new List<ListHints>();

	private readonly TMP_Text _abandonYesHint;

	private readonly TMP_Text _abandonNoHint;

	private int _focusedIndex = -1;

	private bool _fontsApplied;

	public bool IsFocused => _focusedIndex != -1;

	public MerchantPanelGamepad(MerchantPanel panel, List<IMerchantListPanel> lists)
	{
		_panel = panel;
		_lists = lists;
		foreach (IMerchantListPanel list in lists)
		{
			_hints.Add(CreateHints(list));
		}
		AbandonBountyDialog abandonBountyDialog = panel.AbandonBountyDialog;
		if (abandonBountyDialog != null)
		{
			Button yesButton = abandonBountyDialog.YesButton;
			Button noButton = abandonBountyDialog.NoButton;
			Vector2 vector = new Vector2(16.800001f, 0f);
			_abandonYesHint = CreateGlyph((yesButton != null) ? yesButton.transform : null, "JoyButtonA", new Vector2(0f, 0.5f), -vector);
			_abandonNoHint = CreateGlyph((noButton != null) ? noButton.transform : null, "JoyButtonB", new Vector2(1f, 0.5f), vector);
		}
	}

	public void Update()
	{
		if (!ZInput.IsGamepadActive())
		{
			Release();
			RefreshHints(gamepadActive: false);
			return;
		}
		if (IsBlocked())
		{
			if (IsAbandonDialogOpen() && EventSystem.current != null)
			{
				EventSystem.current.SetSelectedGameObject(null);
			}
			RefreshHints(gamepadActive: false);
			return;
		}
		if (IsFocused)
		{
			UpdateFocusedInput();
		}
		else if (ZInput.GetButtonDown("JoyTabRight"))
		{
			int num = FindList(-1, 1);
			if (num != -1)
			{
				ZInput.ResetButtonStatus("JoyTabRight");
				Focus(num);
			}
		}
		RefreshHints(gamepadActive: true);
	}

	public bool UpdateDialogs()
	{
		if (IsAbandonDialogOpen())
		{
			AbandonBountyDialog abandonBountyDialog = _panel.AbandonBountyDialog;
			if (ZInput.GetButtonDown("JoyButtonA"))
			{
				ZInput.ResetButtonStatus("JoyButtonA");
				abandonBountyDialog.OnYesButtonClicked();
			}
			else if (ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape))
			{
				ZInput.ResetButtonStatus("JoyButtonB");
				abandonBountyDialog.OnNoButtonClicked();
			}
			return true;
		}
		return AnyDialogOpen();
	}

	private bool IsAbandonDialogOpen()
	{
		AbandonBountyDialog abandonBountyDialog = _panel.AbandonBountyDialog;
		if (abandonBountyDialog != null)
		{
			return abandonBountyDialog.gameObject.activeSelf;
		}
		return false;
	}

	private bool AnyDialogOpen()
	{
		if (IsAbandonDialogOpen())
		{
			return true;
		}
		CraftSuccessDialog gambleSuccessDialog = _panel.GambleSuccessDialog;
		if (gambleSuccessDialog != null)
		{
			if (!gambleSuccessDialog.gameObject.activeSelf)
			{
				return CraftSuccessDialog.ClosedByInputJustNow;
			}
			return true;
		}
		return false;
	}

	public void Release()
	{
		if (!IsFocused)
		{
			return;
		}
		_focusedIndex = -1;
		foreach (IMerchantListPanel list in _lists)
		{
			list.ClearSelection();
		}
		if (EventSystem.current != null)
		{
			EventSystem.current.SetSelectedGameObject(null);
		}
		StoreGui instance = StoreGui.instance;
		if (instance != null && instance.m_trader != null && instance.m_itemList.Count > 0)
		{
			instance.SelectItem(0, true);
		}
	}

	private void UpdateFocusedInput()
	{
		IMerchantListPanel merchantListPanel = _lists[_focusedIndex];
		if (merchantListPanel.GetItemCount() == 0)
		{
			int num = FindList(_focusedIndex, 1);
			if (num == -1)
			{
				num = FindList(_focusedIndex, -1);
			}
			if (num == -1)
			{
				Release();
			}
			else
			{
				Focus(num);
			}
			return;
		}
		DeselectStoreItem();
		if (merchantListPanel.GetSelectedIndex() < 0)
		{
			merchantListPanel.SelectIndex(0);
		}
		else if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null)
		{
			merchantListPanel.SelectIndex(merchantListPanel.GetSelectedIndex());
		}
		if (ZInput.GetButtonDown("JoyTabLeft"))
		{
			ZInput.ResetButtonStatus("JoyTabLeft");
			int num2 = FindList(_focusedIndex, -1);
			if (num2 == -1)
			{
				Release();
			}
			else
			{
				Focus(num2);
			}
			return;
		}
		if (ZInput.GetButtonDown("JoyTabRight"))
		{
			ZInput.ResetButtonStatus("JoyTabRight");
			int num3 = FindList(_focusedIndex, 1);
			if (num3 != -1)
			{
				Focus(num3);
			}
			return;
		}
		if (ZInput.GetButtonDown("JoyButtonA"))
		{
			ZInput.ResetButtonStatus("JoyButtonA");
			Press(merchantListPanel.GetMainButton());
			return;
		}
		Button secondaryButton = merchantListPanel.GetSecondaryButton();
		if (secondaryButton != null && ZInput.GetButtonDown("JoyButtonX"))
		{
			ZInput.ResetButtonStatus("JoyButtonX");
			Press(secondaryButton);
			return;
		}
		int step;
		if (ZInput.GetButtonDown("JoyLStickUp") || ZInput.GetButtonDown("JoyDPadUp"))
		{
			step = -1;
		}
		else
		{
			if (!ZInput.GetButtonDown("JoyLStickDown") && !ZInput.GetButtonDown("JoyDPadDown"))
			{
				return;
			}
			step = 1;
		}
		MoveSelection(merchantListPanel, step);
	}

	private void MoveSelection(IMerchantListPanel focused, int step)
	{
		if (!focused.SelectIndex(focused.GetSelectedIndex() + step))
		{
			int num = _focusedIndex + step;
			if (num >= 0 && num < _lists.Count && SharesColumn(_focusedIndex, num) && _lists[num].GetItemCount() != 0)
			{
				Focus(num, (step <= 0) ? (_lists[num].GetItemCount() - 1) : 0);
			}
		}
	}

	private void Focus(int index, int selectIndex = -1)
	{
		_focusedIndex = index;
		DeselectStoreItem();
		for (int i = 0; i < _lists.Count; i++)
		{
			if (i != index)
			{
				_lists[i].ClearSelection();
			}
		}
		IMerchantListPanel merchantListPanel = _lists[index];
		merchantListPanel.SelectIndex((selectIndex >= 0) ? selectIndex : Mathf.Max(merchantListPanel.GetSelectedIndex(), 0));
	}

	private static void DeselectStoreItem()
	{
		StoreGui instance = StoreGui.instance;
		if (instance != null && instance.m_selectedItem != null)
		{
			instance.SelectItem(-1, false);
		}
	}

	private static void Press(Button button)
	{
		if (button != null && button.IsInteractable())
		{
			button.onClick.Invoke();
		}
	}

	private int FindList(int from, int direction)
	{
		for (int i = from + direction; i >= 0 && i < _lists.Count; i += direction)
		{
			if (_lists[i].GetItemCount() > 0)
			{
				return i;
			}
		}
		return -1;
	}

	private bool SharesColumn(int a, int b)
	{
		Transform header = _lists[a].GetHeader();
		Transform header2 = _lists[b].GetHeader();
		if (header != null && header2 != null)
		{
			return header.parent == header2.parent;
		}
		return false;
	}

	private bool IsBlocked()
	{
		if (!(_panel.InputBlocker != null) || !_panel.InputBlocker.activeSelf)
		{
			return AnyDialogOpen();
		}
		return true;
	}

	private ListHints CreateHints(IMerchantListPanel list)
	{
		Transform header = list.GetHeader();
		Button mainButton = list.GetMainButton();
		Button secondaryButton = list.GetSecondaryButton();
		return new ListHints
		{
			Prev = CreateGlyph(header, "JoyTabLeft", new Vector2(0f, 0.5f), new Vector2(14f, 0f)),
			Next = CreateGlyph(header, "JoyTabRight", new Vector2(1f, 0.5f), new Vector2(-14f, 0f)),
			MainAction = CreateGlyph((mainButton != null) ? mainButton.transform : null, "JoyButtonA", new Vector2(1f, 0.5f), new Vector2(-21f, 0f)),
			SecondaryAction = CreateGlyph((secondaryButton != null) ? secondaryButton.transform : null, "JoyButtonX", new Vector2(1f, 0f), new Vector2(-11.2f, 11.2f))
		};
	}

	private static TMP_Text CreateGlyph(Transform parent, string zinputKey, Vector2 anchor, Vector2 offset)
	{
		if (parent == null)
		{
			return null;
		}
		GameObject gameObject = new GameObject(zinputKey, typeof(RectTransform), typeof(TextMeshProUGUI));
		RectTransform rectTransform = (RectTransform)gameObject.transform;
		rectTransform.SetParent(parent, worldPositionStays: false);
		rectTransform.anchorMin = anchor;
		rectTransform.anchorMax = anchor;
		rectTransform.pivot = new Vector2(0.5f, 0.5f);
		rectTransform.sizeDelta = new Vector2(28f, 28f);
		rectTransform.anchoredPosition = offset;
		TextMeshProUGUI component = gameObject.GetComponent<TextMeshProUGUI>();
		component.alignment = TextAlignmentOptions.Center;
		component.fontSize = 20f;
		component.raycastTarget = false;
		gameObject.SetActive(value: false);
		return component;
	}

	private void RefreshHints(bool gamepadActive)
	{
		if (!_fontsApplied)
		{
			ApplyFonts();
		}
		for (int i = 0; i < _lists.Count; i++)
		{
			IMerchantListPanel merchantListPanel = _lists[i];
			ListHints listHints = _hints[i];
			bool flag = gamepadActive && i == _focusedIndex;
			SetHint(listHints.Prev, flag);
			SetHint(listHints.Next, flag ? (FindList(i, 1) != -1) : (gamepadActive && !IsFocused && i == FindList(-1, 1)));
			SetHint(listHints.MainAction, flag && IsUsable(merchantListPanel.GetMainButton()));
			SetHint(listHints.SecondaryAction, flag && IsUsable(merchantListPanel.GetSecondaryButton()));
		}
		bool visible = ZInput.IsGamepadActive() && IsAbandonDialogOpen();
		SetHint(_abandonYesHint, visible);
		SetHint(_abandonNoHint, visible);
	}

	private static bool IsUsable(Button button)
	{
		if (button != null && button.gameObject.activeInHierarchy)
		{
			return button.IsInteractable();
		}
		return false;
	}

	private static void SetHint(TMP_Text hint, bool visible)
	{
		if (!(hint == null))
		{
			if (visible)
			{
				hint.text = ZInput.instance.GetBoundKeyString(hint.name, emptyStringOnMissing: true);
			}
			if (hint.gameObject.activeSelf != visible)
			{
				hint.gameObject.SetActive(visible);
			}
		}
	}

	private void ApplyFonts()
	{
		bool flag = true;
		foreach (ListHints hint in _hints)
		{
			flag &= ApplyFont(hint.Prev);
			flag &= ApplyFont(hint.Next);
			flag &= ApplyFont(hint.MainAction);
			flag &= ApplyFont(hint.SecondaryAction);
		}
		flag &= ApplyFont(_abandonYesHint);
		flag &= ApplyFont(_abandonNoHint);
		_fontsApplied = flag;
	}

	private static bool ApplyFont(TMP_Text text)
	{
		if (!(text == null))
		{
			return MagicFontManager.Apply(text, MagicFontManager.TMP_FontOptions.AveriaSansLibre);
		}
		return true;
	}
}
