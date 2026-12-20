namespace EpicLoot.QuickConfig;

internal sealed class EffectConfigEntry
{
	internal string Key = "";

	internal float Value;

	internal EffectConfigEntry Clone()
	{
		return new EffectConfigEntry
		{
			Key = Key,
			Value = Value
		};
	}
}
