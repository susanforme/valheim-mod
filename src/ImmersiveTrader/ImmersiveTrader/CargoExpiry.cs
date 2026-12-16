using System;
using System.Globalization;
using HypnoCode;

namespace ImmersiveTrader;

internal static class CargoExpiry
{
	private const double DaySeconds = 1800.0;

	private static string? knownWorld;

	private static double knownSince;

	private static string FilePath => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-cargo-limit.txt");

	internal static double LifetimeSeconds => (double)ActivitySettings.CargoLifetime.Value * 1800.0;

	internal static bool Limited(string traderId)
	{
		if (ActivitySettings.CargoLifetime.Value > 0)
		{
			return ContractExpiry.Limited(traderId);
		}
		return false;
	}

	internal static double Start(string world, double issuedAt, double now)
	{
		return Math.Max(issuedAt, Since(world, now));
	}

	internal static void Reload()
	{
		knownWorld = null;
	}

	private static double Since(string world, double now)
	{
		if (knownWorld == world)
		{
			return knownSince;
		}
		string[] array = StateFile.ReadLines(FilePath);
		for (int i = 0; i < array.Length; i++)
		{
			string[] array2 = array[i].Split('\t');
			if (array2.Length == 2 && !(array2[0] != world) && double.TryParse(array2[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				knownWorld = world;
				return knownSince = result;
			}
		}
		if (now <= 0.0)
		{
			return now;
		}
		double num = now;
		if (WorldTag.IsTag(world))
		{
			string text = MultiplayerPlayerState.WorldId();
			array = StateFile.ReadLines(FilePath);
			for (int i = 0; i < array.Length; i++)
			{
				string[] array3 = array[i].Split('\t');
				if (array3.Length == 2 && array3[0] == text && double.TryParse(array3[1], NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && result2 <= now)
				{
					num = result2;
				}
			}
		}
		StateFile.Append(FilePath, world + "\t" + num.ToString("R", CultureInfo.InvariantCulture));
		knownWorld = world;
		return knownSince = num;
	}
}
