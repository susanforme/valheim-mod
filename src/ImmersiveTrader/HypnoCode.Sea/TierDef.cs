namespace HypnoCode.Sea;

internal sealed class TierDef
{
	internal int Tier;

	internal string Key;

	internal string Biome;

	internal string Gear;

	internal string[] Fish;

	internal float Hp = 1f;

	internal float Dmg = 1f;

	internal float Coin = 1f;

	internal int CoinMin;

	internal int CoinMax;

	internal bool HasKit;

	internal string[] Wave = new string[1] { "Serpent" };

	internal int ShipsMax = 2;

	internal string[] Spoils = new string[0];

	internal string Hull = "like";

	internal float Speed = 1f;

	internal float Ram = 1f;

	internal float Storm = 1f;
}
