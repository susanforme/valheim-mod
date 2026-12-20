namespace EpicLoot.QuickConfig;

internal abstract class ConfigSlot
{
	internal string Key;

	internal abstract object ReadLive();

	internal abstract object DefaultFor(object current, ShippedDefaults shipped);
}
