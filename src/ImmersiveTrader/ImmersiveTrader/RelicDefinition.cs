namespace ImmersiveTrader;

internal sealed record RelicDefinition(string Id, string Name, RelicKind Kind)
{
	internal string Prefab => "IT_" + Id;

	internal string Asset => "relic_" + Id;
}
