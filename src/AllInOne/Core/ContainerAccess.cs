namespace AllInOne;

// For authoritative checks where the server may not have a live Container.
// Live objects must also pass CheckAccess. Ward, range, occupancy and ownership
// are checked separately for the requested operation.
internal static class ContainerAccess
{
	internal static bool AllowsLive(Container box, long player, bool serverAI = false) =>
		box != null && box.m_nview != null && box.m_nview.IsValid() &&
		Allows(box, box.m_nview.GetZDO(), player, serverAI) && box.CheckAccess(player);

	internal static bool Allows(Container prefab, ZDO record, long player, bool serverAI = false)
	{
		if (prefab == null || record == null || !record.IsValid()) return false;
		if (player == 0) return serverAI && prefab.m_privacy == Container.PrivacySetting.Public;
		return prefab.m_privacy == Container.PrivacySetting.Public ||
			prefab.m_privacy == Container.PrivacySetting.Private && record.GetLong(ZDOVars.s_creator) == player;
	}
}
