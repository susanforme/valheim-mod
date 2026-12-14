using BepInEx.Configuration;

namespace AllInOne;

internal enum ReserveMode
{
	[LocalizedDescription("resources.inherit")] Inherit,
	[LocalizedDescription("resources.keep")] On,
	[LocalizedDescription("resources.useAll")] Off
}

internal static class ResourceRules
{
	private static ConfigEntry<float> range;
	private static ConfigEntry<bool> leaveOne;

	internal static void Bind()
	{
		range = Settings.Bind("Resources", "RangeMeters", 25f, Loc.T("resources.range"),
			Loc.T("resources.range.help"), new AcceptableValueRange<float>(1f, 200f));
		leaveOne = Settings.Bind("Resources", "LeaveOne", false, Loc.T("resources.reserve"),
			Loc.T("resources.reserve.help"));
	}

	internal static float CraftRange => ResourcePolicy.Range(AllInOnePlugin.CraftRange.Value, range.Value);
	internal static float ProductionRange(float configured) => ResourcePolicy.Range(configured, range.Value);
	internal static bool CraftLeaveOne => LeaveOne(CraftFromContainers.leaveOne.Value);
	internal static bool LeaveOne(ReserveMode mode) =>
		ResourcePolicy.Reserve(mode == ReserveMode.Inherit ? null : mode != ReserveMode.Off, leaveOne.Value);
}
