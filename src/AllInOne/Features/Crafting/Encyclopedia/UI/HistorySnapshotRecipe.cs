using VNEI.Logic;

namespace VNEI.UI;

public class HistorySnapshotRecipe : HistorySnapshot
{
	private readonly Item item;

	public HistorySnapshotRecipe(BaseUI targetUI, Item item)
		: base(targetUI)
	{
		this.item = item;
	}

	public override void Show()
	{
		if ((bool)targetUI)
		{
			targetUI.ShowRecipe(item, trackHistory: false);
		}
	}

	public override string Description()
	{
		return "Recipe: " + (item?.GetPrimaryName() ?? "-");
	}
}
