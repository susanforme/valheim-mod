using System;

namespace DreadRifts.Core;

[Serializable]
public sealed class EnemyRecord
{
	public string Id = "";
	public string Prefab = "";
	public string NetworkId = "";
	public bool Dead;
	public bool Boss;
	public bool AwaitingNextPhase;
	public int Wave;
	public int PhaseIndex;
	public int SpawnLevel;
	public Difficulty SpawnDifficulty;
	public int PortalIndex = -1;
	public int PortalSlot;
	public long PortalOpensAtMs;
	public int PortalGapMs;
	public bool PortalReleased;
	public Position PhasePosition;
	public long LastAttacker;
	public long LastOwner;
}
