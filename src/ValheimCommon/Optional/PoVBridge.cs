using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using BepInEx.Logging;

namespace DistantOrigins;

// Keep the optional integration loadable when Path of Valheiman is absent.
internal sealed class PoVBridge(Assembly assembly, ManualLogSource logger)
{
    private Type Api(string name) => assembly.GetType("Valheiman.Api." + name, true);
    private bool Has(string feature) => (bool)Api("Pov").GetMethod("Has", new[] { typeof(string) }).Invoke(null, new object[] { feature });
    internal bool Supported => Has("items.weapon-types") && Has("items.bases");

    private static void Set(object target, string name, object value)
    {
        var field = target.GetType().GetField(name);
        var property = target.GetType().GetProperty(name);
        var type = field?.FieldType ?? property.PropertyType;
        if (type.IsEnum) value = Enum.ToObject(type, value);
        if (field != null) field.SetValue(target, value);
        else property.SetValue(target, value);
    }

    private object Register(string api, object entry) =>
        Api(api).GetMethod("Register", new[] { entry.GetType() }).Invoke(null, new[] { entry });

    internal string RegisterType(PoVLocalization.Words[] translations, string key, int Attributes,
        int Grip, int Fight, int Style, int BonusesFrom, int? SkillsFrom = null)
    {
        var type = Api("WeaponType");
        var definition = Activator.CreateInstance(type);
        Set(definition, "Key", key);
        Set(definition, nameof(Attributes), Attributes);
        Set(definition, nameof(Grip), Grip);
        Set(definition, nameof(Fight), Fight);
        Set(definition, nameof(Style), Style);
        Set(definition, nameof(BonusesFrom), BonusesFrom);
        if (SkillsFrom.HasValue) Set(definition, nameof(SkillsFrom), SkillsFrom.Value);
        foreach (var words in translations)
        {
            var localized = words.Language == "English" ? definition : Activator.CreateInstance(Api("WeaponTypeWords"));
            Set(localized, "Name", words.Name);
            Set(localized, "Single", words.Single);
            Set(localized, "Adjective", words.Adjective);
            Set(localized, "With", words.With);
            if (localized == definition) continue;
            if (!string.IsNullOrEmpty(words.Of)) Set(localized, "Of", words.Of);
            var languages = type.GetField("Languages")?.GetValue(definition) ?? type.GetProperty("Languages").GetValue(definition);
            ((IDictionary)languages).Add(words.Language, localized);
        }
        return (string)Register("WeaponTypes", definition);
    }

    internal void RegisterBase(string type, string prefab, string biome)
    {
        if (string.IsNullOrEmpty(type)) return;
        var entry = Activator.CreateInstance(Api("ItemBase"));
        Set(entry, "Item", prefab);
        Set(entry, "WeaponType", type);
        Set(entry, "Biome", biome);
        if (!(bool)Register("Items", entry)) logger.LogWarning($"[PoV] Could not register {prefab}");
    }
}
