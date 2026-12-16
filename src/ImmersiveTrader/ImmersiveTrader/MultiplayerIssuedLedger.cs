using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HypnoCode;
using ImmersiveTrader.Models;

namespace ImmersiveTrader;

internal static class MultiplayerIssuedLedger
{
	private sealed record Entry(string WorldId, long PlayerId, string Kind, string Trader, string Subject, string Context, int Progress, bool Confirmed, bool Consumed, double IssuedAt = 0.0);

	internal sealed record ProgressUpdate(string Token, int Progress, int Required, string Context = "");

	internal sealed record ActiveJob(string Token, string Kind, string Trader, string Subject);

	internal sealed record Order(string Token, string Kind, string Trader, string Subject, double IssuedAt, int Progress, int Required);

	internal sealed record Detail(string Kind, string Subject, int Progress, int Required, double IssuedAt);

	private static readonly object Sync = new object();

	private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>();

	private static bool loaded;

	private static int writesSinceCompact;

	private static readonly Dictionary<string, DateTime> PreparedUtc = new Dictionary<string, DateTime>();

	private static readonly TimeSpan PreparedLifetime = TimeSpan.FromMinutes(2.0);

	private const int CompactEveryWrites = 128;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-issued-ledger.txt");

	private static string WorldNow()
	{
		return WorldTag.Server() ?? MultiplayerPlayerState.WorldId();
	}

	private static bool Here(Entry e)
	{
		return OrderWorld.Here(e.WorldId, WorldTag.Server(), MultiplayerPlayerState.WorldId());
	}

	internal static int Adopt(long playerId, IEnumerable<string> carriedTokens)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger adoption");
		string text = WorldTag.Server();
		if (text == null)
		{
			return 0;
		}
		int num = 0;
		lock (Sync)
		{
			Load();
			string text2 = MultiplayerPlayerState.WorldId();
			foreach (string carriedToken in carriedTokens)
			{
				if (!string.IsNullOrEmpty(carriedToken) && Entries.TryGetValue(carriedToken, out Entry value) && !value.Consumed && value.Confirmed && value.PlayerId == playerId && !WorldTag.IsTag(value.WorldId) && !(value.WorldId != text2))
				{
					Entry entry = value with
					{
						WorldId = text
					};
					Entries[carriedToken] = entry;
					Persist(carriedToken, entry);
					num++;
					Plugin.Log.LogInfo($"{value.Kind} {value.Subject} of player {value.PlayerId} ({value.Trader}) from before the world tags belongs to this world now ({text}).");
				}
			}
			return num;
		}
	}

	internal static void Reload()
	{
		lock (Sync)
		{
			Entries.Clear();
			PreparedUtc.Clear();
			writesSinceCompact = 0;
			loaded = false;
			CargoExpiry.Reload();
		}
	}

	private static void Load()
	{
		if (loaded)
		{
			return;
		}
		loaded = true;
		string[] array = StateFile.ReadLines(FilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if ((array2.Length == 9 || array2.Length == 10 || array2.Length == 11) && long.TryParse(array2[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && int.TryParse(array2[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
			{
				bool flag = array2.Length == 9 || array2[8] == "1";
				bool consumed = ((array2.Length == 9) ? (array2[8] == "1") : (array2[9] == "1"));
				if (flag)
				{
					double issuedAt = ((array2.Length == 11 && double.TryParse(array2[10], NumberStyles.Float, CultureInfo.InvariantCulture, out var result3)) ? result3 : 0.0);
					Entries[array2[0]] = new Entry(array2[1], result, array2[3], array2[4], array2[5], array2[6], result2, flag, consumed, issuedAt);
				}
			}
		}
	}

	internal static string Issue(long playerId, string kind, string trader, string subject, string context = "")
	{
		MultiplayerAuthority.RequireServer("issued-item ledger mutation");
		lock (Sync)
		{
			Load();
			string text = Guid.NewGuid().ToString("N");
			Entry entry = new Entry(WorldNow(), playerId, kind, trader, subject, context, 0, Confirmed: false, Consumed: false, (ZNet.instance != null) ? ZNet.instance.GetTimeSeconds() : 0.0);
			Entries[text] = entry;
			PreparedUtc[text] = DateTime.UtcNow;
			Persist(text, entry);
			return text;
		}
	}

	internal static bool IsValid(long playerId, string token, string kind, string trader, string subject)
	{
		lock (Sync)
		{
			Load();
			Entry value;
			return !string.IsNullOrEmpty(token) && Entries.TryGetValue(token, out value) && !value.Consumed && value.Confirmed && Here(value) && value.PlayerId == playerId && value.Kind == kind && value.Trader == trader && value.Subject == subject;
		}
	}

	internal static bool TryGetContext(long playerId, string token, string kind, string trader, string subject, out string context)
	{
		lock (Sync)
		{
			Load();
			if (IsValid(playerId, token, kind, trader, subject) && Entries.TryGetValue(token, out Entry value))
			{
				context = value.Context;
				return true;
			}
			context = string.Empty;
			return false;
		}
	}

	internal static int CountActive(long playerId, string kind, string? trader = null)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger query");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			return Enumerable.Count(Entries.Values, (Entry e) => !e.Consumed && e.Confirmed && Here(e) && e.PlayerId == playerId && e.Kind == kind && (trader == null || e.Trader == trader));
		}
	}

	internal static bool HasActive(long playerId, string kind, string trader, string subject)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger query");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			return Entries.Values.Any((Entry e) => !e.Consumed && e.Confirmed && Here(e) && e.PlayerId == playerId && e.Kind == kind && e.Trader == trader && e.Subject == subject);
		}
	}

	internal static IReadOnlyList<ActiveJob> GetActive(long playerId, string kind, string trader)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger query");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			return (from p in Entries
				where p.Value.Confirmed && !p.Value.Consumed && Here(p.Value) && p.Value.PlayerId == playerId && p.Value.Kind == kind && p.Value.Trader == trader
				select new ActiveJob(p.Key, p.Value.Kind, p.Value.Trader, p.Value.Subject)).ToArray();
		}
	}

	internal static IReadOnlyList<Order> ActiveOrders(long playerId)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger query");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			string world = WorldNow();
			return Entries.Where((KeyValuePair<string, Entry> p) => p.Value.Confirmed && !p.Value.Consumed && Here(p.Value) && p.Value.PlayerId == playerId).Select((KeyValuePair<string, Entry> p) =>
			{
				Entry e = p.Value;
				TraderActivityDefinition traderActivityDefinition = ((e.Kind == "contract") ? TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == e.Subject && x.TraderId == e.Trader) : null);
				double issuedAt = ((e.Kind == "cargo" && ZNet.instance != null) ? CargoExpiry.Start(world, e.IssuedAt, ZNet.instance.GetTimeSeconds()) : e.IssuedAt);
				return new Order(p.Key, e.Kind, e.Trader, e.Subject, issuedAt, e.Progress, (traderActivityDefinition != null) ? ParseRequired(e.Context, traderActivityDefinition.RequiredAmount) : 0);
			}).ToArray();
		}
	}

	internal static int ClearActive(long playerId, string kind, string? trader)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger clear");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			int num = 0;
			KeyValuePair<string, Entry>[] array = Entries.ToArray();
			for (int i = 0; i < array.Length; i++)
			{
				KeyValuePair<string, Entry> keyValuePair = array[i];
				Entry value = keyValuePair.Value;
				if (!value.Consumed && value.Confirmed && Here(value) && value.PlayerId == playerId && !(value.Kind != kind) && (trader == null || !(value.Trader != trader)))
				{
					Entry entry = value with
					{
						Consumed = true
					};
					Persist(keyValuePair.Key, entry, compact: false);
					Entries[keyValuePair.Key] = entry;
					num++;
				}
			}
			if (writesSinceCompact >= 128)
			{
				Compact();
			}
			if (num > 0)
			{
				Plugin.Log.LogInfo(string.Format("Admin cleared {0} {1} order(s) of player {2}{3}.", num, kind, playerId, (trader != null) ? (" at " + trader) : ""));
			}
			return num;
		}
	}

	internal static bool Lose(string token, string kind)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger loss");
		lock (Sync)
		{
			Load();
			if (string.IsNullOrEmpty(token) || !Entries.TryGetValue(token, out Entry value) || value.Consumed || !value.Confirmed || value.Kind != kind || !Here(value))
			{
				return false;
			}
			Entry entry = value with
			{
				Consumed = true
			};
			Entries[token] = entry;
			Persist(token, entry);
			Plugin.Log.LogInfo($"{kind} {value.Subject} of player {value.PlayerId} ({value.Trader}) was lost on the ground; its slot is free.");
			return true;
		}
	}

	internal static IReadOnlyList<Detail> Details(long playerId, string trader)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger query");
		lock (Sync)
		{
			Load();
			PrunePrepared();
			return (from d in Entries.Values.Where((Entry e) => e.Confirmed && !e.Consumed && Here(e) && e.PlayerId == playerId && e.Trader == trader).Select((Entry e) =>
				{
					TraderActivityDefinition traderActivityDefinition = ((e.Kind == "contract") ? TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == e.Subject && x.TraderId == e.Trader) : null);
					return new Detail(e.Kind, e.Subject, e.Progress, (traderActivityDefinition != null) ? ParseRequired(e.Context, traderActivityDefinition.RequiredAmount) : 0, e.IssuedAt);
				})
				orderby d.Kind, d.Subject
				select d).ToArray();
		}
	}

	internal static bool Cancel(long playerId, string token, string kind, string trader, string subject)
	{
		MultiplayerAuthority.RequireServer("issued-item cancellation");
		lock (Sync)
		{
			Load();
			if (!IsValid(playerId, token, kind, trader, subject))
			{
				return false;
			}
			if (MultiplayerTransactionLedger.HasPendingIssuedItem(playerId, token))
			{
				return false;
			}
			Entry entry = Entries[token] with
			{
				Consumed = true
			};
			Persist(token, entry, compact: false);
			Entries[token] = entry;
			if (writesSinceCompact >= 128)
			{
				Compact();
			}
			return true;
		}
	}

	internal static IReadOnlyList<ProgressUpdate> GetContractProgress(long playerId)
	{
		MultiplayerAuthority.RequireServer("contract progress snapshot");
		List<ProgressUpdate> list = new List<ProgressUpdate>();
		lock (Sync)
		{
			Load();
			PrunePrepared();
			foreach (KeyValuePair<string, Entry> entry in Entries)
			{
				Entry e = entry.Value;
				if (!e.Consumed && e.Confirmed && Here(e) && e.PlayerId == playerId && !(e.Kind != "contract"))
				{
					TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == e.Subject && x.TraderId == e.Trader);
					if (!(traderActivityDefinition == null))
					{
						list.Add(new ProgressUpdate(entry.Key, e.Progress, ParseRequired(e.Context, traderActivityDefinition.RequiredAmount), e.Context));
					}
				}
			}
			return list;
		}
	}

	internal static IReadOnlyList<ProgressUpdate> RegisterContractKill(long playerId, string prefabName, IReadOnlyCollection<string> carriedTokens)
	{
		MultiplayerAuthority.RequireServer("contract kill progress");
		List<ProgressUpdate> list = new List<ProgressUpdate>();
		lock (Sync)
		{
			Load();
			PrunePrepared();
			HashSet<string> hashSet = new HashSet<string>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, Entry> item in new List<KeyValuePair<string, Entry>>(Entries))
			{
				Entry e = item.Value;
				if (!carriedTokens.Contains(item.Key) || e.Consumed || !e.Confirmed || !Here(e) || e.PlayerId != playerId || e.Kind != "contract")
				{
					continue;
				}
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == e.Subject && x.TraderId == e.Trader);
				if (traderActivityDefinition == null || hashSet.Contains(traderActivityDefinition.Id))
				{
					continue;
				}
				int num = ParseRequired(e.Context, traderActivityDefinition.RequiredAmount);
				if (e.Progress >= num)
				{
					continue;
				}
				Entry entry;
				if (ContractTargets.IsComposite(traderActivityDefinition.TargetPrefab))
				{
					IReadOnlyList<ContractTargets.Part> readOnlyList = ContractTargets.Parts(traderActivityDefinition.TargetPrefab);
					int[] array = ContractTargets.ReadPartProgress(e.Context, readOnlyList.Count);
					int num2 = -1;
					for (int num3 = 0; num3 < readOnlyList.Count; num3++)
					{
						if (num2 >= 0)
						{
							break;
						}
						if (array[num3] < readOnlyList[num3].Count && ContractTargets.PartMatches(readOnlyList[num3], prefabName))
						{
							num2 = num3;
						}
					}
					if (num2 < 0)
					{
						continue;
					}
					array[num2]++;
					entry = e with
					{
						Progress = Math.Min(num, array.Sum()),
						Context = ContractTargets.WritePartProgress(e.Context, array)
					};
				}
				else
				{
					if (!ContractTargets.Matches(traderActivityDefinition.TargetPrefab, prefabName))
					{
						continue;
					}
					entry = e with
					{
						Progress = Math.Min(num, e.Progress + 1)
					};
				}
				Entries[item.Key] = entry;
				Persist(item.Key, entry);
				hashSet.Add(traderActivityDefinition.Id);
				list.Add(new ProgressUpdate(item.Key, entry.Progress, num, entry.Context));
			}
			return list;
		}
	}

	internal static bool TryGetCompletedContract(long playerId, string token, string trader, string contractId, out Skills.SkillType rewardSkill)
	{
		rewardSkill = Skills.SkillType.None;
		lock (Sync)
		{
			Load();
			if (!IsValid(playerId, token, "contract", trader, contractId) || !Entries.TryGetValue(token, out Entry value))
			{
				return false;
			}
			TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == contractId && x.TraderId == trader);
			if (traderActivityDefinition == null || value.Progress < ParseRequired(value.Context, traderActivityDefinition.RequiredAmount))
			{
				return false;
			}
			string[] array = value.Context.Split('|');
			if (array.Length > 1 && Enum.TryParse<Skills.SkillType>(array[1], out var result))
			{
				rewardSkill = result;
			}
			else
			{
				rewardSkill = traderActivityDefinition.RewardSkill;
			}
			return true;
		}
	}

	private static int ParseRequired(string context, int fallback)
	{
		string[] array = context.Split('|');
		if (array.Length == 0 || !int.TryParse(array[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result <= 0)
		{
			return fallback;
		}
		return result;
	}

	internal static bool Confirm(long playerId, string token, string kind, string trader, string subject)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger confirm");
		lock (Sync)
		{
			Load();
			if (string.IsNullOrEmpty(token) || !Entries.TryGetValue(token, out Entry value) || value.Consumed || !Here(value) || value.PlayerId != playerId || value.Kind != kind || value.Trader != trader || value.Subject != subject)
			{
				return false;
			}
			if (value.Confirmed)
			{
				return true;
			}
			PreparedUtc.Remove(token);
			Entry entry = value with
			{
				Confirmed = true
			};
			Entries[token] = entry;
			Persist(token, entry);
			return true;
		}
	}

	internal static bool Consume(long playerId, string token, string kind, string trader, string subject)
	{
		MultiplayerAuthority.RequireServer("issued-item ledger consume");
		lock (Sync)
		{
			Load();
			if (string.IsNullOrEmpty(token) || !Entries.TryGetValue(token, out Entry value) || value.Consumed || !Here(value) || value.PlayerId != playerId || value.Kind != kind || value.Trader != trader || value.Subject != subject)
			{
				return false;
			}
			PreparedUtc.Remove(token);
			Entry entry = value with
			{
				Consumed = true
			};
			Entries[token] = entry;
			Persist(token, entry);
			return true;
		}
	}

	private static void ExpireContracts()
	{
		if (ZNet.instance == null)
		{
			return;
		}
		double timeSeconds = ZNet.instance.GetTimeSeconds();
		KeyValuePair<string, Entry>[] array = Entries.ToArray();
		for (int i = 0; i < array.Length; i++)
		{
			KeyValuePair<string, Entry> keyValuePair = array[i];
			Entry e = keyValuePair.Value;
			if (e.Consumed || !e.Confirmed || !Here(e))
			{
				continue;
			}
			if (e.Kind == "cargo")
			{
				ExpireCargo(keyValuePair.Key, e, timeSeconds);
			}
			else
			{
				if (e.Kind != "contract" || !ContractExpiry.Limited(e.Trader))
				{
					continue;
				}
				if (e.IssuedAt <= 0.0)
				{
					Entry entry = e with
					{
						IssuedAt = timeSeconds
					};
					Entries[keyValuePair.Key] = entry;
					Persist(keyValuePair.Key, entry);
					continue;
				}
				TraderActivityDefinition traderActivityDefinition = TraderActivityRegistry.Activities.FirstOrDefault((TraderActivityDefinition x) => x.Id == e.Subject && x.TraderId == e.Trader);
				if (e.Progress < ParseRequired(e.Context, traderActivityDefinition?.RequiredAmount ?? int.MaxValue) && !(timeSeconds - e.IssuedAt < ContractExpiry.LifetimeSeconds))
				{
					Entry entry2 = e with
					{
						Consumed = true
					};
					Entries[keyValuePair.Key] = entry2;
					Persist(keyValuePair.Key, entry2);
					Plugin.Log.LogInfo($"Contract {e.Subject} of player {e.PlayerId} ({e.Trader}) expired after {ContractExpiry.LifetimeDays:0} Valheim days.");
				}
			}
		}
	}

	private static void ExpireCargo(string token, Entry e, double now)
	{
		string world = WorldNow();
		if (Here(e) && CargoExpiry.Limited(e.Trader) && !(now - CargoExpiry.Start(world, e.IssuedAt, now) < CargoExpiry.LifetimeSeconds))
		{
			Entry entry = e with
			{
				Consumed = true
			};
			Entries[token] = entry;
			Persist(token, entry);
			Plugin.Log.LogInfo($"Cargo {e.Subject} of player {e.PlayerId} ({e.Trader}) expired after {ActivitySettings.CargoLifetime.Value} Valheim days.");
		}
	}

	private static void PrunePrepared()
	{
		ExpireContracts();
		DateTime cutoff = DateTime.UtcNow - PreparedLifetime;
		bool flag = false;
		string[] array = (from x in PreparedUtc
			where x.Value < cutoff
			select x.Key).ToArray();
		foreach (string key in array)
		{
			PreparedUtc.Remove(key);
			if (Entries.TryGetValue(key, out Entry value) && !value.Confirmed)
			{
				Entries.Remove(key);
				flag = true;
			}
		}
		if (flag)
		{
			Compact();
		}
	}

	private static string Serialize(string token, Entry entry)
	{
		return token + "\t" + entry.WorldId + "\t" + entry.PlayerId.ToString(CultureInfo.InvariantCulture) + "\t" + entry.Kind + "\t" + entry.Trader + "\t" + entry.Subject + "\t" + entry.Context + "\t" + entry.Progress.ToString(CultureInfo.InvariantCulture) + "\t" + (entry.Confirmed ? "1" : "0") + "\t" + (entry.Consumed ? "1" : "0") + "\t" + entry.IssuedAt.ToString("R", CultureInfo.InvariantCulture);
	}

	private static void Persist(string token, Entry entry, bool compact = true)
	{
		StateFile.Append(FilePath, Serialize(token, entry));
		if ((++writesSinceCompact >= 128) & compact)
		{
			Compact();
		}
	}

	private static void Compact()
	{
		StateFile.Rewrite(FilePath, (from pair in Entries
			where !pair.Value.Consumed && pair.Value.Confirmed
			select Serialize(pair.Key, pair.Value)).ToList());
		writesSinceCompact = 0;
	}

	internal static string Issue(Player player, string kind, string trader, string subject, string context = "")
	{
		return Issue(player.GetPlayerID(), kind, trader, subject, context);
	}

	internal static bool IsValid(Player player, string token, string kind, string trader, string subject)
	{
		return IsValid(player.GetPlayerID(), token, kind, trader, subject);
	}

	internal static bool TryGetContext(Player player, string token, string kind, string trader, string subject, out string context)
	{
		return TryGetContext(player.GetPlayerID(), token, kind, trader, subject, out context);
	}

	internal static int CountActive(Player player, string kind, string? trader = null)
	{
		return CountActive(player.GetPlayerID(), kind, trader);
	}

	internal static bool HasActive(Player player, string kind, string trader, string subject)
	{
		return HasActive(player.GetPlayerID(), kind, trader, subject);
	}

	internal static IReadOnlyList<ProgressUpdate> GetContractProgress(Player player)
	{
		return GetContractProgress(player.GetPlayerID());
	}

	internal static IReadOnlyList<ProgressUpdate> RegisterContractKill(Player player, string prefabName, IReadOnlyCollection<string> carriedTokens)
	{
		return RegisterContractKill(player.GetPlayerID(), prefabName, carriedTokens);
	}

	internal static bool TryGetCompletedContract(Player player, string token, string trader, string contractId, out Skills.SkillType rewardSkill)
	{
		return TryGetCompletedContract(player.GetPlayerID(), token, trader, contractId, out rewardSkill);
	}

	internal static bool Confirm(Player player, string token, string kind, string trader, string subject)
	{
		return Confirm(player.GetPlayerID(), token, kind, trader, subject);
	}

	internal static bool Consume(Player player, string token, string kind, string trader, string subject)
	{
		return Consume(player.GetPlayerID(), token, kind, trader, subject);
	}

	internal static IReadOnlyList<ActiveJob> GetActive(Player player, string kind, string trader)
	{
		return GetActive(player.GetPlayerID(), kind, trader);
	}

	internal static bool Cancel(Player player, string token, string kind, string trader, string subject)
	{
		return Cancel(player.GetPlayerID(), token, kind, trader, subject);
	}
}
