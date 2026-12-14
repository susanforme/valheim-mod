namespace VNEI.UI;

public abstract class HistorySnapshot
{
	protected readonly BaseUI targetUI;

	public HistorySnapshot(BaseUI targetUI)
	{
		this.targetUI = targetUI;
	}

	public abstract void Show();

	public abstract string Description();
}
