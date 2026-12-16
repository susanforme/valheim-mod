using System;

namespace HypnoCode.Sea;

internal sealed class HullProfile
{
	internal string Prefab;

	internal float Cruise;

	internal float Turn;

	internal float Ring;

	internal float OrbitHelm;

	internal static readonly HullProfile Karve = new HullProfile
	{
		Prefab = "Karve",
		Cruise = 6.3f,
		Turn = 24f,
		Ring = 22f,
		OrbitHelm = 1f
	};

	internal static readonly HullProfile Longship = new HullProfile
	{
		Prefab = "VikingShip",
		Cruise = 7.8f,
		Turn = 18f,
		Ring = 22f,
		OrbitHelm = 1.15f
	};

	internal static readonly HullProfile Drakkar = new HullProfile
	{
		Prefab = "VikingShip_Ashlands",
		Cruise = 7.1f,
		Turn = 14f,
		Ring = 22f,
		OrbitHelm = 1.3f
	};

	internal static HullProfile Named(string name)
	{
		if (string.Equals(name, Drakkar.Prefab, StringComparison.OrdinalIgnoreCase) || string.Equals(name, "drakkar", StringComparison.OrdinalIgnoreCase))
		{
			return Drakkar;
		}
		return Like(name);
	}

	internal static HullProfile ForTier(int tier, Ship prey)
	{
		return ForTier(tier, (prey != null) ? Utils.GetPrefabName(prey.gameObject) : null);
	}

	internal static HullProfile ForTier(int tier, string prey)
	{
		return SeaTiers.Of(tier).Hull switch
		{
			"drakkar" => Drakkar,
			"karve" => Karve,
			"longship" => Longship,
			_ => Like(prey),
		};
	}

	internal static HullProfile Like(string prey)
	{
		if (prey == null)
		{
			return Karve;
		}
		string text = prey.ToLowerInvariant();
		if (!text.Contains("vikingship") && !text.Contains("longship") && !text.Contains("ashlands") && !text.Contains("big"))
		{
			return Karve;
		}
		return Longship;
	}
}
