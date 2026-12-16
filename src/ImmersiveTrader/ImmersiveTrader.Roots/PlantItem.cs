namespace ImmersiveTrader.Roots;

internal sealed class PlantItem
{
	internal readonly string Id;

	internal readonly string Name;

	internal readonly int Model;

	internal readonly bool Seed;

	internal string Prefab => "IT_" + Id;

	internal PlantItem(string id, string name, int model, bool seed)
	{
		Id = id;
		Name = name;
		Model = model;
		Seed = seed;
	}
}
