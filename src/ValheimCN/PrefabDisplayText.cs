using System;
using System.Collections.Generic;

namespace ValheimCN;

internal static class PrefabDisplayText
{
    private const string ShipSchematicRequirements = "\n Require: \n";
    private static readonly char[] LineEndings = { '\r', '\n' };
    private static volatile Dictionary<string, string> translations = new(StringComparer.Ordinal);

    internal static void Rebuild(IEnumerable<ModDictionary> dictionaries)
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (ModDictionary dictionary in dictionaries)
        {
            if (!dictionary.Active || dictionary.PrefabText == null)
                continue;

            foreach (var entry in dictionary.PrefabText)
                entries[entry.Key] = entries.TryGetValue(entry.Key, out string existing) && existing != entry.Value
                    ? null
                    : entry.Value;
        }
        translations = entries;
    }

    internal static string TryTranslate(string text) => TranslateText(text, translations);

    internal static string TryTranslateShipyardRecipe(string text)
    {
        int requirementsStart = text.IndexOf(ShipSchematicRequirements, StringComparison.Ordinal);
        if (requirementsStart < 1 &&
            !text.StartsWith("Plan ", StringComparison.Ordinal) &&
            !text.StartsWith("Sail ", StringComparison.Ordinal) &&
            !text.StartsWith("Head ", StringComparison.Ordinal) && text != "Charcoal paste")
            return null;

        if (!LocEngine.ShouldTranslate() ||
            LocEngine.Get(ShipyardGameplayText.PluginGuid) is not { Active: true, PrefabText: { } entries })
            return null;

        return TranslateSchematicText(text, entries, requirementsStart);
    }

    private static string TranslateSchematicText(string text, Dictionary<string, string> entries, int requirementsStart)
    {
        if (requirementsStart < 1)
            return TranslateText(text, entries);

        return entries.TryGetValue(text.Substring(0, requirementsStart).TrimEnd(), out string description)
            ? description + TranslateShipSchematicDetails(text.Substring(requirementsStart), entries)
            : null;
    }

    private static string TranslateText(string text, Dictionary<string, string> entries)
    {
        if (entries.Count == 0 || string.IsNullOrEmpty(text))
            return null;
        if (entries.TryGetValue(text, out string translated))
            return translated;

        // Balrond station descriptions join a vanilla crafting-station label to an English sentence.
        // Recover the original dictionary key when the game has already expanded that label.
        int stationSeparator = text.IndexOf(" . ", StringComparison.Ordinal);
        if (stationSeparator > 0 && entries.TryGetValue("$piece_craftingstation" + text.Substring(stationSeparator), out translated) && translated != null)
            return translated;

        int lineEnd = text.IndexOfAny(LineEndings);
        if (lineEnd == 0)
            return null;
        if (lineEnd > 0 && entries.TryGetValue(text.Substring(0, lineEnd), out translated))
            return translated == null ? null : translated + TranslateShipSchematicDetails(text.Substring(lineEnd), entries);

        // Keep the recipe amount and any following tooltip details intact.
        int end = lineEnd < 0 ? text.Length : lineEnd;
        int digits = end;
        while (digits > 0 && text[digits - 1] >= '0' && text[digits - 1] <= '9')
            digits--;
        if (digits == end || digits <= 2 || text[digits - 2] != ' ' || text[digits - 1] != 'x')
            return null;

        int nameEnd = digits - 2;
        return entries.TryGetValue(text.Substring(0, nameEnd), out translated) && translated != null
            ? translated + text.Substring(nameEnd)
            : null;
    }

    private static string TranslateShipSchematicDetails(string details, Dictionary<string, string> entries)
    {
        const string schematicLine = "Schematic x 1";
        if (!details.StartsWith(ShipSchematicRequirements, StringComparison.Ordinal) ||
            !entries.TryGetValue("Require:", out string heading) || heading == null ||
            !entries.TryGetValue(schematicLine, out string schematic) || schematic == null)
            return details;

        // Balrond adds a material block to its prefab description, followed by a schematic row.
        string[] lines = details.Split('\n');
        int end = Array.IndexOf(lines, schematicLine, 2);
        if (end < 0)
            return details;

        lines[1] = heading;
        lines[end] = schematic;
        for (int i = 2; i < end; i++)
        {
            int separator = lines[i].IndexOf(" x ", StringComparison.Ordinal);
            if (separator > 0 && entries.TryGetValue(lines[i].Substring(separator + 3), out string material) && material != null)
                lines[i] = lines[i].Substring(0, separator + 3) + material;
        }
        return string.Join("\n", lines);
    }
}
