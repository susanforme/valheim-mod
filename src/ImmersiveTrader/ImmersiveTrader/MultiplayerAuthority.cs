using System;

namespace ImmersiveTrader;

internal static class MultiplayerAuthority
{
	internal static bool CanMutatePersistentState()
	{
		if (!(ZNet.instance == null))
		{
			return ZNet.instance.IsServer();
		}
		return true;
	}

	internal static void RequireServer(string operation)
	{
		if (!CanMutatePersistentState())
		{
			throw new InvalidOperationException("ImmersiveTrader multiplayer authority violation: client attempted " + operation + ".");
		}
	}
}
