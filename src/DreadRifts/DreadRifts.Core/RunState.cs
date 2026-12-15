using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class RunState
{
	public string Id = "";
	public string GateId = "";
	public string ArenaId = "";
	public int Seed;
	public int Stage;
	public int ArenaSlot;
	public int Level = 1;
	public int Attempt = 1;
	public int HighestCompletedStage = -1;
	public Difficulty Difficulty;
	public int CombatRules = 1;
	public int BallistaMask;
	public int ReservedBallistaMask;
	public int ProgressVersion;
	public int HighestClearedProgress;
	public int RecoveryProgress;
	public Difficulty RewardDifficulty;
	public bool RewardDifficultyRecorded;
	public bool RecoveryProgressRecorded;
	public RunPhase Phase;
	public RunPhase PhaseBeforePause;
	public bool HasCheckpoint;
	public bool WarehouseLocked;
	public Position Checkpoint = new Position();
	public string ArenaStatus = "";
	public List<ArenaSite> ArenaSites = new List<ArenaSite>();
	public int LockStage;
	public int LockLevel;
	public int CurrentWave;
	public int TotalWaves;
	public float AltarHealth;
	public float AltarMaxHealth;
	public long StartedAtMs;
	public long NextWaveAtMs;
	public long PortalClockMs;
	public long PortalClockAtMs;
	public int NextPortal;
	public List<long> BattleRoster = new List<long>();
	public List<Member> Members = new List<Member>();
	public List<ShopReceipt> ShopReceipts = new List<ShopReceipt>();
	public BattleReport Report;
	public List<PerkChoice> PerkChoices = new List<PerkChoice>();
	public List<EnemyRecord> Enemies = new List<EnemyRecord>();
	public List<BankEntry> Warehouse = new List<BankEntry>();
	public List<PersonalReward> Rewards = new List<PersonalReward>();
	public List<Transfer> Transfers = new List<Transfer>();
	public List<ArenaLootEntry> ArenaLoot = new List<ArenaLootEntry>();
	public List<string> ClearedLootRounds = new List<string>();
	public List<string> LootSources = new List<string>();
	public long LootCollectAfterMs;
	public long LootCollectedAtMs;
	public long CircleEndsAtMs;
	public int LootCollectedUnits;
	public string LootSummaryEncounter = "";
	public long LootSummaryAtMs;
	public int LootSummaryUnits;
	public bool LootSettled = true;
	public string CircleMessage = "";
	public List<Position> LootOrigins = new List<Position>();
}
