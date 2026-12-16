namespace ImmersiveTrader.Roots;

internal sealed class FoodDefinition
{
	internal readonly string Id;

	internal readonly string Name;

	internal readonly string Source;

	internal readonly string Prefab;

	internal readonly string Effect;

	internal readonly string Attribute;

	internal readonly int Tier;

	internal readonly FoodDefinition Base;

	internal float BaseDuration;

	internal string BaseName;

	internal bool Smoked => Base.Name.StartsWith("Smoked");

	internal FoodDefinition(string id, string name, string source, string prefab, string effect, string attribute)
	{
		Id = id;
		Name = name;
		Source = source;
		Prefab = prefab;
		Effect = effect;
		Attribute = attribute;
		Tier = 1;
		Base = this;
	}

	private FoodDefinition(FoodDefinition b, int tier)
	{
		Id = b.Id;
		Name = b.Name + " [" + FoodRules.TierLabel(tier) + "]";
		Source = b.Source;
		Prefab = b.Prefab + "_T" + tier;
		Effect = b.Effect;
		Attribute = b.Attribute;
		Tier = tier;
		Base = b;
	}

	internal FoodDefinition WithTier(int tier)
	{
		if (tier > 1)
		{
			return new FoodDefinition(Base, tier);
		}
		return Base;
	}
}
