using BepInEx.Logging;
using HarmonyLib;

namespace AllInOne.SkillFeatures;

internal static class SkillServices
{
	internal static BepInEx.BaseUnityPlugin Instance;

	internal static ManualLogSource Log;

	internal static Harmony HarmonyInstance;

	internal static ExtraSkillsConfig Settings;

	internal static ModResourceLoader ModResourceLoader;

	internal static UnityEngine.AssetBundle EmbeddedResourceBundle;

	internal static bool Started;
}
