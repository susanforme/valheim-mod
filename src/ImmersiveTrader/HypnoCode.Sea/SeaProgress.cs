using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaProgress
{
	internal static int? Sim;

	internal static bool Open
	{
		get
		{
			if (!Sim.HasValue)
			{
				return Has("defeated_eikthyr");
			}
			return Sim.Value >= 1;
		}
	}

	private static int NeedOf(string key)
	{
		TierDef[] rows = SeaTiers.Rows;
		foreach (TierDef tierDef in rows)
		{
			if (tierDef.Key == key)
			{
				return tierDef.Tier;
			}
		}
		return -1;
	}

	internal static bool Has(string key)
	{
		int num = NeedOf(key);
		if (Sim.HasValue && num > 0)
		{
			return Sim.Value >= num;
		}
		ZoneSystem instance = ZoneSystem.instance;
		if (instance != null)
		{
			return instance.GetGlobalKey(key);
		}
		return false;
	}

	internal static int Tier()
	{
		if (Sim.HasValue)
		{
			return Mathf.Clamp(Sim.Value, 1, 7);
		}
		for (int num = 7; num >= 2; num--)
		{
			if (Has(SeaTiers.Of(num).Key))
			{
				return num;
			}
		}
		return 1;
	}

	internal static int Roll()
	{
		int num = Tier();
		if (num <= 1 || Random.value < 0.5f)
		{
			return num;
		}
		return Random.Range(1, num);
	}

	internal static string Describe()
	{
		TierDef tierDef = SeaTiers.Of(Tier());
		string text = (Open ? "open" : "SHUT") + ", tier " + Tier() + " (" + tierDef.Biome + ": " + tierDef.Gear + ")";
		if (!Sim.HasValue)
		{
			return "real bosses, " + text;
		}
		return "SIMULATED " + text + " (lab tier auto = the real bosses)";
	}
}
