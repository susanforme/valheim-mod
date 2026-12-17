namespace ValheimCommon.Performance;

internal record struct EquipmentHudPreset
{
    internal float PosX;
    internal float PosY;
    internal float IconScale;
    internal float TextOffsetX;
    internal float TextOffsetY;
    internal int TextFontSize;
    internal string TextColor;
}

// One entry per HUD slot. Keep the localized ready label outside this cache.
internal sealed class ProgressText
{
    private int _value;
    private int? _maximum;
    private string _text;

    internal string Format(int value, int? maximum = null)
    {
        if (_text == null || value != _value || maximum != _maximum)
        {
            _text = maximum.HasValue ? $"{value}/{maximum.Value}" : $"{value}%";
            _value = value;
            _maximum = maximum;
        }
        return _text;
    }
}
