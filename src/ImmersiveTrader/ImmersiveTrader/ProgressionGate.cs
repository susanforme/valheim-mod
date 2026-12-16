using System.Collections.Generic;
using ImmersiveTrader.Models;
using UnityEngine;

namespace ImmersiveTrader;

public static class ProgressionGate
{
	private static readonly Dictionary<int, string> RequiredPreviousBossKey = new Dictionary<int, string>
	{
		{ 1, "defeated_eikthyr" },
		{ 2, "defeated_gdking" },
		{ 3, "defeated_bonemass" },
		{ 4, "defeated_dragon" },
		{ 5, "defeated_goblinking" },
		{ 6, "defeated_queen" }
	};

	private static readonly Dictionary<int, string[]> MaterialEvidence = new Dictionary<int, string[]>
	{
		{
			1,
			new string[3] { "CopperOre", "TinOre", "Bronze" }
		},
		{
			2,
			new string[2] { "IronScrap", "Iron" }
		},
		{
			3,
			new string[2] { "SilverOre", "Silver" }
		},
		{
			4,
			new string[2] { "BlackMetalScrap", "BlackMetal" }
		},
		{
			5,
			new string[3] { "Carapace", "Sap", "BlackMarble" }
		},
		{
			6,
			new string[3] { "FlametalOreNew", "Flametal", "Blackwood" }
		}
	};

	private static Player? _cachedPlayer;

	private static float _nextMaterialCheck;

	private static int _cachedMaterialTier;

	public static int HighestKnownMaterialTier(Player player)
	{
		if (player == null || ObjectDB.instance == null)
		{
			return 0;
		}
		if (_cachedPlayer == player && Time.time < _nextMaterialCheck)
		{
			return _cachedMaterialTier;
		}
		_cachedPlayer = player;
		_nextMaterialCheck = Time.time + 5f;
		_cachedMaterialTier = 0;
		for (int num = 6; num >= 1; num--)
		{
			if (MaterialEvidence.TryGetValue(num, out string[] value))
			{
				string[] array = value;
				foreach (string name in array)
				{
					string text = (ObjectDB.instance.GetItemPrefab(name)?.GetComponent<ItemDrop>())?.m_itemData?.m_shared?.m_name;
					if (!string.IsNullOrEmpty(text) && player.IsKnownMaterial(text))
					{
						_cachedMaterialTier = num;
						return num;
					}
				}
			}
		}
		return 0;
	}

	internal static string PersonalBossKey(string vanillaBossKey)
	{
		return "ImmersiveTrader_personal_" + vanillaBossKey;
	}

	private static string AccessKey(string traderId)
	{
		return "ImmersiveTrader_access_" + traderId;
	}

	public static bool HasAccess(Player player, string traderId)
	{
		if (Plugin.ManualAccess.Value && player != null)
		{
			return CharacterScope.HasUnique(player, AccessKey(traderId));
		}
		return false;
	}

	internal static bool HasAccessKey(Player player, string traderId)
	{
		if (player != null)
		{
			return CharacterScope.HasUnique(player, AccessKey(traderId));
		}
		return false;
	}

	internal static bool HoldsBossKey(Player player, string key)
	{
		if (player != null)
		{
			if (!CharacterScope.HasUnique(player, PersonalBossKey(key)))
			{
				if (CharacterScope.OldWays)
				{
					return player.HaveUniqueKey(key);
				}
				return false;
			}
			return true;
		}
		return false;
	}

	internal static List<string> HeldBeforeWorlds(Player player)
	{
		List<string> list = new List<string>();
		foreach (string allVanillaKey in PersonalBossProgression.AllVanillaKeys)
		{
			if (player.HaveUniqueKey(PersonalBossKey(allVanillaKey)) || player.HaveUniqueKey(allVanillaKey))
			{
				list.Add(PersonalBossKey(allVanillaKey));
			}
		}
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (player.HaveUniqueKey(AccessKey(trader.Id)))
			{
				list.Add(AccessKey(trader.Id));
			}
		}
		return list;
	}

	private static bool WorldBossDown(string key)
	{
		if (ZoneSystem.instance != null)
		{
			return ZoneSystem.instance.GetGlobalKey(key);
		}
		return false;
	}

	internal static string? RequiredBossKey(int tier)
	{
		if (!RequiredPreviousBossKey.TryGetValue(tier, out string value))
		{
			return null;
		}
		return value;
	}

	internal static bool WorldKill(string key)
	{
		return WorldBossDown(key);
	}

	public static void GrantAccess(Player player, string traderId)
	{
		CharacterScope.AddUnique(player, AccessKey(traderId));
		MultiplayerNetwork.SendHandshake();
	}

	public static void RevokeAccess(Player player, string traderId)
	{
		CharacterScope.RemoveUnique(player, AccessKey(traderId));
		MultiplayerNetwork.SendHandshake();
	}

	public static bool IsRewardTierUnlocked(Player player, int rewardTier)
	{
		if (rewardTier <= 0 || !Plugin.ProgressionLock.Value)
		{
			return true;
		}
		if (player == null || !RequiredPreviousBossKey.TryGetValue(rewardTier, out string value))
		{
			return false;
		}
		if (HoldsBossKey(player, value))
		{
			return WorldBossDown(value);
		}
		return false;
	}

	public static bool IsRewardTierUnlocked(long playerId, int rewardTier)
	{
		if (rewardTier <= 0 || !Plugin.ProgressionLock.Value)
		{
			return true;
		}
		if (!RequiredPreviousBossKey.TryGetValue(rewardTier, out string value))
		{
			return false;
		}
		if (MultiplayerProgressionLedger.Has(playerId, PersonalBossKey(value)) || MultiplayerProgressionLedger.Has(playerId, value))
		{
			return WorldBossDown(value);
		}
		return false;
	}

	public static bool CanAccessTrader(long playerId, TraderDefinition trader)
	{
		if (!trader.IsLegendary && (!Plugin.ManualAccess.Value || !MultiplayerProgressionLedger.Has(playerId, AccessKey(trader.Id))))
		{
			return IsRewardTierUnlocked(playerId, trader.BiomeTier);
		}
		return true;
	}

	public static bool CanAccessOffer(long playerId, TraderOfferDefinition offer)
	{
		if (!Plugin.ManualAccess.Value || !MultiplayerProgressionLedger.Has(playerId, AccessKey(offer.TraderId)))
		{
			return IsRewardTierUnlocked(playerId, offer.RequiredTier);
		}
		return true;
	}

	public static List<string> ReportableKeys(Player player)
	{
		List<string> list = new List<string>();
		if (player == null)
		{
			return list;
		}
		foreach (string allVanillaKey in PersonalBossProgression.AllVanillaKeys)
		{
			if (CharacterScope.HasUnique(player, PersonalBossKey(allVanillaKey)))
			{
				list.Add(PersonalBossKey(allVanillaKey));
			}
			if (CharacterScope.OldWays && player.HaveUniqueKey(allVanillaKey))
			{
				list.Add(allVanillaKey);
			}
		}
		foreach (TraderDefinition trader in TraderRegistry.Traders)
		{
			if (CharacterScope.HasUnique(player, AccessKey(trader.Id)))
			{
				list.Add(AccessKey(trader.Id));
			}
		}
		return list;
	}

	public static bool CanAccessTrader(Player player, TraderDefinition trader)
	{
		if (!trader.IsLegendary && !HasAccess(player, trader.Id))
		{
			return IsRewardTierUnlocked(player, trader.BiomeTier);
		}
		return true;
	}

	public static bool CanAccessOffer(Player player, TraderOfferDefinition offer)
	{
		if (!HasAccess(player, offer.TraderId))
		{
			return IsRewardTierUnlocked(player, offer.RequiredTier);
		}
		return true;
	}

	public static bool IsRewardTierUnlocked(int rewardTier)
	{
		return IsRewardTierUnlocked(Player.m_localPlayer, rewardTier);
	}
}
