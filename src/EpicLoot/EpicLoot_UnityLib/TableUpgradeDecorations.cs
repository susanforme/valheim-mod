using System;
using UnityEngine;

namespace EpicLoot_UnityLib;

public class TableUpgradeDecorations : MonoBehaviour
{
	public EnchantingTable SourceTable;

	public GameObject BaseObjects;

	public GameObject TwoPlusObjects;

	public GameObject FourPlusObjects;

	public void OnEnable()
	{
		SourceTable.OnAnyFeatureLevelChanged += Refresh;
		Refresh();
	}

	public void OnDisable()
	{
		SourceTable.OnAnyFeatureLevelChanged -= Refresh;
	}

	public void Refresh()
	{
		int num = 0;
		foreach (EnchantingFeature value in Enum.GetValues(typeof(EnchantingFeature)))
		{
			if (SourceTable.IsFeatureAvailable(value) && SourceTable.IsFeatureUnlocked(value))
			{
				num++;
			}
		}
		BaseObjects.SetActive(value: true);
		TwoPlusObjects.SetActive(num >= 2);
		FourPlusObjects.SetActive(num >= 4);
	}
}
