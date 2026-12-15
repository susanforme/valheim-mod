using JetBrains.Annotations;

namespace ValheimCommon.ItemManager;

[PublicAPI]
public class Trade
{
	public Trader Trader;
	public uint Price;
	public uint Stack = 1u;
	public string RequiredGlobalKey;
}
