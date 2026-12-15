using System;
using DreadRifts.Core;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class BankRow
{
	public string Id = "";
	public string Name = "";
	public string Prefab = "";
	public string RewardId = "";
	public int Quantity;
	public ItemPayload Item;
	public bool Reserved;
}
