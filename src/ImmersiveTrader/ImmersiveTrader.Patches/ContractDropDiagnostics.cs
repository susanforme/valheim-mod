using System;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Patches;

[HarmonyPatch(typeof(Humanoid), "DropItem", new Type[]
{
	typeof(Inventory),
	typeof(ItemDrop.ItemData),
	typeof(int)
})]
internal static class ContractDropDiagnostics
{
	private static void Prefix(ItemDrop.ItemData __1)
	{
		GameObject dropPrefab = __1.m_dropPrefab;
		if (!(dropPrefab == null) && dropPrefab.name.StartsWith("ImmersiveTrader_ContractScroll"))
		{
			GameObject gameObject = ZNetScene.instance?.GetPrefab("ImmersiveTrader_ContractScroll");
			bool flag = dropPrefab.GetComponent<ZNetView>() != null;
			bool flag2 = dropPrefab.GetComponent<Rigidbody>() != null;
			int num = dropPrefab.GetComponentsInChildren<Renderer>(includeInactive: true).Length;
			if (!((gameObject != null) & flag & flag2) || num <= 0)
			{
				ContractMetadata.TryRead(__1, out string contractId, out string _, out int _);
				Plugin.Log.LogWarning("Contract drop " + contractId + ": prefab=" + (dropPrefab?.name ?? "NULL") + ", " + $"registered={gameObject != null}, network={flag}, " + $"physics={flag2}, " + $"renderers={num}");
			}
		}
	}
}
