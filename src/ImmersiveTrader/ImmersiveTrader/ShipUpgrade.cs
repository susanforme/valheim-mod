namespace ImmersiveTrader;

internal sealed record ShipUpgrade(ShipPart Part, string Variant, int Level, string Biome = "")
{
	internal string Id => ((Part == ShipPart.Lantern && Variant == "lantern") ? (Part.ToString() + "_" + Level) : (Part.ToString() + "_" + Variant + "_" + Level + ((Biome.Length > 0) ? ("_" + Biome) : ""))).ToLowerInvariant();

	internal string Prefab => "IT_Ship_" + Id;
}
