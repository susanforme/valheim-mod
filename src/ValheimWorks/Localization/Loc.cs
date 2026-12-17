using System.Collections.Generic;
using BepInEx.Configuration;
using HarmonyLib;
using ValheimCommon;

namespace ValheimWorks;

[HarmonyPatch(typeof(Localization), "SetupLanguage")]
internal static class Loc
{
    private const string Prefix = "token.";
    private static readonly Dictionary<string, string> En = Read("en"), Zh = Read("zh");
    private static Dictionary<string, string> active = En;
    private static readonly List<ConfigurationManagerAttributes> labels = new();
    internal static int Revision { get; private set; }

    private static Dictionary<string, string> Read(string code) =>
        EmbeddedFiles.ReadWords(typeof(Plugin).Assembly, $"ValheimWorks.Localization.{code}.json");

    internal static string T(string key) => active.TryGetValue(key, out var text) ? text : En[key];
    internal static string T(string key, params object[] args) => string.Format(T(key), args);

    internal static void Register()
    {
        if (!Jotunn.Managers.GUIManager.IsHeadless()) Apply(UnityEngine.PlayerPrefs.GetString("language", "English"));
        var words = Jotunn.Managers.LocalizationManager.Instance.GetLocalization();
        var chinese = Tokens(Zh);
        words.AddTranslation("English", Tokens(En));
        words.AddTranslation("Chinese", chinese);
        words.AddTranslation("Chinese_Trad", chinese);
    }

    private static Dictionary<string, string> Tokens(Dictionary<string, string> catalog)
    {
        var result = new Dictionary<string, string>();
        foreach (var pair in catalog)
            if (pair.Key.StartsWith(Prefix, System.StringComparison.Ordinal))
                result.Add(pair.Key.Substring(Prefix.Length), pair.Value);
        return result;
    }

    [HarmonyPostfix, HarmonyPriority(Priority.Last)]
    private static void ValheimWorks_LanguageChanged(Localization __instance, Localization ___m_instance, string __0)
    {
        if (__instance == ___m_instance) Apply(__0);
    }

    private static void Apply(string language)
    {
        active = Language.IsChinese(language) ? Zh : En;
        Revision++;
        foreach (var label in labels) label.Refresh();
    }

    internal static ConfigDescription Describe(string group, string key, string help, AcceptableValueBase range = null)
    {
        var label = new ConfigurationManagerAttributes(group, key, help);
        labels.Add(label);
        label.Refresh();
        return new ConfigDescription(T(help), range, label);
    }

    // F1 reads these fields by name. ServerSync supplies the separate ReadOnly tag.
    private sealed class ConfigurationManagerAttributes(string group, string key, string help)
    {
        public string Category, DispName, Description;
        public void Refresh()
        {
            Category = T(group);
            DispName = T(key);
            Description = T(help);
        }
    }
}
