using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class ShopReceipt
{
	public string Id = "";
	public string Product = "";
	public long Player;
}
