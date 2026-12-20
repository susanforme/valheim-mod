using System;

namespace EpicLoot.Adventure;

[Serializable]
public class BountyTargetInfo
{
	public string MonsterID = "";

	public int Count = 1;

	public int Level = 1;

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(MonsterID);
		pkg.Write(Count);
		pkg.Write(Level);
	}

	public static BountyTargetInfo FromPackage(ZPackage pkg)
	{
		return new BountyTargetInfo
		{
			MonsterID = pkg.ReadString(),
			Count = pkg.ReadInt(),
			Level = pkg.ReadInt()
		};
	}
}
