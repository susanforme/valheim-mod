using System;
using DreadRifts.Core;

namespace DreadRifts.Runtime;

[Serializable]
public sealed class SavedRunRow
{
	public string Id = "";
	public int Stage;
	public int Level;
	public Difficulty Difficulty;
}
