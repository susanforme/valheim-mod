using System.Collections.Generic;
using System.Linq;

namespace EpicLoot.Compendium;

public class ExplainTextInfo : MagicTextInfo
{
	public ExplainTextInfo(string topic)
		: base(topic)
	{
	}

	public override void Build(MagicPages instance)
	{
		foreach (KeyValuePair<string, string> item in from x in MagicItemEffectDefinitions.AllDefinitions
			where !x.Value.Requirements.NoRoll && x.Value.CanBeAugmented
			select new KeyValuePair<string, string>(MagicItem.GetEffectTextGeneric(x.Value, "<b><color=yellow>X</color></b>"), MagicItem.GetEffectDescriptionGeneric(x.Value, "<b><color=yellow>X</color></b>")) into x
			orderby x.Key
			select x)
		{
			instance.MagicPagesTextArea.Add($"<size={24}>{item.Key}</size>", "<color=#c0c0c0ff>" + item.Value + "</color>", "");
		}
	}
}
