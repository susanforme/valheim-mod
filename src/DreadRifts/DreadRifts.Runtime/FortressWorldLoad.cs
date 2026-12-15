using HarmonyLib;

namespace DreadRifts.Runtime;

internal static class FortressWorldLoad
{
	[HarmonyPatch(typeof(ZNet), "ServerLoadWorld")]
	private static class Loaded
	{
		private static void Prefix()
		{
			loaded = null;
		}

		private static void Postfix(ZNet __instance, bool ___m_loadError)
		{
			if (!___m_loadError)
			{
				loaded = __instance;
			}
		}
	}

	private static ZNet loaded;
	internal static bool Ready
	{
		get
		{
			if ((bool)loaded)
			{
				return loaded == ZNet.instance;
			}
			return false;
		}
	}
}
