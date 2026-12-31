namespace AllInOne;

// Vanilla container and tombstone RPCs carry a claimed player ID. A loaded
// Player can outlive its connection, so the server always checks the peer too.
internal static class ContainerInteraction
{
	internal static bool InReach(Container box, long sender, long id) => Denial(box, sender, id) == null;

	// Return a localization token so the requesting client resolves its own language.
	internal static string Denial(Container box, long sender, long id)
	{
		const string unavailable = "$aio_chest_player_unavailable";
		const string tooFar = "$aio_chest_out_of_range";
		var net = ZNet.instance;
		if (!Settings.Ready) return "$aio_chest_rules_pending";
		if (net == null || sender == 0 || id == 0) return unavailable;
		// GetPlayer searches every live instance and can find an old character
		// first during a respawn. Resolve the local sender from the active avatar.
		bool local = sender == ZNet.GetUID();
		var player = local ? Player.m_localPlayer : Player.GetPlayer(id);
		var point = box.transform.position;
		float distance = (player ? player.m_maxInteractDistance + 1f : 6f) + System.Math.Max(0f, box.m_hoverOffset);
		if (local)
		{
			if (!player || !player.m_nview || !player.m_nview.IsValid() || !player.m_nview.IsOwner() ||
				!WorldAccess.PlayerFor(sender, out var actual, out var origin) || actual != id) return unavailable;
			if (!WorldAccess.Within(origin, point, distance)) return tooFar;
		}
		else if (player && player.m_nview && player.m_nview.IsValid() && player.m_nview.GetZDO().GetOwner() == sender)
		{
			if (player.IsDead()) return unavailable;
			if (!WorldAccess.Within(player.transform.position, point, distance)) return tooFar;
		}
		else if (!net.IsServer())
		{
			// A client can own the chest before it has instantiated the host.
			if (!WorldAccess.HostCharacter(sender, id, out var origin)) return unavailable;
			if (!WorldAccess.Within(origin, point, 6f + System.Math.Max(0f, box.m_hoverOffset))) return tooFar;
		}
		else if (player) return unavailable;
		if (!local && net.IsServer())
		{
			if (!WorldAccess.PlayerFor(sender, out var actual, out var origin) || actual != id) return unavailable;
			if (!WorldAccess.Within(origin, point, distance)) return tooFar;
		}
		if (box.m_checkGuardStone && !(net.IsServer() ? WorldAccess.CanChange(point, id) : WardAccess.Allows(point, id)))
			return "$piece_noaccess";
		return null;
	}
}
