using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class FortressRecord
{
	public string Id = "";
	public string Run = "";
	public string NetworkId = "";
	public string OldNetworkId = "";
	public string PendingTransfer = "";
	public string LastMove = "";
	public long Owner;
	public long MovePermitUntil;
	public string MovePermit = "";
	public int Revision;
	public int PlacementProtocol;
	public FortressPhase Phase;
	public Position Position = new Position();
	public Position OldPosition;
	public float Rotation;
	public bool CargoReady;
	public bool CargoStored;
	public bool CargoSealed;
	public bool SitePrepared;
	public Position CargoOrigin;
	public float CargoRotation;
	public List<FortressCargo> Cargo = new List<FortressCargo>();
}
