using System.ComponentModel;

namespace ValheimCommon.PieceManager;

public struct SpecialProperties
{
	[Description("Admins should be the only ones that can build this piece.")]
	public bool AdminOnly;
	[Description("Turns off generating a config for this build piece.")]
	public bool NoConfig;
}
