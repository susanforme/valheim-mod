namespace EpicLoot_UnityLib;

public interface IGamepadFocusPane
{
	bool ShowSortHint { get; }

	bool ShowSelectAllHint { get; }

	bool ShowSelectHint { get; }

	int GetItemCount();

	int GetFocusedIndex();

	void GiveFocus(bool focused, int tryFocusIndex);

	bool IsGrid();
}
