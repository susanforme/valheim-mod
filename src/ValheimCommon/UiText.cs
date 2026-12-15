using System;
using System.ComponentModel;
using System.Globalization;
using BepInEx.Configuration;
using UnityEngine;

namespace ValheimCommon;

internal sealed class LocalizedDescriptionAttribute(string key) : DescriptionAttribute
{
    public override string Description => UiText.T(key);
}

// UI text uses the same embedded dictionaries as item names. Keep selection
// indices and serialized configuration values independent of the display text.
public static class UiText
{
    public static string T(string key)
    {
        return Localization.instance.Localize("$" + key);
    }

    public static string T(string key, params object[] args)
    {
        return string.Format(CultureInfo.CurrentCulture, T(key), args);
    }

    public static string FieldHint(string value) => value switch
    {
        "SourceNameHere" => T("vc_field_source"),
        "SE_StatusEffectNameHere" => T("vc_field_status"),
        "PrefabNameHere" => T("vc_field_prefab"),
        "Prefab or Status Effect" => T("vc_field_prefab_or_status"),
        _ => value
    };

    public sealed class Options(params string[] keys)
    {
        private bool? chinese;
        private string[] values;

        // Used only by local display preferences. Store the original value,
        // even when the player edits the selection in another language.
        public void Draw(ConfigEntryBase entry)
        {
            var setting = (ConfigEntry<string>)entry;
            var choices = ((AcceptableValueList<string>)entry.Description.AcceptableValues).AcceptableValues;
            int selected = Array.IndexOf(choices, setting.Value);
            int next = GUILayout.SelectionGrid(selected, Values, 2);
            if (next != selected && next >= 0 && next < choices.Length)
                setting.Value = choices[next];
        }

        public string[] Values
        {
            get
            {
                bool current = Language.Chinese;
                if (chinese != current)
                {
                    values = Array.ConvertAll(keys, T);
                    chinese = current;
                }
                return values;
            }
        }
    }
}
