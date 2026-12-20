namespace AllInOne.Display;

// Keep only the last formatted value per counter, even for large modded stacks.
internal struct HudCount
{
	private int last;
	private string text;

	internal string Format(int count)
	{
		if (text == null || count != last)
		{
			last = count;
			text = count.ToString();
		}
		return text;
	}
}
