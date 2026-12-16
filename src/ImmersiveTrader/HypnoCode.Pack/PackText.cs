using Jotunn.Entities;

namespace HypnoCode.Pack;

internal static class PackText
{
	private const string P = "$td_juki_";

	internal const string Saddled = "$td_juki_saddled";

	internal const string Speed = "$td_juki_speed";

	internal const string Carry = "$td_juki_carry";

	internal const string Slots = "$td_juki_slots";

	internal const string SummonHint = "$td_juki_summonhint";

	internal const string Return = "$td_juki_return";

	internal const string Follow = "$td_juki_follow";

	internal const string Stop = "$td_juki_stop";

	internal const string Equipment = "$td_juki_equipment";

	internal const string Mount = "$td_juki_mount";

	internal const string Unmount = "$td_juki_unmount";

	internal const string Dismount = "$td_juki_dismount";

	internal const string EmptyFirst = "$td_juki_emptyfirst";

	internal const string Panic = "$td_juki_panic";

	internal const string BagsOpen = "$td_juki_bagsopen";

	internal const string AlreadyOut = "$td_juki_alreadyout";

	internal const string Another = "$td_juki_another";

	internal const string Nowhere = "$td_juki_nowhere";

	internal const string TooHeavy = "$td_juki_tooheavy";

	internal const string Locked = "$td_juki_locked";

	internal const string Died = "$td_juki_died";

	internal const string NoRoom = "$td_juki_noroom";

	internal const string Life = "$td_juki_life";

	internal const string Wait = "$td_juki_wait";

	internal const string Closer = "$td_juki_closer";

	internal const string NoItem = "$td_juki_noitem";

	internal const string Added = "$td_juki_added";

	internal const string Usage = "$td_juki_usage";

	private static void Add(string token, string english)
	{
		CustomLocalization localization = Jotunn.Managers.LocalizationManager.Instance.GetLocalization();
		localization.AddTranslation("English", token.Substring(1), english);
		localization.AddTranslation("Chinese", token.Substring(1), ImmersiveTrader.Tr.ChineseText(english));
		localization.AddTranslation("Chinese_Trad", token.Substring(1), ImmersiveTrader.Tr.ChineseText(english));
	}

	internal static void Register()
	{
		Add("$td_juki_saddled", "saddled");
		Add("$td_juki_speed", "Speed");
		Add("$td_juki_carry", "Carry weight");
		Add("$td_juki_slots", "Slots");
		Add("$td_juki_summonhint", "Right click to summon");
		Add("$td_juki_return", "Return");
		Add("$td_juki_follow", "Follow");
		Add("$td_juki_stop", "Stop");
		Add("$td_juki_equipment", "Equipment");
		Add("$td_juki_mount", "Mount");
		Add("$td_juki_unmount", "Unmount");
		Add("$td_juki_dismount", "Dismount first");
		Add("$td_juki_emptyfirst", "Empty the bags first");
		Add("$td_juki_panic", "It is panicking");
		Add("$td_juki_bagsopen", "The bags are open");
		Add("$td_juki_alreadyout", "This animal is already out");
		Add("$td_juki_another", "You already have an animal out");
		Add("$td_juki_nowhere", "Cannot summon here");
		Add("$td_juki_tooheavy", "Too heavy");
		Add("$td_juki_locked", "A summoned animal cannot be moved");
		Add("$td_juki_died", "Your pack animal has died");
		Add("$td_juki_noroom", "No room in the backpack.");
		Add("$td_juki_life", "Life left: {0} d {1} h");
		Add("$td_juki_wait", "In {0} s");
		Add("$td_juki_closer", "Come closer ({0} m)");
		Add("$td_juki_noitem", "The item {0} is missing (see the log: [juki]).");
		Add("$td_juki_added", "Added: {0}. Right click it in the backpack to summon.");
		Add("$td_juki_usage", "Usage: {0}");
	}

	internal static string T(string token, params object[] values)
	{
		string text = ((Localization.instance != null) ? Localization.instance.Localize(token) : token);
		if (values.Length == 0)
		{
			return text;
		}
		return string.Format(text, values);
	}
}
