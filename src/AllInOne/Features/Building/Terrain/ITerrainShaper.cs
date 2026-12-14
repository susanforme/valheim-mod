namespace AllInOne.TerrainTools;

internal interface ITerrainShaper
{
	bool Target(float worldX, float worldZ, float currentHeight, out float targetHeight);
}
