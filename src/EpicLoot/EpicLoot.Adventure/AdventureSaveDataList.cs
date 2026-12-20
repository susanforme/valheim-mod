using System;
using System.Collections.Generic;

namespace EpicLoot.Adventure;

[Serializable]
public class AdventureSaveDataList
{
	public const int Version = 2;

	public List<AdventureSaveData> AllSaveData = new List<AdventureSaveData>();

	public void ToPackage(ZPackage pkg)
	{
		pkg.Write(2);
		pkg.Write(AllSaveData.Count);
		foreach (AdventureSaveData allSaveDatum in AllSaveData)
		{
			allSaveDatum.ToPackage(pkg);
		}
	}

	public static AdventureSaveDataList FromPackage(ZPackage pkg)
	{
		AdventureSaveDataList adventureSaveDataList = new AdventureSaveDataList();
		int version = pkg.ReadInt();
		int num = pkg.ReadInt();
		adventureSaveDataList.AllSaveData = new List<AdventureSaveData>(num);
		for (int i = 0; i < num; i++)
		{
			adventureSaveDataList.AllSaveData.Add(AdventureSaveData.FromPackage(pkg, version));
		}
		return adventureSaveDataList;
	}
}
