using HypnoCode.Dungeons;

namespace HypnoCode.Sea;

internal static class SeaNames
{
	internal const string LogName = "sea";

	internal static string Island => "itdung_sea_island";

	internal static string Pirate => "itdung_sea_pirate";

	internal static string Fire => Host.Id("TD_SeaFire");

	internal static string Brazier => Host.Id("TD_SeaBrazier");

	internal static string RiteBrazier => Host.Id("TD_SeaRiteBrazier");

	internal static string Torch => Host.Id("TD_SeaTorch");

	internal static string TorchGreen => Host.Id("TD_SeaTorchGreen");

	internal static string Reward => Host.Id("TD_SeaReward");

	internal static string Door => Host.Id("TD_SeaDoor");

	internal static string Gate => Host.Id("TD_SeaGate");

	internal static string Barrel => Host.Id("TD_SeaBarrel");

	internal static string Raider(int tier)
	{
		return Host.Id("TD_SeaRaider" + tier);
	}

	internal static string Archer(int tier)
	{
		return Host.Id("TD_SeaArcher" + tier);
	}

	internal static string Corsair(int tier, CorsairRole role)
	{
		return Corsair(tier, role, "");
	}

	internal static string Corsair(int tier, CorsairRole role, string variant)
	{
		return Host.Id("TD_Sea" + role.ToString() + tier + (string.IsNullOrEmpty(variant) ? "" : ("_" + variant)));
	}

	internal static string Captain(int tier)
	{
		return Host.Id("TD_SeaCaptain" + tier);
	}

	internal static string Key(string name)
	{
		return "itdung_sea_" + name;
	}
}
