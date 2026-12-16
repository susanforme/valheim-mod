namespace HypnoCode.Sea;

internal sealed class TerrainSite
{
	internal int Index;

	internal string Kind;

	internal float X;

	internal float Z;

	internal float Cos;

	internal float Sin;

	internal float Reach;

	internal float WaterY;

	internal Land Land;

	internal Heightmap.Biome Biome = Heightmap.Biome.Meadows;

	internal BiomeSector Sector;
}
