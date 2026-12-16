using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HypnoCode;

namespace ImmersiveTrader;

public static class TraderReputation
{
	private sealed class Decoded
	{
		internal string World = "";

		internal long Player;

		internal string Trader = "";
	}

	public const int ContractPoints = 2;

	public const int Maximum = 64;

	private static readonly StandingStore Store = CreateStore();

	private static readonly Dictionary<long, int> Versions = new Dictionary<long, int>();

	private const string WorldsFileName = "ImmersiveTrader-reputation-worlds.txt";

	private static string? _own;

	private static bool _ownKeeps;

	private static ZNet? _ownFor;

	private static IReadOnlyCollection<string>? _readIds;

	private static IReadOnlyCollection<string>? _readIdsLineage;

	private static readonly Dictionary<string, Decoded?> DecodeCache = new Dictionary<string, Decoded>(StringComparer.Ordinal);

	private static object Sync => Store.Sync;

	private static Dictionary<string, Standing> Table => Store.Table;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-reputation.txt");

	private static string WorldsPath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-reputation-worlds.txt");

	public static int CargoPoints(int sourceBiomeTier, int targetBiomeTier)
	{
		return 2 * (Math.Min(4, Math.Abs(sourceBiomeTier - targetBiomeTier)) + 1);
	}

	private static StandingStore CreateStore()
	{
		return new StandingStore(() => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-reputation.txt"), 64)
		{
			OnLoaded = (int lines, bool worldPending) =>
			{
				Summarize(lines, worldPending);
			}
		};
	}

	private static string Key(long playerId, string trader)
	{
		return MultiplayerPlayerState.KeyIn(OwnWorld() ?? MultiplayerPlayerState.WorldId(), playerId, trader);
	}

	internal static void Reload()
	{
		ForgetWorld();
		Store.Reload();
	}

	private static void ForgetWorld()
	{
		_own = null;
		_ownFor = null;
		_readIds = null;
		_readIdsLineage = null;
	}

	internal static void MarkNewWorld(string uid, string name)
	{
		try
		{
			StateFile.Append(WorldsPath, uid + "\tnew\t" + name);
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Reputation: the new world could not be written down: " + ex.Message);
		}
	}

	private static List<string> WorldLines()
	{
		try
		{
			return StateFile.ReadLines(WorldsPath).ToList();
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Reputation: the list of worlds could not be read: " + ex.Message);
			return new List<string>();
		}
	}

	private static string? OwnWorld()
	{
		ZNet instance = ZNet.instance;
		if (instance == null || !instance.IsServer())
		{
			return null;
		}
		if (_own != null && _ownFor == instance)
		{
			return _own;
		}
		try
		{
			string tag = WorldTag.Server();
			if (tag == null)
			{
				return null;
			}
			string text = WorldStore.ReadReputationKind();
			if (text != "kept" && text != "new")
			{
				MultiplayerPlayerState.WorldId();
				string uid = MultiplayerPlayerState.RawWorldIdOrThrow();
				string name = instance.GetWorldName();
				List<string> source = WorldLines();
				bool flag = source.Any((string l) => l.StartsWith(uid + "\tnew", StringComparison.Ordinal));
				bool flag2 = source.Any((string l) =>
				{
					string[] array = l.Split('\t');
					return array.Length >= 3 && array[0] == "name" && array[1] == name && array[2] != tag;
				});
				text = ((flag | flag2) ? "new" : "kept");
				WorldStore.WriteReputationKind(text);
				if (!source.Any((string l) => l == "name\t" + name + "\t" + tag))
				{
					StateFile.Append(WorldsPath, "name\t" + name + "\t" + tag);
				}
				WorldCheck.StateNote((text == "new") ? ("Reputation: world '" + name + "' is a new world (" + (flag ? "seen for the first time" : "another world of this name has its own reputation") + "): its reputation starts from nothing, kept under " + tag + ".") : ("Reputation: world '" + name + "' keeps what it had; from now on its reputation is its own, kept under " + tag + "."));
			}
			_own = tag;
			_ownKeeps = text == "kept";
			_ownFor = instance;
			_readIds = null;
			_readIdsLineage = null;
			WorldCheck.ReputationInfo reputationRead = WorldCheck.ReputationRead;
			if (reputationRead != null)
			{
				HashSet<string> ids = new HashSet<string>(ReadIds());
				reputationRead.WorldId = tag;
				reputationRead.NewWorld = !_ownKeeps;
				reputationRead.Here = Enumerable.Count(Entries(), ((string World, string Player, string Trader, int Points) e) => ids.Contains(e.World));
			}
			return tag;
		}
		catch (Exception ex)
		{
			LogLimit.Warn(Plugin.Log, "reputation.world", "Reputation: the world's own id is not known (" + ex.Message + "); the state id is used for now.");
			return null;
		}
	}

	private static IReadOnlyCollection<string> ReadIds()
	{
		string text = OwnWorld();
		IReadOnlyCollection<string> readOnlyCollection = MultiplayerPlayerState.LineageIds();
		if (text == null)
		{
			return readOnlyCollection;
		}
		if (_readIds != null && _readIdsLineage == readOnlyCollection)
		{
			return _readIds;
		}
		List<string> list = new List<string> { text };
		if (_ownKeeps)
		{
			foreach (string item in readOnlyCollection)
			{
				if (item != text)
				{
					list.Add(item);
				}
			}
		}
		_readIds = list;
		_readIdsLineage = readOnlyCollection;
		return list;
	}

	internal static string? WorldOwn()
	{
		lock (Sync)
		{
			return OwnWorld();
		}
	}

	internal static bool WorldKeeps()
	{
		lock (Sync)
		{
			return OwnWorld() == null || _ownKeeps;
		}
	}

	internal static IReadOnlyCollection<string> WorldReadIds()
	{
		lock (Sync)
		{
			return ReadIds();
		}
	}

	private static void EnsureLoaded()
	{
		Store.EnsureLoaded();
	}

	private static Decoded? Decode(string key)
	{
		if (DecodeCache.TryGetValue(key, out Decoded value))
		{
			return value;
		}
		Decoded decoded = null;
		try
		{
			string[] array = Encoding.UTF8.GetString(Convert.FromBase64String(key)).Split('|');
			if (array.Length >= 3 && long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
			{
				decoded = new Decoded
				{
					World = array[0],
					Player = result,
					Trader = array[2]
				};
			}
		}
		catch (FormatException)
		{
		}
		DecodeCache[key] = decoded;
		return decoded;
	}

	private static List<(string World, string Player, string Trader, int Points)> Entries()
	{
		List<(string, string, string, int)> list = new List<(string, string, string, int)>();
		foreach (KeyValuePair<string, Standing> item in Table)
		{
			Decoded decoded = Decode(item.Key);
			if (decoded != null)
			{
				list.Add((decoded.World, decoded.Player.ToString(CultureInfo.InvariantCulture), decoded.Trader, item.Value.Points));
			}
		}
		return list;
	}

	internal static Dictionary<string, int> WorldCounts()
	{
		lock (Sync)
		{
			EnsureLoaded();
			Dictionary<string, int> dictionary = new Dictionary<string, int>();
			foreach (KeyValuePair<string, Standing> item in Table)
			{
				Decoded decoded = Decode(item.Key);
				if (decoded != null && !WorldTag.IsTag(decoded.World))
				{
					dictionary[decoded.World] = ((!dictionary.TryGetValue(decoded.World, out var value)) ? 1 : (value + 1));
				}
			}
			return dictionary;
		}
	}

	internal static bool HoldsNothing()
	{
		return Store.HoldsNothing();
	}

	private static void Summarize(int lineCount, bool worldPending)
	{
		try
		{
			Dictionary<string, int> dictionary = (from e in Entries()
				group e by e.World).ToDictionary((IGrouping<string, (string World, string Player, string Trader, int Points)> g) => g.Key, (IGrouping<string, (string World, string Player, string Trader, int Points)> g) => g.Count());
			string text = MultiplayerPlayerState.PeekWorldId();
			int here = ((text != null && dictionary.TryGetValue(text, out var value)) ? value : 0);
			WorldCheck.ReputationRead = new WorldCheck.ReputationInfo
			{
				Lines = lineCount,
				Entries = Table.Count,
				WorldId = text,
				Here = here,
				ByWorld = dictionary,
				Pending = worldPending
			};
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Reputation summary failed: " + ex.Message);
		}
	}

	internal static List<string> DescribeState()
	{
		List<string> list = new List<string>();
		lock (Sync)
		{
			EnsureLoaded();
			string current = null;
			try
			{
				current = OwnWorld() ?? MultiplayerPlayerState.WorldId();
			}
			catch (Exception)
			{
			}
			HashSet<string> lineage = new HashSet<string>();
			try
			{
				lineage = new HashSet<string>(ReadIds());
			}
			catch (Exception)
			{
			}
			if (_own != null && _ownFor == ZNet.instance)
			{
				list.Add(_ownKeeps ? ("Reputation of this world: its own, under " + _own + "; it also reads what it had before under " + string.Join(", ", lineage.Where((string id) => id != _own)) + ".") : ("Reputation of this world: its own, under " + _own + " (a new world: nothing from before)."));
			}
			List<(string, string, string, int)> list2 = Entries();
			List<(string, string, string, int)> list3 = list2.Where(((string World, string Player, string Trader, int Points) e) => lineage.Contains(e.World) || e.World == current).ToList();
			list.Add("World: " + MultiplayerPlayerState.DescribeWorldId() + ". Ids in the reputation state: " + string.Join(", ", list2.GroupBy(((string World, string Player, string Trader, int Points) e) => e.World).Select((IGrouping<string, (string World, string Player, string Trader, int Points)> g) => g.Key + ((g.Key == current) ? " (read)" : "") + " = " + g.Count() + " entries, " + g.Select(((string World, string Player, string Trader, int Points) e) => e.Player).Distinct().Count() + " players")) + ".");
			list.Add($"Reputation: {list3.Count} entries for this world, {list3.Select(((string World, string Player, string Trader, int Points) e) => e.Player).Distinct().Count()} players; {list2.Count - list3.Count} entries under other world ids.");
			foreach (IGrouping<string, (string, string, string, int)> item in list3.GroupBy(((string World, string Player, string Trader, int Points) e) => e.Player).OrderByDescending((IGrouping<string, (string World, string Player, string Trader, int Points)> g) => g.Sum(((string World, string Player, string Trader, int Points) e) => e.Points)).Take(30))
			{
				list.Add("  player " + item.Key + ": " + string.Join(", ", item.OrderByDescending(((string World, string Player, string Trader, int Points) e) => e.Points).Select(((string World, string Player, string Trader, int Points) e) => e.Trader + " " + e.Points)));
			}
			return list;
		}
	}

	public static int Get(Player player, string trader)
	{
		if (ZNet.instance != null && !ZNet.instance.IsServer())
		{
			if (MultiplayerNetwork.TryGetCachedReputation(player, trader, out var value))
			{
				return value;
			}
			MultiplayerNetwork.RequestReputation(player, trader);
			return 0;
		}
		return GetAuthoritative(player, trader);
	}

	internal static int GetAuthoritative(Player player, string trader)
	{
		return GetAuthoritative(player.GetPlayerID(), trader);
	}

	internal static int GetAuthoritative(long playerId, string trader)
	{
		lock (Sync)
		{
			EnsureLoaded();
			return EffectiveLocked(playerId, trader).Points;
		}
	}

	private static Standing EffectiveLocked(long playerId, string trader)
	{
		Standing standing = new Standing();
		foreach (string item in ReadIds())
		{
			if (Table.TryGetValue(MultiplayerPlayerState.KeyIn(item, playerId, trader), out Standing value) && (value.Epoch > standing.Epoch || (value.Epoch == standing.Epoch && value.Points > standing.Points)))
			{
				standing.Epoch = value.Epoch;
				standing.Points = value.Points;
			}
		}
		return standing;
	}

	internal static int GetLevel(long playerId, string trader)
	{
		return Level(GetAuthoritative(playerId, trader));
	}

	internal static string RewardIdentity(long playerId, string trader)
	{
		return MultiplayerPlayerState.KeyIn(WorldScope.Id(), playerId, trader);
	}

	internal static List<string> RewardIdentities(long playerId, string trader)
	{
		return (from id in WorldScope.ReadIds()
			select MultiplayerPlayerState.KeyIn(id, playerId, trader)).ToList();
	}

	public static int GetLevel(Player player, string trader)
	{
		return Level(Get(player, trader));
	}

	internal static string RewardIdentity(Player player, string trader)
	{
		return RewardIdentity(MultiplayerPlayerState.PlayerId(player), trader);
	}

	private static void WriteLocked(string key, int epoch, int points)
	{
		Store.Write(key, epoch, points);
	}

	private static void BumpLocked(long playerId)
	{
		Versions[playerId] = ((!Versions.TryGetValue(playerId, out var value)) ? 1 : (value + 1));
	}

	internal static int Version(long playerId)
	{
		lock (Sync)
		{
			int value;
			return Versions.TryGetValue(playerId, out value) ? value : 0;
		}
	}

	public static int Add(Player player, string trader, int amount)
	{
		return Add(player.GetPlayerID(), trader, amount);
	}

	public static int Add(long playerId, string trader, int amount)
	{
		MultiplayerAuthority.RequireServer("reputation mutation");
		if (amount <= 0)
		{
			return GetAuthoritative(playerId, trader);
		}
		int num;
		lock (Sync)
		{
			EnsureLoaded();
			Standing standing = EffectiveLocked(playerId, trader);
			num = Math.Min(64, standing.Points + amount);
			if (num != standing.Points)
			{
				WriteLocked(Key(playerId, trader), standing.Epoch, num);
				BumpLocked(playerId);
			}
		}
		MultiplayerNetwork.CacheReputation(playerId, trader, num);
		return num;
	}

	public static int Reset(Player player, string trader)
	{
		return Reset(player.GetPlayerID(), trader);
	}

	public static int Reset(long playerId, string trader)
	{
		MultiplayerAuthority.RequireServer("reputation reset");
		lock (Sync)
		{
			EnsureLoaded();
			Standing standing = EffectiveLocked(playerId, trader);
			if (standing.Points == 0)
			{
				return 0;
			}
			WriteLocked(Key(playerId, trader), standing.Epoch + 1, 0);
			BumpLocked(playerId);
			return standing.Points;
		}
	}

	internal static List<PassportEntry> SnapshotFor(long playerId)
	{
		lock (Sync)
		{
			EnsureLoaded();
			HashSet<string> hashSet = new HashSet<string>(ReadIds());
			Dictionary<string, Standing> dictionary = new Dictionary<string, Standing>(StringComparer.Ordinal);
			foreach (KeyValuePair<string, Standing> item in Table)
			{
				Decoded decoded = Decode(item.Key);
				if (decoded != null && decoded.Player == playerId && hashSet.Contains(decoded.World))
				{
					StandingMerge.Raise(dictionary, decoded.Trader, item.Value.Epoch, item.Value.Points, 64);
				}
			}
			return (from p in dictionary.Where((KeyValuePair<string, Standing> p) => p.Value.Points > 0 || p.Value.Epoch > 0).OrderBy((KeyValuePair<string, Standing> p) => p.Key, StringComparer.Ordinal)
				select new PassportEntry(p.Key, p.Value.Points, p.Value.Epoch)).ToList();
		}
	}

	internal static List<(string Trader, int Before, int After)> Absorb(long playerId, IEnumerable<PassportEntry> entries)
	{
		List<(string, int, int)> list = new List<(string, int, int)>();
		lock (Sync)
		{
			EnsureLoaded();
			foreach (PassportEntry entry in entries)
			{
				Standing standing = EffectiveLocked(playerId, entry.Trader);
				int num = Math.Clamp(entry.Points, 0, 64);
				if (entry.Epoch > standing.Epoch || (entry.Epoch == standing.Epoch && num > standing.Points))
				{
					WriteLocked(Key(playerId, entry.Trader), entry.Epoch, num);
					BumpLocked(playerId);
					list.Add((entry.Trader, standing.Points, num));
				}
			}
		}
		foreach (var item in list)
		{
			MultiplayerNetwork.CacheReputation(playerId, item.Item1, item.Item3);
		}
		return list;
	}

	public static string DescribeStanding(Player player, string trader)
	{
		int num = Level(Get(player, trader));
		string text = new string('★', num);
		string text2 = new string('☆', 5 - num);
		return "<color=yellow>" + text + "</color><color=#888888>" + text2 + "</color> <color=yellow>" + LevelName(num) + "</color>";
	}

	public static string Describe(Player player, string trader)
	{
		int num = Get(player, trader);
		int num2 = Level(num);
		return Tr.F("{0}/{1} (level {2}/5: {3})", num, 64, num2, LevelName(num2));
	}

	private static int Level(int points)
	{
		if (points < 64)
		{
			if (points < 44)
			{
				if (points < 28)
				{
					if (points < 12)
					{
						return 1;
					}
					return 2;
				}
				return 3;
			}
			return 4;
		}
		return 5;
	}

	internal static int LevelOf(int points)
	{
		return Level(points);
	}

	internal static string NameOf(int level)
	{
		return LevelName(level);
	}

	internal static int NextLevelAt(int points)
	{
		if (points < 44)
		{
			if (points < 28)
			{
				if (points < 12)
				{
					return 12;
				}
				return 28;
			}
			return 44;
		}
		return 64;
	}

	private static string LevelName(int level)
	{
		return level switch
		{
			1 => Tr.T("Skeptical"),
			2 => Tr.T("Neutral"),
			3 => Tr.T("Favorable"),
			4 => Tr.T("Friendly"),
			_ => Tr.T("Trusted"),
		};
	}
}
