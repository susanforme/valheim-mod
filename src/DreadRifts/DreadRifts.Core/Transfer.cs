using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class Transfer
{
	public string Id = "";
	public string EntryId = "";
	public string RewardId = "";
	public long PlayerId;
	public long CreatedAtMs;
	public TransferKind Kind;
	public TransferPhase Phase;
	public ItemPayload Item = new ItemPayload();
	public ItemPayload Remainder;
	public ItemPayload PurchasedItem;
	public string ShopProduct = "";
	public string FortressId = "";
	public Position Placement;
	public float Rotation;
	public int BallistaSlot;
	public string DepositTargetId = "";
}
