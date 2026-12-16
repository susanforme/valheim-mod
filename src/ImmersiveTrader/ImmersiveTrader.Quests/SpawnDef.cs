namespace ImmersiveTrader.Quests;

internal sealed class SpawnDef
{
	public string Prefab;

	public int Count;

	public int Level;

	public SpawnDef(string prefab, int count, int level)
	{
		Prefab = prefab;
		Count = count;
		Level = level;
	}
}
