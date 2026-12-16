using System;

namespace ImmersiveTrader.Chains;

internal sealed class ChainDef
{
	internal string Id = "";

	internal string Biome = "";

	internal int Tier;

	internal Func<string> Trophy;

	internal Func<string> Boss;

	internal string Core => "IT_" + Biome + "Core";
}
