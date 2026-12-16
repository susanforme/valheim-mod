namespace ImmersiveTrader.Quests;

internal sealed class RewardDef
{
	public string Prefab;

	public int Amount;

	public bool Keep;

	public RewardDef(string prefab, int amount, bool keep = false)
	{
		Prefab = prefab;
		Amount = amount;
		Keep = keep;
	}
}
