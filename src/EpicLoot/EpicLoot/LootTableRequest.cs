using Newtonsoft.Json;

namespace EpicLoot;

internal sealed class LootTableRequest
{
	public string Table;

	public int Level = 1;

	public float? Luck;

	public int Rolls = 1;

	public bool BonusRolls;

	public bool NoItems;

	public bool NoShards;

	public bool NoUnidentified;

	public bool NoMaterials;

	[JsonIgnore]
	public LootResultKind Blocked => (LootResultKind)((NoItems ? 1 : 0) | (NoShards ? 2 : 0) | (NoUnidentified ? 4 : 0) | (NoMaterials ? 8 : 0));
}
