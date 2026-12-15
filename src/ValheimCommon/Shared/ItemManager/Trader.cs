using System;
using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
[Flags]
public enum Trader
{
	None = 0,
	Haldor = 1,
	Hildir = 2
}
