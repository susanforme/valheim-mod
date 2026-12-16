namespace AllInOne.Terrain.Caves.Digging;

internal readonly struct DigProfile(float radius, CaveSettings.DigShape shape, CaveSettings.DigStyle mode)
{
	public readonly float Radius = radius;

	public readonly CaveSettings.DigShape Shape = shape;

	public readonly CaveSettings.DigStyle Mode = mode;

	public static DigProfile FromConfig => new DigProfile(CaveSettings.CarveRadius.Value, CaveSettings.CarveShape.Value, CaveSettings.DigMode.Value);
}
