using System.Collections.Generic;
using System.Linq;
using EpicLoot.LegendarySystem;
using EpicLoot.MagicItemEffects;

namespace EpicLoot.Compendium;

public class SetInfo : MagicTextInfo
{
	public SetInfo(string topic, bool showSearchBar = true)
		: base(topic, showSearchBar)
	{
	}

	public override void Build(MagicPages instance)
	{
		foreach (LegendarySetInfo item in UniqueLegendaryHelper.AllSets.Values.OrderBy((LegendarySetInfo x) => UniqueLegendaryHelper.GetRarities(x).Min()))
		{
			FormatSetInfo(instance, item);
		}
	}

	private static void FormatSetInfo(MagicPages instance, LegendarySetInfo set)
	{
		List<LegendaryInfo> list = new List<LegendaryInfo>();
		foreach (string item in set.LegendaryIDs.Distinct())
		{
			if (UniqueLegendaryHelper.TryGetLegendaryInfo(item, out var legendaryInfo))
			{
				list.Add(legendaryInfo);
			}
		}
		if (list.Count == 0)
		{
			return;
		}
		List<ItemRarity> rarities = UniqueLegendaryHelper.GetRarities(set);
		List<string> list2 = new List<string>();
		list2.Add(SetDescriptions.FormatRarities(rarities));
		list2.Add($"$mod_epicloot_set ({list.Count}):");
		bool flag = false;
		foreach (LegendaryInfo item2 in list)
		{
			string text = SetDescriptions.DescribePieceRequirements(item2, out var furtherRestricted);
			flag |= furtherRestricted;
			list2.Add(" - " + item2.Name + " <color=#c0c0c0ff>(" + text + (furtherRestricted ? "*" : "") + ")</color>");
		}
		if (flag)
		{
			list2.Add("<color=#c0c0c0ff>* $mod_epicloot_set_restricted</color>");
		}
		list2.Add("$mod_epicloot_set_bonuses: ");
		foreach (SetBonusInfo item3 in set.SetBonuses.OrderBy((SetBonusInfo x) => x.Count))
		{
			if (item3.Effect != null && MagicItemEffectDefinitions.AllDefinitions.TryGetValue(item3.Effect.Type, out var value))
			{
				list2.Add($" - ({item3.Count}) {SetDescriptions.DescribeSetBonus(value, item3, rarities)}");
				string text2 = SetDescriptions.DescribeSetBonusDetail(value, item3, rarities);
				if (text2.Length > 0)
				{
					list2.Add("    <color=#c0c0c0ff>" + text2 + "</color>");
				}
				string text3 = SetAbilityKeys.DescribeActivationKey(value);
				if (text3.Length > 0)
				{
					list2.Add("    <color=#c0c0c0ff>" + text3 + "</color>");
				}
			}
		}
		instance.MagicPagesTextArea.Add($"<size={24}>" + "<color=" + EpicLoot.GetRarityColor(rarities.Max()) + ">" + set.Name + "</color></size>", list2.ToArray());
	}
}
