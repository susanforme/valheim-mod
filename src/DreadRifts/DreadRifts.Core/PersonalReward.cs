using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class PersonalReward
{
	public string Id = "";
	public long PlayerId;
	public int Stage;
	public int Attempt;
	public int EquipmentRewardVersion;
	public Difficulty Difficulty;
	public bool DifficultyRecorded;
	public List<BankEntry> Items = new List<BankEntry>();
}
