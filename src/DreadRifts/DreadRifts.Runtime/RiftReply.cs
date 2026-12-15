using System;
using System.Collections.Generic;
using DreadRifts.Core;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class RiftReply
{
	public string Command = "";
	public string Id = "";
	public string Error = "";
	public string WorldId = "";
	public string Message = "";
	public string GateId = "";
	public string ActorId = "";
	public string NetworkId = "";
	public long ServerTimeMs;
	public long Revision;
	public bool GateUnlocked;
	public bool GuardianAlive;
	public bool GateHasExpedition;
	public int GateDifficulty;
	public int Page;
	public int TotalRows;
	public string BankStamp = "";
	public bool BankUnchanged;
	public RunState Run;
	public List<BankRow> Rows = new List<BankRow>();
	public List<string> RemovedRows = new List<string>();
	public List<Transfer> Pending = new List<Transfer>();
	public List<PendingRunTransfer> OtherPending = new List<PendingRunTransfer>();
	public List<SavedRunRow> Recoverable = new List<SavedRunRow>();
	public Transfer Transfer;
	public ShopQuote ShopQuote;
	public FortressRecord Fortress;
	public Position Destination;
	public bool[] WorldBosses = new bool[0];
}
