namespace AllInOne.TerrainTools;

internal static class TerrainPath
{
	internal const float PaintFeather = 1f;

	internal static float Falloff(float distance, float reach)
	{
		if (distance <= 0f)
		{
			return 1f;
		}
		if (distance >= reach)
		{
			return 0f;
		}
		float num = 1f - distance / reach;
		return num * num * (3f - 2f * num);
	}
}
