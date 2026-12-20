using BepInEx.Configuration;

namespace Common;

public class HitCustomDamageMod
{
	public bool Configurable { get; set; } = true;

	public HitData.DamageModifier DamageModifier { get; set; }

	public ConfigEntry<string> DmgModCfg { get; set; }
}
