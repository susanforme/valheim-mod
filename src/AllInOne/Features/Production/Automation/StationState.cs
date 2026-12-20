namespace AllInOne;

// An absent value (including existing worlds) is enabled. Each change advances
// the revision so two players acting on the same prompt cannot undo each other.
internal static class StationState
{
	internal const float Reach = 6f;
	private static readonly int Key = SaveKeys.StationAutomation.GetStableHashCode();

	internal static bool MatchesInput(string selected, string prefab) =>
		!string.IsNullOrEmpty(prefab) && (string.IsNullOrEmpty(selected) || selected == prefab);

	internal static int Revision(ZDO record) => record.GetInt(Key);
	internal static bool Paused(ZDO record) => (Revision(record) & 1) != 0 ||
		LineSettings.Active && (!LineNetwork.Ready || LineGraph.Paused(record.m_uid));

	internal static bool CanRequest(long sender, ZDO station, int expected, bool allowBase = false) =>
		Settings.Ready && ZNet.instance && ZNet.instance.IsServer() &&
		station != null && station.IsValid() && Revision(station) == expected &&
		WorldAccess.PlayerFor(sender, out long player, out var position) &&
		WorldAccess.CanChange(station, player) &&
		(WorldAccess.Within(position, station.GetPosition(), Reach) ||
		 allowBase && LineSettings.Active && LineNetwork.Ready &&
		 BaseDetection.MembershipAt(position).Contains(station.GetPosition()));

	internal static bool Change(ZDO record, int ownerRevision, int expected, string input = null)
	{
		if (!Settings.Ready || record == null || !record.IsValid() || !record.IsOwner() ||
			record.OwnerRevision != ownerRevision || Revision(record) != expected) return false;
		// A recipe change advances the revision without toggling its low (pause) bit.
		if (input != null) record.Set(SaveKeys.StationInput, input);
		record.Set(Key, unchecked(expected + (input == null ? 1 : 2)));
		return true;
	}
}
