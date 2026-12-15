using DreadRifts.Core;

namespace DreadRifts.Runtime;

internal sealed class LootStack
{
	public Inventory Inventory;
	public ItemDrop.ItemData Item;
	public ItemPayload Payload;
	public string TargetId = "";
}
