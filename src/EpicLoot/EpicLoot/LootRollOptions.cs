namespace EpicLoot;

internal sealed class LootRollOptions
{
	public float? Luck;

	public int Rolls = 1;

	public bool BonusRolls;

	public LootResultKind Blocked;

	public bool Allows(LootResultKind kind)
	{
		return (Blocked & kind) == 0;
	}
}
