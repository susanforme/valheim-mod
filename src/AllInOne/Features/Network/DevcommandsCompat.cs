using System;
using System.Linq;
using HarmonyLib;

namespace AllInOne.Networking;

// Server Devcommands wraps SendZDOs for ghost visibility. Its temporary position
// and public flag changes do not cover our separate map snapshots.
internal static class DevcommandsCompat
{
	internal const string Owner = "server_devcommands";
	private static Func<bool> invisible;
	private static int ghostKey;

	internal static void Reset()
	{
		invisible = null;
		ghostKey = 0;
	}

	internal static bool BindSendHooks(Patches patches)
	{
		Reset();
		var before = patches.Prefixes.Where(p => p.owner == Owner).ToArray();
		var after = patches.Postfixes.Where(p => p.owner == Owner).ToArray();
		if (before.Length != 1 || after.Length != 1) return false;
		var prefix = before[0].PatchMethod;
		var postfix = after[0].PatchMethod;
		var type = prefix?.DeclaringType;
		if (type?.FullName != "ServerDevcommands.GhostFeatures" || postfix?.DeclaringType != type ||
			prefix.Name != "SendZDOsPrefix" || postfix.Name != "SendZDOsPostfix" ||
			prefix.ReturnType != typeof(void) || postfix.ReturnType != typeof(void) ||
			prefix.GetParameters().Length != 0 || postfix.GetParameters().Length != 0) return false;

		var getter = type.Assembly.GetType("ServerDevcommands.Settings")?.GetProperty("GhostInvisibility")?.GetMethod;
		if (getter == null || !getter.IsStatic || getter.ReturnType != typeof(bool) ||
			type.GetField("HashGhost")?.GetValue(null) is not int key) return false;
		invisible = (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getter, false);
		ghostKey = key;
		// An additional patch by the same owner still warrants a warning.
		return invisible != null && !patches.Transpilers.Any(p => p.owner == Owner) &&
			!patches.Finalizers.Any(p => p.owner == Owner) && !patches.ILManipulators.Any(p => p.owner == Owner);
	}

	internal static bool HideHost => invisible?.Invoke() == true && Player.m_localPlayer && Player.m_localPlayer.InGhostMode();
	internal static bool HidePeer(ZDO data) => invisible?.Invoke() == true && data.GetBool(ghostKey);
}
