using System;
using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
[Flags]
public enum Trader
{
	[ValheimCommon.LocalizedDescription("vc_option_none")]
	None = 0,
	[ValheimCommon.LocalizedDescription("vc_option_haldor")]
	Haldor = 1,
	[ValheimCommon.LocalizedDescription("vc_option_hildir")]
	Hildir = 2
}
