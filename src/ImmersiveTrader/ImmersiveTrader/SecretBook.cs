using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace ImmersiveTrader;

internal sealed class SecretBook
{
	internal readonly Dictionary<string, long> Secrets = new Dictionary<string, long>(StringComparer.Ordinal);

	internal long RecoveryUntil;

	internal bool Any => Secrets.Count > 0;

	internal static SecretBook Parse(IEnumerable<string> lines)
	{
		SecretBook secretBook = new SecretBook();
		foreach (string line in lines)
		{
			if (!string.IsNullOrEmpty(line))
			{
				string[] array = line.Split('\t');
				long result2;
				if (array.Length == 3 && array[0] == "s" && IsHex(array[1]) && long.TryParse(array[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
				{
					secretBook.AddSecret(array[1], result);
				}
				else if (array.Length == 2 && array[0] == "r" && long.TryParse(array[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out result2))
				{
					secretBook.RecoveryUntil = Math.Max(secretBook.RecoveryUntil, result2);
				}
			}
		}
		return secretBook;
	}

	private static bool IsHex(string text)
	{
		if (text.Length == 64)
		{
			return text.All((char c) => (c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'));
		}
		return false;
	}

	internal void AddSecret(string hex, long created)
	{
		if (!Secrets.TryGetValue(hex, out var value) || created < value)
		{
			Secrets[hex] = created;
		}
	}

	internal bool Merge(SecretBook other)
	{
		bool result = false;
		foreach (KeyValuePair<string, long> secret in other.Secrets)
		{
			int count = Secrets.Count;
			long num = (Secrets.TryGetValue(secret.Key, out var value) ? value : long.MaxValue);
			AddSecret(secret.Key, secret.Value);
			if (Secrets.Count != count || Secrets[secret.Key] != num)
			{
				result = true;
			}
		}
		if (other.RecoveryUntil > RecoveryUntil)
		{
			RecoveryUntil = other.RecoveryUntil;
			result = true;
		}
		return result;
	}

	internal string Newest()
	{
		return Secrets.OrderByDescending((KeyValuePair<string, long> p) => p.Value).ThenBy((KeyValuePair<string, long> p) => p.Key, StringComparer.Ordinal).First()
			.Key;
	}

	internal List<string> ToLines()
	{
		List<string> list = (from p in Secrets.OrderBy((KeyValuePair<string, long> p) => p.Value).ThenBy((KeyValuePair<string, long> p) => p.Key, StringComparer.Ordinal)
			select "s\t" + p.Key + "\t" + p.Value.ToString(CultureInfo.InvariantCulture)).ToList();
		if (RecoveryUntil > 0)
		{
			list.Add("r\t" + RecoveryUntil.ToString(CultureInfo.InvariantCulture));
		}
		return list;
	}

	internal static string NewSecretHex()
	{
		byte[] array = new byte[32];
		using (RandomNumberGenerator randomNumberGenerator = RandomNumberGenerator.Create())
		{
			randomNumberGenerator.GetBytes(array);
		}
		StringBuilder stringBuilder = new StringBuilder(64);
		byte[] array2 = array;
		foreach (byte b in array2)
		{
			stringBuilder.Append(b.ToString("x2", CultureInfo.InvariantCulture));
		}
		return stringBuilder.ToString();
	}
}
