using System;
using System.Collections.Generic;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class ReceiptBook
{
	public List<ItemReceipt> Items = new List<ItemReceipt>();
}
