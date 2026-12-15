using System;
using DreadRifts.Core;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class RiftRequest
{
	public string Command = "";
	public string Id = "";
	public string RunId = "";
	public string GateId = "";
	public string ActorId = "";
	public string NetworkId = "";
	public string EntryId = "";
	public string RewardId = "";
	public string Encounter = "";
	public string KnownBankStamp = "";
	public int Number;
	public int Page;
	public int Stage;
	public int Level;
	public long TargetPlayer;
	public long Serial;
	public Position Position;
	public float Amount;
	public bool Flag;
	public ItemPayload Item;
}
