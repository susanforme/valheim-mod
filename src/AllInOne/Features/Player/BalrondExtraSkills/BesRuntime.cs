using BepInEx.Logging;
using HarmonyLib;
using ServerSync;

namespace BalrondExtraSkills;

internal static class BesRuntime
{
	internal static BepInEx.BaseUnityPlugin Instance;

	internal static ManualLogSource Log;

	internal static Harmony HarmonyInstance;

	internal static ConfigSync ConfigSyncInstance;

	internal static ExtraSkillsConfig Settings;

	internal static ModResourceLoader ModResourceLoader;

	internal static bool Started;
}
