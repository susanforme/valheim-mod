using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class PlantModels
{
	internal static void HideOriginal(GameObject obj)
	{
		LODGroup[] componentsInChildren = obj.GetComponentsInChildren<LODGroup>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		Renderer[] componentsInChildren2 = obj.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			componentsInChildren2[i].enabled = false;
		}
	}
}
