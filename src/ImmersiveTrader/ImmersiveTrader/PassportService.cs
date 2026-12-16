using System;
using System.Collections.Generic;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class PassportService
{
	internal sealed class ClaimResult
	{
		internal bool Deferred;

		internal int Seen;

		internal int Rejected;

		internal int ViaSecret;

		internal int ViaWorld;

		internal readonly List<(string Trader, int Before, int After)> Changed = new List<(string, int, int)>();
	}

	internal const int RecoveryDays = 7;

	private const double EstablishedWorldSeconds = 5400.0;

	private const string SecretFileName = "ImmersiveTrader-secret.txt";

	private static readonly object Sync = new object();

	private static SecretBook? book;

	private static string SecretPath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-secret.txt");

	internal static void Forget()
	{
		lock (Sync)
		{
			book = null;
		}
	}

	private static (string Name, string SeedName, int Seed) WorldInfo()
	{
		World world = ZNet.World;
		return (Name: world?.m_name ?? "", SeedName: world?.m_seedName ?? "", Seed: world?.m_seed ?? 0);
	}

	internal static string TagOfThisWorld()
	{
		var (name, seedName, seed) = WorldInfo();
		return PassportCodec.Tag(name, seedName, seed);
	}

	private static SecretBook? Book()
	{
		lock (Sync)
		{
			if (!WorldStore.Ready())
			{
				return null;
			}
			if (book != null)
			{
				return book;
			}
			string secretPath = SecretPath;
			string[] current = StateFile.ReadLines(secretPath);
			SecretBook secretBook = SecretBook.Parse(current);
			if (!secretBook.Any)
			{
				long ticks = DateTime.UtcNow.Ticks;
				bool flag = ZNet.instance != null && ZNet.instance.GetTimeSeconds() > 5400.0;
				bool nothingKept = TraderReputation.HoldsNothing();
				SecretPolicy.MakeSecret(secretBook, ticks, flag, nothingKept, TimeSpan.FromDays(7.0).Ticks, out var windowOpened);
				if (windowOpened)
				{
					Plugin.Log.LogWarning($"Passports: this server has no secret and no reputation in a world that has been played for {ZNet.instance.GetTimeSeconds() / 1800.0:0} days: a new secret was made and the characters can bring their reputation back with their passports for {7} days (until {new DateTime(secretBook.RecoveryUntil, DateTimeKind.Utc):yyyy-MM-dd HH:mm} UTC).");
				}
				else
				{
					WorldCheck.StateNote("Passports: a new secret was made for this server" + (flag ? " (the reputation is kept, no recovery window is needed)." : " (a new world)."));
				}
			}
			List<string> lines = secretBook.ToLines();
			if (!StandingMerge.Same(current, lines))
			{
				try
				{
					StateFile.Rewrite(secretPath, lines);
				}
				catch (Exception ex)
				{
					Plugin.Log.LogWarning("Passports: the secret file could not be written to BepInEx/data: " + ex.Message);
				}
			}
			book = secretBook;
			return book;
		}
	}

	internal static List<string> Describe()
	{
		SecretBook secretBook = Book();
		if (secretBook == null)
		{
			return new List<string> { "Passports: the world is not loaded yet, nothing is signed or checked until it is." };
		}
		List<string> list = new List<string> { $"Passports: {secretBook.Secrets.Count} secret(s) of this server (newest made {new DateTime(secretBook.Secrets[secretBook.Newest()], DateTimeKind.Utc):yyyy-MM-dd HH:mm} UTC); world tag {TagOfThisWorld()}." };
		long ticks = DateTime.UtcNow.Ticks;
		string item;
		if (secretBook.RecoveryUntil > ticks)
		{
			item = $"  RECOVERY WINDOW OPEN until {new DateTime(secretBook.RecoveryUntil, DateTimeKind.Utc):yyyy-MM-dd HH:mm} UTC: characters bring back their reputation with the passports they carry.";
		}
		else
		{
			item = ((secretBook.RecoveryUntil > 0) ? $"  recovery window closed ({new DateTime(secretBook.RecoveryUntil, DateTimeKind.Utc):yyyy-MM-dd HH:mm} UTC): only passports signed by this server's secret count." : "  no recovery window (the reputation of this world was never lost).");
		}
		list.Add(item);
		return list;
	}

	internal static bool RecoveryOpen()
	{
		SecretBook secretBook = Book();
		if (secretBook != null)
		{
			return DateTime.UtcNow.Ticks < secretBook.RecoveryUntil;
		}
		return false;
	}

	internal static string? Issue(long playerId)
	{
		SecretBook secretBook = Book();
		if (secretBook == null)
		{
			return null;
		}
		(string Name, string SeedName, int Seed) tuple = WorldInfo();
		string item = tuple.Name;
		string item2 = tuple.SeedName;
		int item3 = tuple.Seed;
		List<PassportEntry> list = TraderReputation.SnapshotFor(playerId);
		if (list.Count > 64)
		{
			list = list.Take(64).ToList();
		}
		return PassportCodec.Build(PassportCodec.MainKey(secretBook.Newest()), PassportCodec.WorldKey(item, item2, item3), PassportCodec.FullTag(PassportCodec.Tag(item, item2, item3), WorldScope.Own()), playerId, DateTimeOffset.UtcNow.ToUnixTimeSeconds(), list);
	}

	internal static ClaimResult Process(long playerId, IReadOnlyList<string> blobs)
	{
		ClaimResult claimResult = new ClaimResult();
		SecretBook secretBook = Book();
		if (secretBook == null)
		{
			claimResult.Deferred = true;
			return claimResult;
		}
		List<byte[]> mainKeys = secretBook.Secrets.Keys.Select(PassportCodec.MainKey).ToList();
		(string Name, string SeedName, int Seed) tuple = WorldInfo();
		string item = tuple.Name;
		string item2 = tuple.SeedName;
		int item3 = tuple.Seed;
		byte[] worldKey = PassportCodec.WorldKey(item, item2, item3);
		bool recoveryOpen = DateTime.UtcNow.Ticks < secretBook.RecoveryUntil;
		PassportJudge.Verdict verdict = PassportJudge.Judge(blobs, playerId, mainKeys, worldKey, recoveryOpen, PassportCodec.Tag(item, item2, item3), WorldScope.Own(), WorldScope.Keeps());
		claimResult.Seen = verdict.Seen;
		claimResult.Rejected = verdict.Rejected;
		claimResult.ViaSecret = verdict.ViaSecret;
		claimResult.ViaWorld = verdict.ViaWorld;
		foreach (var (data, flag) in verdict.Accepted)
		{
			foreach (var item4 in TraderReputation.Absorb(playerId, PassportJudge.Usable(data, flag)))
			{
				claimResult.Changed.Add(item4);
				Plugin.Log.LogWarning(string.Format("Passports: player {0}, trader {1}: reputation {2} -> {3} from the character's passport ({4}).", playerId, item4.Trader, item4.Before, item4.After, flag ? "signed by this server" : "recovery window, world signature"));
			}
		}
		return claimResult;
	}
}
