using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCommon;

// Only change display tags. The on-disk definitions and ServerSync keys stay stable.
public static class ConfigLabels
{
    private static readonly List<Action<bool>> Updates = new();
    private static readonly Dictionary<Assembly, Dictionary<string, string>> Catalogs = new();

    private static Dictionary<string, string> Catalog(Assembly assembly)
    {
        if (!Catalogs.TryGetValue(assembly, out var labels))
            Catalogs[assembly] = labels = EmbeddedFiles.ReadWords(assembly, "ConfigLabels.zh.yml");
        return labels;
    }

    private static ConfigurationManagerAttributes Display(ConfigEntryBase entry)
    {
        var info = entry.Description;
        var tags = info.Tags ?? Array.Empty<object>();
        var label = tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
        if (label != null) return label;

        label = new ConfigurationManagerAttributes();
        AccessTools.DeclaredField(typeof(ConfigDescription), "<Tags>k__BackingField")
            .SetValue(info, tags.Concat(new object[] { label }).ToArray());
        return label;
    }

    public static void Register(BaseUnityPlugin owner)
    {
        var assembly = owner.GetType().Assembly;
        if (assembly.GetManifestResourceInfo("ConfigLabels.zh.yml") == null) return;
        var labels = Catalog(assembly);
        foreach (var pair in owner.Config)
        {
            var definition = pair.Key;
            string key = definition.Section + "::" + definition.Key;
            if (!labels.TryGetValue(key, out var name)) continue;
            labels.TryGetValue(definition.Section, out var section);
            labels.TryGetValue(key + ".Description", out var description);
            var label = Display(pair.Value);
            var original = (label.Category, label.DispName, label.Description);
            Track(zh =>
            {
                label.Category = zh ? section : original.Category;
                label.DispName = zh ? name : original.DispName;
                label.Description = zh ? description : original.Description;
            });
        }
    }

    // These entries are created after Awake. Preserve numbered conversions and
    // recipe identifiers, translating only the shared part of the field name.
    internal static void RegisterGenerated(ConfigEntryBase entry, string token, Assembly owner)
    {
        var labels = Catalog(owner);
        string field = entry.Definition.Key;
        int start = field.IndexOf(". ", StringComparison.Ordinal);
        start = start > 0 && int.TryParse(field.Substring(0, start), out _) ? start + 2 : 0;
        int end = field.IndexOf(" (", start, StringComparison.Ordinal);
        if (end < 0) end = field.Length;
        string key = "Generated::" + field.Substring(start, end - start);
        if (!labels.TryGetValue(key, out var name)) return;
        string title = field.Substring(0, start) + name + field.Substring(end);
        string description = labels[key + ".Description"];
        var label = Display(entry);
        if (entry.SettingType.IsDefined(typeof(FlagsAttribute), false)) label.CustomDrawer = FlagChoices.Draw;
        Track(zh =>
        {
            label.Category = zh ? Localization.instance.Localize(token).Trim() : entry.Definition.Section;
            label.DispName = zh ? title : field;
            label.Description = zh ? string.Format(description, label.Category) : entry.Description.Description;
        });
    }

    internal static void Track(Action<bool> update)
    {
        Updates.Add(update);
        update(Language.Chinese);
    }

    internal static void Apply(string language)
    {
        bool chinese = Language.IsChinese(language);
        foreach (var update in Updates) update(chinese);
    }
}
