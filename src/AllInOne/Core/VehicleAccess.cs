namespace AllInOne;

// Server-side exclusion between operations that can change the same vehicle's
// ownership or cargo. Check before granting a new lease, never against itself.
internal static class VehicleAccess
{
	internal static bool Busy(ZDOID id) => Vehicles.VehicleAuthority.IsReserved(id) ||
		LongshipUpgrades.ShipAuthority.IsReserved(id) || Sailing.SailingAuthority.IsAnchorPending(id);

	internal static bool CanStart(ZDO record) =>
		record != null && record.IsValid() && !Busy(record.m_uid) &&
		!Logistics.LogisticsModule.Reserved(record) && !MultiUser.ChestAuthority.InFlight(record.m_uid) &&
		record.GetInt(ZDOVars.s_inUse) == 0 && string.IsNullOrEmpty(record.GetString(SaveKeys.ChestReceipts));
}
