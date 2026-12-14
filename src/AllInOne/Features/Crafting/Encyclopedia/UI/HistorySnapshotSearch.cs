namespace VNEI.UI;

public class HistorySnapshotSearch : HistorySnapshot
{
	public HistorySnapshotSearch(BaseUI targetUI)
		: base(targetUI)
	{
	}

	public override void Show()
	{
		if ((bool)targetUI)
		{
			targetUI.ShowSearch(trackHistory: false);
		}
	}

	public override string Description()
	{
		return "Search";
	}
}
