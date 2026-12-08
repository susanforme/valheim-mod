using System.Collections.Generic;
using HarmonyLib;
using TMPro;

namespace ValheimCN;

[HarmonyPatch(typeof(FejdStartup), "UpdateCharacterList")]
internal static class CharacterStatsPatch
{
    private const string MyLittleUi = "shudnal.MyLittleUI";
    private static readonly char[] Separators = { ':', '：' };

    [HarmonyPostfix]
    [HarmonyAfter(MyLittleUi)]
    private static void TranslateMainMenuStats(TMP_Text ___m_csSourceInfo)
    {
        if (___m_csSourceInfo == null || !LocEngine.ShouldTranslate() ||
            LocEngine.Get(MyLittleUi) is not { Active: true } dictionary)
            return;

        string original = ___m_csSourceInfo.text;
        string translated = TranslateRows(original, dictionary.DeclaredTokens);
        if (translated != original)
            ___m_csSourceInfo.text = translated;
    }

    internal static string TranslateRows(string text, IReadOnlyDictionary<string, string> labels)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        string[] rows = text.Split('\n');
        bool changed = false;
        for (int i = 0; i < rows.Length; i++)
        {
            string row = rows[i];
            int separator = row.IndexOfAny(Separators);
            if (separator <= 0 || !float.TryParse(row.Substring(separator + 1), out _))
                continue;

            string label = row.Substring(0, separator).TrimEnd();
            if (!labels.TryGetValue("mlui_stat_" + label.Replace(' ', '_'), out string translation))
                continue;

            rows[i] = translation + row.Substring(label.Length);
            changed = true;
        }
        return changed ? string.Join("\n", rows) : text;
    }
}
