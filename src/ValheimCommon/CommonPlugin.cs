using System.Runtime.CompilerServices;
using BepInEx;
using HarmonyLib;

[assembly: InternalsVisibleTo("Hunter_Legacy")]
[assembly: InternalsVisibleTo("Warrior_Glory")]
[assembly: InternalsVisibleTo("Magic_Supremacy")]

namespace ValheimCommon;

[BepInPlugin(Guid, "ValheimCommon", Version)]
public sealed class CommonPlugin : BaseUnityPlugin
{
    public const string Guid = "Anonymous.ValheimCommon";
    public const string Version = "1.0.6";
    internal static CommonPlugin Instance { get; private set; }

    private void Awake()
    {
        Instance = this;
        var harmony = new Harmony(Guid);
        harmony.PatchAll(typeof(Language.LanguageChanged));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Localization), "SetupLanguage"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(LocalizationCache), "LocalizationPostfix")));
        harmony.Patch(AccessTools.DeclaredMethod(typeof(Localization), "LoadCSV"), null, new HarmonyMethod(AccessTools.DeclaredMethod(typeof(LocalizeKey), "AddLocalizedKeys")));
        harmony.PatchAll(typeof(ContentRules));
        harmony.PatchAll(typeof(StatusEffects));
        harmony.PatchAll(typeof(PieceManager.RegisterClientRPCPatch));
    }
}
