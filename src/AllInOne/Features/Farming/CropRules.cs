namespace AllInOne;

internal static class CropRules
{
	internal static bool AnyBiome => Settings.Ready && AllInOnePlugin.CropsAnyBiome.Value;
	internal static Heightmap.Biome Biome(Heightmap.Biome original) => AnyBiome ? Heightmap.Biome.All : original;
}
