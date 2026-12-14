public class Container
{
	public bool Allowed, Proxy;
	public Inventory Inventory = new();
	public Inventory GetInventory() => Inventory;
}
namespace AllInOne.InventoryFeatures.Storage
{
	internal static class Containers
	{
		internal static bool IsBackpackProxy(this Container box) => box.Proxy;
	}
}
namespace AllInOne.Storage
{
	internal static class StorageTransfers
	{
		internal static bool CanAccess(Container box, Player player) => box.Allowed;
	}
}
namespace AllInOne
{
	internal static class SlotLock
	{
		internal static bool IsLocked(Inventory inventory, ItemDrop.ItemData item) => item.Locked;
	}
}
