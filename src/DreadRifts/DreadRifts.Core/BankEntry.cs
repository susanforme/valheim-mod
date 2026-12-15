using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class BankEntry
{
	public string Id = "";
	public string ReservedBy = "";
	public long DepositedBy;
	public ItemPayload Item = new ItemPayload();
}
