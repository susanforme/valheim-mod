using JetBrains.Annotations;

namespace CreatureManager;

[PublicAPI]
public enum GlobalKey
{
	[InternalName("")]
	None,
	[InternalName("defeated_bonemass")]
	KilledBonemass,
	[InternalName("defeated_gdking")]
	KilledElder,
	[InternalName("defeated_goblinking")]
	KilledYagluth,
	[InternalName("defeated_dragon")]
	KilledModer,
	[InternalName("defeated_eikthyr")]
	KilledEikthyr,
	[InternalName("KilledTroll")]
	KilledTroll,
	[InternalName("killed_surtling")]
	KilledSurtling
}
