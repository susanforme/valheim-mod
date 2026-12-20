using System.Collections.Generic;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class MultiSelectListFocusController : MonoBehaviour
{
	public List<MultiSelectItemList> Lists = new List<MultiSelectItemList>();

	public GameObject[] SortHints;

	public GameObject[] SelectAllHints;

	public GameObject[] SelectHints;

	private readonly List<IGamepadFocusPane> _panes = new List<IGamepadFocusPane>();

	private List<IGamepadFocusPane> _paneOverride;

	private int _focusedPaneIndex;

	private bool _gamepadWasEnabled;

	private bool _allPanesEmpty;

	public void SetPanes(IEnumerable<IGamepadFocusPane> panes)
	{
		_paneOverride = new List<IGamepadFocusPane>(panes);
		RebuildPanes();
		ClampFocusedPane();
	}

	public void OnEnable()
	{
		RebuildPanes();
		_focusedPaneIndex = 0;
		for (int i = 0; i < _panes.Count; i++)
		{
			_panes[i].GiveFocus(i == _focusedPaneIndex, 0);
		}
		RefreshHints();
	}

	private void RebuildPanes()
	{
		_panes.Clear();
		if (_paneOverride != null)
		{
			foreach (IGamepadFocusPane item in _paneOverride)
			{
				if (item != null)
				{
					_panes.Add(item);
				}
			}
			return;
		}
		foreach (MultiSelectItemList list in Lists)
		{
			if (list != null)
			{
				_panes.Add(list);
			}
		}
	}

	private void ClampFocusedPane()
	{
		_focusedPaneIndex = ((_panes.Count > 0) ? Mathf.Clamp(_focusedPaneIndex, 0, _panes.Count - 1) : 0);
	}

	public void Update()
	{
		if (_panes.Count == 0)
		{
			return;
		}
		ClampFocusedPane();
		if (_panes[_focusedPaneIndex].GetItemCount() == 0)
		{
			int num = FindNextPaneWithItems();
			if (num < 0)
			{
				_allPanesEmpty = true;
				return;
			}
			_panes[_focusedPaneIndex].GiveFocus(focused: false, 0);
			_focusedPaneIndex = num;
			_panes[_focusedPaneIndex].GiveFocus(focused: true, 0);
			RefreshHints();
		}
		else if (_allPanesEmpty)
		{
			RefreshHints();
		}
		_allPanesEmpty = false;
		if (ZInput.IsGamepadActive())
		{
			int num2 = _focusedPaneIndex;
			if (ZInput.GetButtonDown("JoyTabLeft"))
			{
				num2 = Mathf.Max(_focusedPaneIndex - 1, 0);
				ZInput.ResetButtonStatus("JoyTabLeft");
			}
			else if (ZInput.GetButtonDown("JoyTabRight"))
			{
				num2 = Mathf.Min(_focusedPaneIndex + 1, _panes.Count - 1);
				ZInput.ResetButtonStatus("JoyTabRight");
			}
			if (num2 != _focusedPaneIndex)
			{
				int num3 = num2 - _focusedPaneIndex;
				if (_panes[num2].GetItemCount() == 0)
				{
					num2 = (num2 + num3 + _panes.Count) % _panes.Count;
				}
				if (_panes[num2].GetItemCount() == 0)
				{
					num2 = _focusedPaneIndex;
				}
			}
			FocusList(num2);
		}
		if (_gamepadWasEnabled != ZInput.IsGamepadActive())
		{
			RefreshHints();
		}
		_gamepadWasEnabled = ZInput.IsGamepadActive();
	}

	private int FindNextPaneWithItems()
	{
		for (int i = 1; i < _panes.Count; i++)
		{
			int num = (_focusedPaneIndex + i) % _panes.Count;
			if (_panes[num].GetItemCount() > 0)
			{
				return num;
			}
		}
		return -1;
	}

	public void FocusList(int newFocusedIndex)
	{
		int focusedIndex = _panes[_focusedPaneIndex].GetFocusedIndex();
		if (newFocusedIndex != _focusedPaneIndex && newFocusedIndex >= 0 && newFocusedIndex < _panes.Count)
		{
			_focusedPaneIndex = newFocusedIndex;
			for (int i = 0; i < _panes.Count; i++)
			{
				bool flag = _panes[i].IsGrid();
				_panes[i].GiveFocus(i == _focusedPaneIndex, (!flag) ? focusedIndex : 0);
			}
			RefreshHints();
		}
	}

	private void RefreshHints()
	{
		if (isActiveAndEnabled && ZInput.IsGamepadActive() && _panes.Count != 0)
		{
			IGamepadFocusPane gamepadFocusPane = _panes[_focusedPaneIndex];
			GameObject[] sortHints = SortHints;
			for (int i = 0; i < sortHints.Length; i++)
			{
				sortHints[i].SetActive(gamepadFocusPane.ShowSortHint);
			}
			sortHints = SelectAllHints;
			for (int i = 0; i < sortHints.Length; i++)
			{
				sortHints[i].SetActive(gamepadFocusPane.ShowSelectAllHint);
			}
			sortHints = SelectHints;
			for (int i = 0; i < sortHints.Length; i++)
			{
				sortHints[i].SetActive(gamepadFocusPane.ShowSelectHint);
			}
		}
	}
}
