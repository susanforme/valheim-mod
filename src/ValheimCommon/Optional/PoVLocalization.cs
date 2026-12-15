
namespace DistantOrigins;

internal static class PoVLocalization
{
	internal sealed class Words
	{
		internal readonly string Language;
		internal readonly string Name;
		internal readonly string Single;
		internal readonly string Adjective;
		internal readonly string With;
		internal readonly string Of;
		internal Words(string language, string name, string single, string adjective, string with, string of)
		{
			Language = language;
			Name = name;
			Single = single;
			Adjective = adjective;
			With = with;
			Of = of;
		}
	}

	internal static readonly Words[] Scythes = new Words[]
	{
		new Words("English", "scythes", "Scythe", "scythe", "with scythes", ""),
		new Words("Chinese", "镰刀", "镰刀", "镰刀", "使用镰刀", ""),
	};
	internal static readonly Words[] Chakrams = new Words[]
	{
		new Words("English", "chakrams", "Chakram", "chakram", "with chakrams", ""),
		new Words("Chinese", "战轮", "战轮", "战轮", "使用战轮", ""),
	};
	internal static readonly Words[] ThrowingKnives = new Words[]
	{
		new Words("English", "throwing knives", "Throwing Knife", "throwing knife", "with throwing knives", ""),
		new Words("Chinese", "飞刀", "飞刀", "飞刀", "使用飞刀", ""),
	};
	internal static readonly Words[] Shurikens = new Words[]
	{
		new Words("English", "shurikens", "Shuriken", "shuriken", "with shurikens", ""),
		new Words("Chinese", "手里剑", "手里剑", "手里剑", "使用手里剑", ""),
	};
	internal static readonly Words[] Javelins = new Words[]
	{
		new Words("English", "javelins", "Javelin", "javelin", "with javelins", ""),
		new Words("Chinese", "标枪", "标枪", "标枪", "使用标枪", ""),
	};
	internal static readonly Words[] Slingshots = new Words[]
	{
		new Words("English", "slingshots", "Slingshot", "slingshot", "with slingshots", ""),
		new Words("Chinese", "弹弓", "弹弓", "弹弓", "使用弹弓", ""),
	};
	internal static readonly Words[] WristCrossbows = new Words[]
	{
		new Words("English", "wrist crossbows", "Wrist Crossbow", "wrist crossbow", "with wrist crossbows", ""),
		new Words("Chinese", "腕弩", "腕弩", "腕弩", "使用腕弩", ""),
	};
}
