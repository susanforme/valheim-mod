using System;

namespace EpicLoot.Adventure;

[Serializable]
public class PurchasedGambleInfo
{
	public int Interval;

	public string GambleID = "";

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(Interval);
		pkg.Write(GambleID);
	}

	public static PurchasedGambleInfo FromPackage(ZPackage pkg)
	{
		return new PurchasedGambleInfo
		{
			Interval = pkg.ReadInt(),
			GambleID = pkg.ReadString()
		};
	}
}
