using System.Linq;

namespace EpicLoot.Compendium;

public class MagicTextGroup
{
	public readonly IMagicTextPart Title;

	public readonly IMagicTextPart[] Content;

	public MagicTextGroup(IMagicTextPart title, params IMagicTextPart[] content)
	{
		Title = title;
		Content = content;
	}

	public bool IsMatch(string query)
	{
		string lowered = query.ToLowerInvariant();
		if (!Title.IsMatch(lowered))
		{
			return Content.Any((IMagicTextPart x) => x.IsMatch(lowered));
		}
		return true;
	}

	public virtual void Filter(string query)
	{
		Enable(IsMatch(query));
	}

	public void Enable(bool enable)
	{
		Title.Enable(enable);
		IMagicTextPart[] content = Content;
		for (int i = 0; i < content.Length; i++)
		{
			content[i].Enable(enable);
		}
	}
}
