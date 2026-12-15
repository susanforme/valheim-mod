using System;
using System.Collections.Generic;
using System.Reflection;
using BepInEx.Configuration;
using ServerSync;
using UnityEngine;

namespace ValheimCommon;

// ConfigurationManager ignores DescriptionAttribute on flags. Keep the enum
// values and masks intact, including bits contributed by other plugins.
internal static class FlagChoices
{
    private static readonly Dictionary<Type, List<(long Mask, Func<string> Name)>> Choices = new();

    internal static void Draw(ConfigEntryBase entry)
    {
        var type = entry.SettingType;
        if (!Choices.TryGetValue(type, out var options))
        {
            options = new();
            foreach (Enum value in Enum.GetValues(type))
            {
                long mask = Convert.ToInt64(value);
                if (mask != 0) options.Add((mask, Label(value)));
            }
            Choices.Add(type, options);
        }

        long original = Convert.ToInt64(entry.BoxedValue);
        long current = original;
        GUILayout.BeginVertical();
        foreach (var (mask, name) in options)
        {
            bool selected = (current & mask) == mask;
            if (GUILayout.Toggle(selected, name()) != selected)
                current = selected ? current & ~mask : current | mask;
        }
        GUILayout.EndVertical();
        if (current != original && ConfigSync.CanEdit(entry))
            entry.BoxedValue = Enum.ToObject(type, current);
    }

    private static Func<string> Label(Enum value)
    {
        if (value is Heightmap.Biome biome)
        {
            if (biome == Heightmap.Biome.All) return () => UiText.T("vc_option_all");
            if (biome == Heightmap.Biome.Land) return () => UiText.T("vc_option_land");
            return () => Localization.instance.Localize(BiomeSector.GetBiomeName(biome));
        }

        var field = value.GetType().GetField(value.ToString());
        var token = field?.GetCustomAttribute<global::DisplayNameAttribute>()?.DisplayName;
        if (!string.IsNullOrEmpty(token)) return () => Localization.instance.Localize(token);
        var label = field?.GetCustomAttribute<LocalizedDescriptionAttribute>();
        return () => label?.Description ?? value.ToString();
    }
}
