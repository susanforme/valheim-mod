using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HypnoCode;

namespace ImmersiveTrader;

public static class ItemPurchaseCooldown
{
	private const double DaySeconds = 1800.0;

	private static readonly object Sync = new object();

	private static readonly Dictionary<string, double> LastPurchase = new Dictionary<string, double>();

	private static bool loaded;

	private const double EndedAt = -1000000000000.0;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-item-cooldowns.txt");

	private static bool OfTheWorld(string kind)
	{
		if (!(kind == "contract"))
		{
			return kind == "cargo";
		}
		return true;
	}

	private static string Key(long playerId, string trader, string kind, string item)
	{
		string text = (OfTheWorld(kind) ? WorldTag.Server() : null);
		if (text == null)
		{
			return OldKey(playerId, trader, kind, item);
		}
		return MultiplayerPlayerState.KeyIn(text, playerId, trader, kind, item);
	}

	private static string OldKey(long playerId, string trader, string kind, string item)
	{
		return MultiplayerPlayerState.Key(playerId, trader, kind, item);
	}

	internal static void Reload()
	{
		lock (Sync)
		{
			LastPurchase.Clear();
			loaded = false;
		}
	}

	private static void Load()
	{
		if (loaded)
		{
			return;
		}
		string[] array = StateFile.ReadLines(FilePath);
		string[] array2 = array;
		foreach (string text in array2)
		{
			int num = text.IndexOf('\t');
			if (num > 0 && double.TryParse(text.Substring(num + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !double.IsNaN(result) && !double.IsInfinity(result))
			{
				LastPurchase[text.Substring(0, num)] = result;
			}
		}
		loaded = true;
		if (array.Length <= LastPurchase.Count)
		{
			return;
		}
		try
		{
			StateFile.Rewrite(FilePath, LastPurchase.Select((KeyValuePair<string, double> p) => p.Key + "\t" + p.Value.ToString("R", CultureInfo.InvariantCulture)).ToList());
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Cooldown file not compacted: " + ex.Message);
		}
	}

	public static bool CanBuy(Player player, string trader, string kind, string item, out int daysRemaining)
	{
		int num = ActivitySettings.PurchaseDays(kind);
		return CanBuy(player, trader, kind, item, (num < 0) ? 7 : num, out daysRemaining);
	}

	public static bool CanBuy(Player player, string trader, string kind, string item, double cooldownDays, out int daysRemaining)
	{
		if (ZNet.instance != null && !ZNet.instance.IsServer())
		{
			if (MultiplayerNetwork.TryGetCachedCooldown(player, trader, kind, item, out daysRemaining))
			{
				return daysRemaining <= 0;
			}
			MultiplayerNetwork.RequestCooldown(player, trader, kind, item, cooldownDays);
			daysRemaining = 1;
			return false;
		}
		return CanBuyAuthoritative(player, trader, kind, item, cooldownDays, out daysRemaining);
	}

	public static int DaysLeftForDisplay(Player player, string trader, string kind, string item, double cooldownDays)
	{
		try
		{
			if (ZNet.instance != null && !ZNet.instance.IsServer())
			{
				if (MultiplayerNetwork.TryGetCachedCooldown(player, trader, kind, item, out var days))
				{
					return Math.Max(0, days);
				}
				MultiplayerNetwork.RequestCooldown(player, trader, kind, item, cooldownDays);
				return 0;
			}
			int daysRemaining;
			return (!CanBuyAuthoritative(player, trader, kind, item, cooldownDays, out daysRemaining)) ? daysRemaining : 0;
		}
		catch (Exception)
		{
			return 0;
		}
	}

	internal static bool CanBuyAuthoritative(Player player, string trader, string kind, string item, double cooldownDays, out int daysRemaining)
	{
		return CanBuyAuthoritative(player.GetPlayerID(), trader, kind, item, cooldownDays, out daysRemaining);
	}

	internal static bool CanBuyAuthoritative(long playerId, string trader, string kind, string item, double cooldownDays, out int daysRemaining)
	{
		if (cooldownDays == 0.0)
		{
			daysRemaining = 0;
			return true;
		}
		double num = cooldownDays * 1800.0;
		lock (Sync)
		{
			Load();
			string text = Key(playerId, trader, kind, item);
			double timeSeconds = ZNet.instance.GetTimeSeconds();
			if (LastPurchase.TryGetValue(text, out var value) && timeSeconds - value < num)
			{
				daysRemaining = Math.Max(1, (int)Math.Ceiling((num - (timeSeconds - value)) / 1800.0));
				return false;
			}
			string text2 = OldKey(playerId, trader, kind, item);
			if (text2 != text && LastPurchase.TryGetValue(text2, out value) && OrderWorld.OldCooldownRuns(value, timeSeconds, num))
			{
				daysRemaining = Math.Max(1, (int)Math.Ceiling((num - (timeSeconds - value)) / 1800.0));
				return false;
			}
			daysRemaining = 0;
			return true;
		}
	}

	public static void MarkBought(Player player, string trader, string kind, string item)
	{
		MarkBought(player.GetPlayerID(), trader, kind, item);
		MultiplayerNetwork.InvalidateCooldown(player, trader, kind, item);
	}

	public static void MarkBought(long playerId, string trader, string kind, string item)
	{
		MultiplayerAuthority.RequireServer("purchase cooldown mutation");
		lock (Sync)
		{
			Load();
			string text = Key(playerId, trader, kind, item);
			double timeSeconds = ZNet.instance.GetTimeSeconds();
			StateFile.Append(FilePath, text + "\t" + timeSeconds.ToString("R", CultureInfo.InvariantCulture));
			LastPurchase[text] = timeSeconds;
		}
	}

	internal static List<(long PlayerId, string Kind)> End(long? playerId, string? only = null)
	{
		MultiplayerAuthority.RequireServer("purchase cooldown mutation");
		List<(long, string)> list = new List<(long, string)>();
		lock (Sync)
		{
			Load();
			string text = MultiplayerPlayerState.WorldId();
			string text2 = WorldTag.Server();
			double timeSeconds = ZNet.instance.GetTimeSeconds();
			foreach (KeyValuePair<string, double> item in LastPurchase.ToList())
			{
				string text3;
				try
				{
					text3 = Encoding.UTF8.GetString(Convert.FromBase64String(item.Key));
				}
				catch (FormatException)
				{
					continue;
				}
				string[] array = text3.Split('|');
				if (array.Length == 5 && (!(array[0] != text) || !(array[0] != text2)) && (!(array[3] != "cargo") || !(array[3] != "contract")) && (only == null || !(array[3] != only)) && !(timeSeconds - item.Value >= (double)ActivitySettings.PurchaseDays(array[3]) * 1800.0) && long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && (!playerId.HasValue || result == playerId.Value))
				{
					StateFile.Append(FilePath, item.Key + "\t" + (-1000000000000.0).ToString("R", CultureInfo.InvariantCulture));
					LastPurchase[item.Key] = -1000000000000.0;
					list.Add((result, array[3]));
				}
			}
			return list;
		}
	}

	internal static List<(string Kind, string Item, int Days)> Pending(long playerId, string trader)
	{
		List<(string, string, int)> list = new List<(string, string, int)>();
		lock (Sync)
		{
			Load();
			string text = MultiplayerPlayerState.WorldId();
			string text2 = WorldTag.Server();
			double timeSeconds = ZNet.instance.GetTimeSeconds();
			foreach (KeyValuePair<string, double> item in LastPurchase)
			{
				string text3;
				try
				{
					text3 = Encoding.UTF8.GetString(Convert.FromBase64String(item.Key));
				}
				catch (FormatException)
				{
					continue;
				}
				string[] array = text3.Split('|');
				if (array.Length == 5 && (!(array[0] != text) || !(array[0] != text2)) && (!(array[0] != text2) || !(item.Value > timeSeconds)) && !(array[1] != playerId.ToString(CultureInfo.InvariantCulture)) && !(array[2] != trader) && (!(array[3] != "cargo") || !(array[3] != "contract")))
				{
					double num = (double)ActivitySettings.PurchaseDays(array[3]) * 1800.0 - (timeSeconds - item.Value);
					if (num > 0.0)
					{
						list.Add((array[3], array[4], Math.Max(1, (int)Math.Ceiling(num / 1800.0))));
					}
				}
			}
		}
		return list.OrderBy(((string Kind, string Item, int Days) x) => x.Kind).ThenBy(((string Kind, string Item, int Days) x) => x.Item).ToList();
	}
}
