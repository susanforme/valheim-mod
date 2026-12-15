
namespace DreadRifts.Core;

public sealed class CircleEntry
{
	private string encounter = "";
	private bool armed;
	public bool Step(string current, bool inside)
	{
		if (current.Length == 0)
		{
			encounter = "";
			armed = false;
			return false;
		}
		if (encounter != current)
		{
			encounter = current;
			armed = !inside;
			return false;
		}
		if (!inside)
		{
			armed = true;
			return false;
		}
		if (!armed)
		{
			return false;
		}
		armed = false;
		return true;
	}
}
