using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace ImmersiveTrader;

internal static class PassportJudge
{
	internal sealed class Verdict
	{
		internal int Seen;

		internal int Rejected;

		internal int ViaSecret;

		internal int ViaWorld;

		internal readonly List<(PassportData Data, bool Signed)> Accepted = new List<(PassportData, bool)>();
	}

	private static readonly Regex TraderName = new Regex("^[A-Za-z0-9_. -]{1,80}$");

	internal static Verdict Judge(IEnumerable<string> blobs, long playerId, IReadOnlyList<byte[]> mainKeys, byte[] worldKey, bool recoveryOpen, string? ownTag = null, string? ownWorld = null, bool keeps = true)
	{
		Verdict verdict = new Verdict();
		foreach (string blob in blobs)
		{
			verdict.Seen++;
			if (!PassportCodec.TryParse(blob, out PassportData data) || data.PlayerId != playerId)
			{
				verdict.Rejected++;
				continue;
			}
			if (ownTag != null)
			{
				PassportCodec.SplitTag(data.Tag, out string place, out string world);
				if (place != ownTag)
				{
					verdict.Rejected++;
					continue;
				}
				if (!string.IsNullOrEmpty(ownWorld) && ((world.Length > 0) ? (world != ownWorld) : (!keeps)))
				{
					verdict.Rejected++;
					continue;
				}
			}
			bool flag = mainKeys.Any((byte[] k) => PassportCodec.VerifyMain(data, k));
			bool flag2 = (!flag & recoveryOpen) && PassportCodec.VerifyWorld(data, worldKey);
			if (!flag && !flag2)
			{
				verdict.Rejected++;
				continue;
			}
			if (flag)
			{
				verdict.ViaSecret++;
			}
			else
			{
				verdict.ViaWorld++;
			}
			verdict.Accepted.Add((data, flag));
		}
		return verdict;
	}

	internal static List<PassportEntry> Usable(PassportData data, bool signed)
	{
		return data.Entries.Where((PassportEntry e) => TraderName.IsMatch(e.Trader) && (signed || e.Epoch <= 100)).ToList();
	}
}
