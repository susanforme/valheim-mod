using System.Text;

namespace AllInOne.Display;

internal static class ChestPreviewText
{
	internal static void Append(StringBuilder result, string entryFormat, string itemFormat, string amountFormat,
		string name, int amount)
	{
		// External item dictionaries match the bare title, before the count and rich text are added.
		string title = string.IsNullOrEmpty(name) ? "" : Localization.instance.Localize(name);
		if (title == name && name == Loc.EnglishId("chestPreview.coalPaste", null))
			title = Loc.T("chestPreview.coalPaste");
		result.Append('\n').AppendFormat(entryFormat, string.Format(itemFormat, title), string.Format(amountFormat, amount));
	}
}
