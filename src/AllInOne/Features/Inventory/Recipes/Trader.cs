using System;

namespace Vapok.ItemManager;

[Flags]
internal enum Trader
{
	[AllInOne.LocalizedDescription("extensions.enum.Trader.None")]
	None = 0,
	[AllInOne.LocalizedDescription("extensions.enum.Trader.Haldor")]
	Haldor = 1,
	[AllInOne.LocalizedDescription("extensions.enum.Trader.Hildir")]
	Hildir = 2
}
