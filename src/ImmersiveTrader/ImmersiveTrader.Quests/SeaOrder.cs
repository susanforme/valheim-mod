using System.Globalization;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class SeaOrder
{
	internal string TraderId;

	internal SeaJob Job;

	internal int Step;

	internal Vector3 Target;

	internal double Taken;

	internal bool Storm;

	internal bool Discharges;

	internal bool Fog;

	internal bool Drowned;

	internal bool Fader;

	internal bool Barrel;

	internal int[] Ships = new int[0];

	internal int Opening;

	internal int Last
	{
		get
		{
			if (Job != SeaJob.Pirates)
			{
				return 2;
			}
			return 3;
		}
	}

	internal string Key(Player player)
	{
		string[] array = new string[8]
		{
			"it:",
			player.GetPlayerID().ToString(CultureInfo.InvariantCulture),
			":",
			TraderId,
			":",
			null,
			null,
			null
		};
		int job = (int)Job;
		array[5] = job.ToString();
		array[6] = ":";
		array[7] = ((long)Taken).ToString(CultureInfo.InvariantCulture);
		return string.Concat(array);
	}
}
