namespace AllInOne;

internal static partial class AutoEat
{
	// The first matching stack may be protected. Never fall back to a
	// protected stack when the last unprotected one has been consumed.
	internal static ItemDrop.ItemData SelectFood(Inventory inventory, string name)
	{
		foreach (var item in inventory.GetAllItems())
			if (item?.m_shared?.m_name == name && !Storage.KeptItems.Protects(inventory, item) && !SlotLock.IsLocked(inventory, item)) return item;
		return null;
	}
}
