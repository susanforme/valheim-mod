using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class ShopQuote
{
	public string Id = "";
	public string Run = "";
	public string Currency = "Coins";
	public string Product = "";
	public long Player;
	public long Expires;
	public int Price;
	public int Quantity;
	public int Change;
	public int Stage;
}
