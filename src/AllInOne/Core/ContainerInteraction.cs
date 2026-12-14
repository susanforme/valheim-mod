namespace AllInOne;

// Vanilla container and tombstone RPCs carry a claimed player ID. A loaded
// Player can outlive its connection, so the server always checks the peer too.
internal static class ContainerInteraction
{
	internal static bool InReach(Container box, long sender, long id)
	{
		var net = ZNet.instance;
		if (!Settings.Ready || net == null || sender == 0 || id == 0) return false;
		var player = Player.GetPlayer(id);
		var point = box.transform.position;
		float distance = (player ? player.m_maxInteractDistance + 1f : 6f) + System.Math.Max(0f, box.m_hoverOffset);
		if (player && (player.IsDead() || !player.m_nview || !player.m_nview.IsValid() ||
			player.m_nview.GetZDO().GetOwner() != sender || !WorldAccess.Within(player.transform.position, point, distance)))
			return false;
		if (net.IsServer())
			return WorldAccess.PlayerFor(sender, out var actual, out var origin) && actual == id &&
				WorldAccess.Within(origin, point, distance) && (!box.m_checkGuardStone || WorldAccess.CanChange(point, id));
		return player && (!box.m_checkGuardStone || WardAccess.Allows(point, id));
	}
}
