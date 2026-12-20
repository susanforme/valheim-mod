using System.Collections.Generic;
using System.Linq;
using EpicLoot.Adventure;
using EpicLoot.Biomes;

namespace EpicLoot.Compendium;

public class TreasureBountyTextInfo : MagicTextInfo
{
	public TreasureBountyTextInfo(string topic)
		: base(topic)
	{
	}

	public override void Build(MagicPages instance)
	{
		if (!Player.m_localPlayer)
		{
			return;
		}
		List<string> list = new List<string>();
		AdventureSaveData adventureSaveData = Player.m_localPlayer.GetAdventureSaveData();
		List<TreasureMapChestInfo> list2 = (from x in adventureSaveData.TreasureMaps
			where x.State == TreasureMapState.Purchased
			orderby BiomeDataManager.GetOrder(x.Biome)
			select x).ToList();
		List<BountyInfo> list3 = (from x in adventureSaveData.Bounties
			where x.Target != null && (x.State == BountyState.InProgress || x.State == BountyState.Complete)
			orderby x.State
			select x).ToList();
		if (list2.Count > 0)
		{
			foreach (TreasureMapChestInfo item in list2)
			{
				list.Add(" - $mod_epicloot_merchant_treasuremaps: <color=" + BiomeDataManager.GetColor(item.Biome) + ">" + BiomeDataManager.GetLocalizationToken(item.Biome) + " " + $"#{item.Interval + 1}</color>");
			}
			instance.MagicPagesTextArea.Add("<color=#FFA626>" + $"<size={24}>" + "$mod_epicloot_merchant_treasuremaps</size></color>", list.ToArray());
			list.Clear();
		}
		if (list3.Count > 0)
		{
			foreach (BountyInfo item2 in list3)
			{
				string bountyName = AdventureDataManager.GetBountyName(item2);
				list.Add($" - <size={24}>{bountyName}</size>  " + "<color=#c0c0c0ff>$mod_epicloot_activebounties_classification:</color> <color=#d66660>" + AdventureDataManager.GetMonsterName(item2.Target.MonsterID) + "</color>, ");
				string text = " $mod_epicloot_activebounties_biome: <color=" + BiomeDataManager.GetColor(item2.Biome) + ">" + BiomeDataManager.GetLocalizationToken(item2.Biome) + "</color>";
				string text2 = "";
				switch (item2.State)
				{
				case BountyState.InProgress:
					text2 = "<color=#00f0ff>$mod_epicloot_bounties_tooltip_inprogress</color>";
					break;
				case BountyState.Complete:
					text2 = "<color=#70f56c>$mod_epicloot_bounties_tooltip_vanquished</color>";
					break;
				}
				text = text + "  <color=#c0c0c0ff>$mod_epicloot_bounties_tooltip_status " + text2 + "</color>";
				int rewardIron = item2.RewardIron;
				int rewardGold = item2.RewardGold;
				text = text + ", $mod_epicloot_bounties_tooltip_rewards " + ((rewardIron > 0) ? $"<color=white>{MerchantPanel.GetIronBountyTokenName()} x{rewardIron}</color>" : "") + ((rewardIron > 0 && rewardGold > 0) ? ", " : "") + ((rewardGold > 0) ? $"<color=#f5da53>{MerchantPanel.GetGoldBountyTokenName()} x{rewardGold}</color>" : "");
				list.Add(text);
			}
			instance.MagicPagesTextArea.Add($"<color=#FFA626><size={24}>" + "$mod_epicloot_activebounties</size></color>", list.ToArray());
		}
		if (list2.Count == 0 && list3.Count == 0)
		{
			instance.MagicPagesTextArea.Add("$mod_epicloot_no_active_adventures");
		}
	}
}
