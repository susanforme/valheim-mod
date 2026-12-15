using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using HarmonyLib;

namespace ValheimCommon;

public static class Language
{
    public static bool IsChinese(string language) => language is "Chinese" or "Chinese_Trad";
    public static bool Chinese => IsChinese(Localization.instance?.GetSelectedLanguage());

    [HarmonyPatch(typeof(Localization), "SetLanguage")]
    internal static class LanguageChanged
    {
        private static void Postfix() => ConfigLabels.Apply(Localization.instance?.GetSelectedLanguage());
    }
}

// Resolve stable network tokens using the receiving player's language.
public sealed class TokenCatalog
{
    private readonly Dictionary<string, string> english;
    private readonly Dictionary<string, string> chinese;
    private readonly string marker;
    private readonly Regex tokens;

    public TokenCatalog(Assembly owner, string prefix)
    {
        marker = "⟦" + prefix;
        tokens = new Regex("⟦(" + Regex.Escape(prefix) + "[a-z0-9_]+)⟧", RegexOptions.CultureInvariant);
        english = EmbeddedFiles.ReadWords(owner, "translations.English.yml");
        chinese = EmbeddedFiles.ReadWords(owner, "translations.Chinese.yml");
    }

    public bool Contains(string text) => text != null && text.IndexOf(marker, StringComparison.Ordinal) >= 0;

    public string Resolve(string text, bool useChinese)
    {
        if (!Contains(text)) return text ?? "";
        return tokens.Replace(text, match =>
        {
            string key = match.Groups[1].Value;
            if (useChinese && chinese.TryGetValue(key, out var translation)) return translation;
            return english.TryGetValue(key, out var fallback) ? fallback : match.Value;
        });
    }
}
