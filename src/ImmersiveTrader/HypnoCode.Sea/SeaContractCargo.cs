using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaContractCargo
{
	internal static void Drop(Vector3 at, string key, long owner, bool barrel)
	{
		string text = ((SeaHost.ContractCargo != null) ? SeaHost.ContractCargo(barrel) : null);
		GameObject gameObject = ((text != null && ZNetScene.instance != null) ? ZNetScene.instance.GetPrefab(text) : null);
		if (gameObject == null)
		{
			SeaLog.Warn("contract: no cargo item for " + key + ".");
			return;
		}
		GameObject gameObject2 = Object.Instantiate(gameObject, new Vector3(at.x, SeaWater.Level + 0.8f, at.z), Quaternion.Euler(0f, Random.Range(0f, 360f), 0f));
		ZNetView component = gameObject2.GetComponent<ZNetView>();
		if (!(component == null) && component.IsValid())
		{
			Mark(component.GetZDO(), key, owner);
			ItemDrop component2 = gameObject2.GetComponent<ItemDrop>();
			if (component2 != null && SeaHost.CargoItem != null)
			{
				SeaHost.CargoItem(component2);
			}
			SeaLog.Info("contract: the cargo of " + key + " floats up at " + at.ToString("0") + ".");
		}
	}

	internal static void Mark(ZDO zdo, string key, long owner)
	{
		zdo.Set(SeaKeys.Contract, key);
		zdo.Set(SeaKeys.ContractOwner, owner);
		if (SeaHost.StampCargo != null)
		{
			SeaHost.StampCargo(zdo, owner);
		}
	}
}
