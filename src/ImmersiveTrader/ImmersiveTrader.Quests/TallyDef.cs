namespace ImmersiveTrader.Quests;

internal sealed class TallyDef
{
	public string Creature;

	private string label;
	public string Label { get => Tr.T(label); set => label = value; }

	public int Count;

	public bool Parry;

	public TallyDef(string creature, int count, string label, bool parry = false)
	{
		Creature = creature;
		Count = count;
		Label = label;
		Parry = parry;
	}
}
