using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ImmersiveTrader;

internal static class PassportCodec
{
	internal const string Prefix = "ITP2";

	internal const int MaxEntries = 64;

	internal const int MaxLength = 4000;

	private static string Hex(byte[] bytes)
	{
		StringBuilder stringBuilder = new StringBuilder(bytes.Length * 2);
		foreach (byte b in bytes)
		{
			stringBuilder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}

	private static byte[] Sha256(string text)
	{
		using SHA256 sHA = SHA256.Create();
		return sHA.ComputeHash(Encoding.UTF8.GetBytes(text));
	}

	private static string Mac(byte[] key, string text)
	{
		using HMACSHA256 hMACSHA = new HMACSHA256(key);
		return Hex(hMACSHA.ComputeHash(Encoding.UTF8.GetBytes(text)));
	}

	internal static byte[] MainKey(string secretHex)
	{
		return Sha256("IT.passport.main.v2|" + secretHex);
	}

	internal static byte[] WorldKey(string name, string seedName, int seed)
	{
		return Sha256("IT.passport.world.v2|" + name + "|" + seedName + "|" + seed.ToString(CultureInfo.InvariantCulture));
	}

	internal static string Tag(string name, string seedName, int seed)
	{
		return Hex(Sha256("IT.passport.tag.v2|" + name + "|" + seedName + "|" + seed.ToString(CultureInfo.InvariantCulture))).Substring(0, 12);
	}

	internal static string FullTag(string place, string? world)
	{
		if (!string.IsNullOrEmpty(world))
		{
			return place + "." + world;
		}
		return place;
	}

	internal static void SplitTag(string tag, out string place, out string world)
	{
		int num = tag.IndexOf('.');
		place = ((num < 0) ? tag : tag.Substring(0, num));
		world = ((num < 0) ? string.Empty : tag.Substring(num + 1));
	}

	private static string EntriesText(IEnumerable<PassportEntry> entries)
	{
		return string.Join(";", entries.Select((PassportEntry e) => Uri.EscapeDataString(e.Trader) + ":" + e.Points.ToString(CultureInfo.InvariantCulture) + ":" + e.Epoch.ToString(CultureInfo.InvariantCulture)));
	}

	private static string PayloadOf(string tag, long player, long issued, IEnumerable<PassportEntry> entries)
	{
		return "ITP2|" + tag + "|" + player.ToString(CultureInfo.InvariantCulture) + "|" + issued.ToString(CultureInfo.InvariantCulture) + "|" + EntriesText(entries);
	}

	internal static string Build(byte[] mainKey, byte[] worldKey, string tag, long player, long issued, IReadOnlyList<PassportEntry> entries)
	{
		string text = PayloadOf(tag, player, issued, entries);
		return text + "|" + Mac(mainKey, text) + "|" + Mac(worldKey, text);
	}

	internal static bool TryParse(string? text, out PassportData data)
	{
		data = new PassportData();
		if (string.IsNullOrEmpty(text) || text.Length > 4000)
		{
			return false;
		}
		string[] array = text.Split('|');
		if (array.Length != 7 || array[0] != "ITP2")
		{
			return false;
		}
		if (!long.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) || result == 0L)
		{
			return false;
		}
		if (!long.TryParse(array[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result2))
		{
			return false;
		}
		if (array[1].Length == 0 || array[5].Length != 64 || array[6].Length != 64)
		{
			return false;
		}
		List<PassportEntry> list = new List<PassportEntry>();
		if (array[4].Length > 0)
		{
			string[] array2 = array[4].Split(';');
			for (int i = 0; i < array2.Length; i++)
			{
				string[] array3 = array2[i].Split(':');
				if (array3.Length != 3)
				{
					return false;
				}
				if (!int.TryParse(array3[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result3) || result3 < 0)
				{
					return false;
				}
				if (!int.TryParse(array3[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result4) || result4 < 0)
				{
					return false;
				}
				string text2;
				try
				{
					text2 = Uri.UnescapeDataString(array3[0]);
				}
				catch (UriFormatException)
				{
					return false;
				}
				if (text2.Length == 0 || text2.Length > 80)
				{
					return false;
				}
				list.Add(new PassportEntry(text2, result3, result4));
				if (list.Count > 64)
				{
					return false;
				}
			}
		}
		data = new PassportData
		{
			Tag = array[1],
			PlayerId = result,
			Issued = result2,
			Entries = list,
			Payload = array[0] + "|" + array[1] + "|" + array[2] + "|" + array[3] + "|" + array[4],
			MacMain = array[5],
			MacWorld = array[6]
		};
		return true;
	}

	private static bool Equal(string a, string b)
	{
		if (a.Length != b.Length)
		{
			return false;
		}
		int num = 0;
		for (int i = 0; i < a.Length; i++)
		{
			num |= a[i] ^ b[i];
		}
		return num == 0;
	}

	internal static bool VerifyMain(PassportData data, byte[] mainKey)
	{
		return Equal(Mac(mainKey, data.Payload), data.MacMain);
	}

	internal static bool VerifyWorld(PassportData data, byte[] worldKey)
	{
		return Equal(Mac(worldKey, data.Payload), data.MacWorld);
	}
}
