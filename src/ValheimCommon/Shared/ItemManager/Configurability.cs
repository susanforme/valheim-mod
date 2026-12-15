using System;

namespace ValheimCommon.ItemManager;

[Flags]
public enum Configurability
{
	Disabled = 0,
	Recipe = 1,
	Stats = 2,
	Drop = 4,
	Trader = 8,
	Full = Recipe | Stats | Drop | Trader
}
