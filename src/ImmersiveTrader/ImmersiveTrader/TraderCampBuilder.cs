using System.Linq;
using ImmersiveTrader.Models;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class TraderCampBuilder
{
	public static void Build(string traderId, Transform parent)
	{
		TraderCampDefinition traderCampDefinition = TraderCampRegistry.Camps.FirstOrDefault((TraderCampDefinition x) => x.TraderId == traderId);
		if (traderCampDefinition == null)
		{
			return;
		}
		GameObject gameObject = new GameObject("ImmersiveTrader_Camp_" + traderId);
		gameObject.transform.SetParent(parent, worldPositionStays: false);
		TraderCampProp[] props = traderCampDefinition.Props;
		foreach (TraderCampProp traderCampProp in props)
		{
			GameObject prefab = PrefabManager.Instance.GetPrefab(traderCampProp.Prefab);
			if (prefab == null)
			{
				if (!traderCampProp.Optional)
				{
					Plugin.Log.LogWarning("Required camp prop '" + traderCampProp.Prefab + "' missing for " + traderId + ".");
				}
			}
			else
			{
				GameObject gameObject2 = Object.Instantiate(prefab, gameObject.transform);
				gameObject2.transform.localPosition = traderCampProp.Position;
				gameObject2.transform.localRotation = Quaternion.Euler(traderCampProp.Rotation);
				gameObject2.transform.localScale = prefab.transform.localScale * traderCampProp.Scale;
				MakeDecoration(gameObject2);
			}
		}
	}

	private static void MakeDecoration(GameObject instance)
	{
		Container[] componentsInChildren = instance.GetComponentsInChildren<Container>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren[i]);
		}
		CraftingStation[] componentsInChildren2 = instance.GetComponentsInChildren<CraftingStation>(includeInactive: true);
		for (int i = 0; i < componentsInChildren2.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren2[i]);
		}
		WearNTear[] componentsInChildren3 = instance.GetComponentsInChildren<WearNTear>(includeInactive: true);
		for (int i = 0; i < componentsInChildren3.Length; i++)
		{
			Object.DestroyImmediate(componentsInChildren3[i]);
		}
	}
}
