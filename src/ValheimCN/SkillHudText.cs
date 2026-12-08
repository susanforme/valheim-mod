using System;

namespace ValheimCN;

internal static class SkillHudText
{
    private const string SkillToken = "$skill_";
    private const string StandardLevelUp = "$msg_skillup ";
    private const string FortifiedLevelUp = "Fortified skill improved ";
    private const string ManualLevelUp = "Skill increased ";

    internal static string Translate(string text, Func<string, string> localize)
    {
        string prefix;
        string translatedPrefix;
        if (text.StartsWith(StandardLevelUp, StringComparison.Ordinal))
            prefix = translatedPrefix = StandardLevelUp;
        else if (text.StartsWith(FortifiedLevelUp, StringComparison.Ordinal))
        {
            prefix = FortifiedLevelUp;
            translatedPrefix = "强化技能提升 ";
        }
        else if (text.StartsWith(ManualLevelUp, StringComparison.Ordinal))
        {
            prefix = ManualLevelUp;
            translatedPrefix = "技能提升 ";
        }
        else
            return text;

        int separator = text.IndexOf(':', prefix.Length);
        if (separator <= prefix.Length || !int.TryParse(text.Substring(separator + 1), out _))
            return text;

        string rawName = text.Substring(prefix.Length, separator - prefix.Length);
        string token = rawName.StartsWith(SkillToken, StringComparison.Ordinal)
            ? rawName
            : rawName.StartsWith("[skill_", StringComparison.Ordinal) && rawName.EndsWith("]", StringComparison.Ordinal)
                ? "$" + rawName.Substring(1, rawName.Length - 2)
                : SkillToken + rawName.Replace(" ", "").ToLowerInvariant();
        if (!LocalizeCapture.ContainsCJK(rawName))
        {
            string name = localize(token);
            if (LocalizeCapture.ContainsCJK(name))
                rawName = name;
        }

        return translatedPrefix + rawName + text.Substring(separator);
    }
}
