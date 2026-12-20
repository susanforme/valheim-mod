using UnityEngine;

namespace EpicLoot_UnityLib;

public class FeatureStatus3D : MonoBehaviour
{
	public EnchantingTable SourceTable;

	public EnchantingFeature Feature;

	public GameObject UnlockedObject;

	public GameObject[] LevelObjects;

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
		bool flag = SourceTable.IsFeatureAvailable(Feature) && SourceTable.IsFeatureUnlocked(Feature);
		if (UnlockedObject != null)
		{
			UnlockedObject.SetActive(flag);
		}
		int featureLevel = SourceTable.GetFeatureLevel(Feature);
		for (int i = 0; i < LevelObjects.Length; i++)
		{
			GameObject gameObject = LevelObjects[i];
			if (!(gameObject == null))
			{
				gameObject.SetActive(flag && featureLevel == i);
			}
		}
		if (flag && featureLevel >= LevelObjects.Length && LevelObjects[LevelObjects.Length - 1] != null)
		{
			LevelObjects[LevelObjects.Length - 1].SetActive(value: true);
		}
	}
}
