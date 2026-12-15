using JetBrains.Annotations;

namespace CreatureManager;

[PublicAPI]
public enum GlobalKey
{
	[InternalName("")]
	[ValheimCommon.LocalizedDescription("vc_option_none")]
	None,
	[InternalName("defeated_bonemass")]
	[ValheimCommon.LocalizedDescription("ms_option_killedbonemass")]
	KilledBonemass,
	[InternalName("defeated_gdking")]
	[ValheimCommon.LocalizedDescription("ms_option_killedelder")]
	KilledElder,
	[InternalName("defeated_goblinking")]
	[ValheimCommon.LocalizedDescription("ms_option_killedyagluth")]
	KilledYagluth,
	[InternalName("defeated_dragon")]
	[ValheimCommon.LocalizedDescription("ms_option_killedmoder")]
	KilledModer,
	[InternalName("defeated_eikthyr")]
	[ValheimCommon.LocalizedDescription("ms_option_killedeikthyr")]
	KilledEikthyr,
	[InternalName("KilledTroll")]
	[ValheimCommon.LocalizedDescription("ms_option_killedtroll")]
	KilledTroll,
	[InternalName("killed_surtling")]
	[ValheimCommon.LocalizedDescription("ms_option_killedsurtling")]
	KilledSurtling
}
