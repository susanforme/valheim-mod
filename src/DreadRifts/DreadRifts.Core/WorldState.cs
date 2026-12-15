using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class WorldState
{
	public int SchemaVersion = 1;
	public string WorldId = "";
	public long Revision;
	public int NextArenaSlot;
	public List<GateState> Gates = new List<GateState>();
	public List<RunState> Runs = new List<RunState>();
	public List<FortressRecord> Fortresses = new List<FortressRecord>();
}
