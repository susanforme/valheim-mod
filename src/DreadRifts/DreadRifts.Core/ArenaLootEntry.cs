using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class ArenaLootEntry
{
	public string Id = "";
	public string Encounter = "";
	public Position Origin = new Position();
	public ItemPayload Item = new ItemPayload();
	public bool Stored;
}
