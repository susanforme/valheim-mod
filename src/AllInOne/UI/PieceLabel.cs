using System;
using AllInOne.Display;
using AllInOne.Logistics;

namespace AllInOne;

// Only for presentation. Keep the unformatted label for editing, name-based
// delivery, revision checks and saves. The caller supplies a localized type.
internal static class PieceLabel
{
	// InventoryGui updates the same title every frame. Keep only strings,
	// never references to a live world, player or network object.
	private static (string Type, string Name, int Revision, string Text) last;

	internal static string Format(string type, string name)
	{
		if (string.IsNullOrWhiteSpace(name)) return type;
		if (last.Type == type && last.Name == name && last.Revision == Loc.Revision) return last.Text;
		var safe = name.Trim().Replace('<', '‹').Replace('>', '›');
		var text = string.IsNullOrWhiteSpace(type) ? safe : Loc.T("display.namedPiece", type, safe);
		last = (type, name, Loc.Revision, text);
		return text;
	}

	internal static bool BoxNames => Settings.Ready && DisplayModule.chestCustomName?.Value == true;

	internal static string BoxName(ZDO record) => BoxNames && record != null && record.IsValid()
		? LogisticsModule.Label(record) : "";

	internal static string StationName(ZDO record)
	{
		if (!Settings.Ready || LineSettings.Naming?.Value != true || record == null || !record.IsValid()) return "";
		var name = record.GetString(SaveKeys.StationName);
		return LineCargo.Valid(name, 64) ? name : "";
	}

	internal static string Box(Container box, string type)
	{
		var view = box ? box.m_nview : null;
		return view && view.IsValid() ? Format(type, BoxName(view.GetZDO())) : type;
	}

	// Keep the station's fuel, production status, rich text and action prompts.
	// Some inlet switches supply only an action, with no title of their own.
	internal static string Hover(string text, string type, string name)
	{
		if (string.IsNullOrWhiteSpace(name)) return text;
		string title = Format(type, name);
		if (string.IsNullOrEmpty(text)) return title;
		int end = text.IndexOf('\n');
		int start = string.IsNullOrEmpty(type) ? -1 : text.IndexOf(type, 0, end < 0 ? text.Length : end, StringComparison.Ordinal);
		if (start < 0) return title + "\n" + text;
		if (string.CompareOrdinal(text, start, title, 0, title.Length) == 0) return text;
		return text.Substring(0, start) + title + text.Substring(start + type.Length);
	}
}
