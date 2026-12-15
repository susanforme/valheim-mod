using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;

namespace ValheimCommon;

// ConfigurationManager reads display tags. Never translate the keys used for
// file persistence, preset lookup or the server protocol.
public static class ConfigLabels
{
    private static readonly List<Action<bool>> Updates = new();

    public static void Register(BaseUnityPlugin owner)
    {
        var assembly = owner.GetType().Assembly;
        if (assembly.GetManifestResourceInfo("ConfigLabels.zh.yml") == null) return;
        var labels = EmbeddedFiles.ReadWords(assembly, "ConfigLabels.zh.yml");
        foreach (var pair in owner.Config)
        {
            var definition = pair.Key;
            string key = definition.Section + "::" + definition.Key;
            if (!labels.TryGetValue(key, out var name)) continue;
            labels.TryGetValue(definition.Section, out var section);
            labels.TryGetValue(key + ".Description", out var description);
            var info = pair.Value.Description;
            var tags = info.Tags ?? Array.Empty<object>();
            var label = tags.OfType<ConfigurationManagerAttributes>().FirstOrDefault();
            if (label == null)
            {
                label = new ConfigurationManagerAttributes();
                AccessTools.DeclaredField(typeof(ConfigDescription), "<Tags>k__BackingField")
                    .SetValue(info, tags.Concat(new object[] { label }).ToArray());
            }
            var original = (label.Category, label.DispName, label.Description);
            Updates.Add(zh =>
            {
                label.Category = zh ? section : original.Category;
                label.DispName = zh ? name : original.DispName;
                label.Description = zh ? description : original.Description;
            });
        }
        Apply(Localization.instance?.GetSelectedLanguage());
    }

    internal static void Apply(string language)
    {
        foreach (var update in Updates) update(Language.IsChinese(language));
    }
}
