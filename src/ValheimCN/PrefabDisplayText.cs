using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace ValheimCN;

internal static class PrefabDisplayText
{
    private const string ShipSchematicRequirements = "\n Require: \n";
    private static readonly char[] LineEndings = { '\r', '\n' };
    private static readonly char[] ItemRowMarkers = { '<', '[', '\n', '\r', 'x', 'X', '×' };
    private static volatile Dictionary<string, string> translations = new(StringComparer.Ordinal);
    private static volatile Dictionary<string, string> shipyardItems = new(StringComparer.OrdinalIgnoreCase);

    // Read only a display row (optionally a quantity, rich-text wrapper, quality and stack).
    // The captured name must also exist in the active shipyard dictionary.
    private const string Markup = @"</?(?:color|b|i|size|u|s)(?:=[^<>\r\n]+)?>";
    private static readonly Regex ItemRow = new(
        @"^[ \t]*(?>(?:" + Markup + @")*)(?:[0-9]+[ \t]*[x×][ \t]+)?(?>(?:" + Markup + @")*)" +
        @"(?<name>\$?[A-Za-z][^<>\[\]\r\n]*?)(?>(?:" + Markup + @")*)(?:\[[0-9]+\])?" +
        @"(?>(?:" + Markup + @")*)(?:[ \t]+[x×][ \t]*[0-9]+)?(?>(?:" + Markup + @")*)[ \t]*\r?$",
        RegexOptions.Multiline | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled);

    internal static void Rebuild(IEnumerable<ModDictionary> dictionaries)
    {
        var entries = new Dictionary<string, string>(StringComparer.Ordinal);
        var shipyard = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (ModDictionary dictionary in dictionaries)
        {
            if (!dictionary.Active || dictionary.PrefabText == null)
                continue;

            if (dictionary.ItemPrefabNames != null)
            {
                foreach (var item in dictionary.ItemPrefabNames)
                {
                    if (!dictionary.PrefabText.TryGetValue(item.Value, out var title))
                        continue;
                    shipyard[item.Value] = title;
                    shipyard[item.Key] = title;
                    shipyard["$" + item.Key] = title;
                }
            }
            foreach (var entry in dictionary.PrefabText)
            {
                entries[entry.Key] = entries.TryGetValue(entry.Key, out string existing) && existing != entry.Value
                    ? null
                    : entry.Value;
            }
        }
        translations = entries;
        // Respect ambiguous names from other active dictionaries.
        foreach (string key in new List<string>(shipyard.Keys))
            if (entries.TryGetValue(key, out var existing) && existing != shipyard[key])
                shipyard.Remove(key);
        shipyardItems = shipyard;
    }

    internal static bool HasShipyardItem(string name) => name != null && shipyardItems.ContainsKey(name);

    internal static string TryTranslate(string text)
    {
        string translated = ItemTooltipPatch.TryTranslateTraderScrollEffect(text) ?? TranslateText(text, translations);
        if (translated == null)
            return TranslateShipyardLabels(text);
        return translated.IndexOf('\n') >= 0 ? TranslateShipyardLabels(translated) ?? translated : translated;
    }

    internal static string TryTranslateShipyardRecipe(string text)
    {
        if (shipyardItems.Count == 0)
            return null;

        int requirementsStart = text.IndexOf(ShipSchematicRequirements, StringComparison.Ordinal);
        if (requirementsStart > 0 &&
            LocEngine.Get(ShipyardGameplayText.PluginGuid) is { Active: true, PrefabText: { } entries } &&
            entries.TryGetValue(text.Substring(0, requirementsStart).TrimEnd(), out string description))
            return LocEngine.ShouldTranslate() ? description + TranslateShipSchematicDetails(text.Substring(requirementsStart), entries) : null;
        string translated = TranslateShipyardLabels(text);
        return translated != null && LocEngine.ShouldTranslate() ? translated : null;
    }

    private static string TranslateShipyardLabels(string text)
    {
        var entries = shipyardItems;
        if (entries.Count == 0 || string.IsNullOrEmpty(text))
            return null;
        if (entries.TryGetValue(text, out string exact))
            return exact;

        // Plain titles already had a dictionary lookup. Only scan composite inventory/tooltip rows.
        if (text.IndexOfAny(ItemRowMarkers) < 0 && !char.IsWhiteSpace(text[0]) && !char.IsWhiteSpace(text[text.Length - 1]))
            return null;
        string translated = ItemRow.Replace(text, match =>
        {
            Group name = match.Groups["name"];
            if (!entries.TryGetValue(name.Value, out string replacement))
                return match.Value;
            int offset = name.Index - match.Index;
            return match.Value.Substring(0, offset) + replacement + match.Value.Substring(offset + name.Length);
        });
        return translated == text ? null : translated;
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
            if (separator <= 0)
                continue;
            string name = lines[i].Substring(separator + 3);
            if (!entries.TryGetValue(name, out string material))
                material = TranslateShipyardLabels(name);
            if (material != null)
                lines[i] = lines[i].Substring(0, separator + 3) + material;
        }
        return string.Join("\n", lines);
    }
}
