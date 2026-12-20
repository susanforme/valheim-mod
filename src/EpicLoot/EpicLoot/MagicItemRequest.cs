using System.Collections.Generic;

namespace EpicLoot;

internal sealed class MagicItemRequest
{
	public string Prefab;

	public bool Runestone;

	public int Rarity;

	public List<RequestedEffect> Effects;

	public string LegendaryID;

	public string SetID;

	public string DisplayName;

	public int? SocketCount;
}
