using System;
using System.Linq;
using HypnoCode;

namespace ImmersiveTrader;

internal static class WorldStore
{
	internal static ZNet? LoadedFor;
	internal static bool Ready() => ZNet.instance != null && ZNet.instance.IsServer() &&
		LoadedFor == ZNet.instance && !ZNet.m_loadError && ZDOMan.instance != null && ZoneSystem.instance != null;

	// Use the same w-<uid> tag as the original server. Persist the reputation
	// policy with the world IDs, without creating hidden ZDOs containing file copies.
	private static string PolicyKey => "policy\t" + MultiplayerPlayerState.RawWorldIdOrThrow() + "\t";
	private static string Worlds => StateFile.PathOf("ImmersiveTrader", "ImmersiveTrader-reputation-worlds.txt");

	internal static string? ReadReputationKind()
	{
		string key = PolicyKey;
		return StateFile.ReadLines(Worlds).LastOrDefault(line => line.StartsWith(key, StringComparison.Ordinal))?.Substring(key.Length);
	}

	internal static void WriteReputationKind(string kind)
	{
		if (Ready()) StateFile.Append(Worlds, PolicyKey + kind);
	}

	internal static void ReloadModules()
	{
		MultiplayerPlayerState.ForgetWorldIds();
		WorldTag.Forget();
		PassportService.Forget();
		TraderReputation.Reload();
		ItemPurchaseCooldown.Reload();
		DungeonCooldownMirror.Reload();
		MultiplayerProgressionLedger.Reload();
		TraderTrustReward.Reload();
		MultiplayerIssuedLedger.Reload();
		CargoExpiry.Reload();
		HildirBossLedger.Reload();
		LegendaryMietegSchedule.Reset();
	}
}
