namespace AllInOne.Equipment;

internal static class RunPolicy
{
	internal static bool Keep(bool ready, bool reload, bool equip, bool handItem, bool allowEquip, bool allowReload, bool allowSwitch) =>
		ready && (reload ? allowReload : equip && (allowEquip || handItem && allowSwitch));
}
