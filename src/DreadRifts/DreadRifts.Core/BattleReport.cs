using System;
using System.Collections.Generic;

namespace DreadRifts.Core;

[Serializable]
public sealed class BattleReport
{
	public string Encounter = "";
	public int Stage;
	public int Level;
	public bool Finished;
	public bool Victory;
	public List<BattleScore> Scores = new List<BattleScore>();
}
