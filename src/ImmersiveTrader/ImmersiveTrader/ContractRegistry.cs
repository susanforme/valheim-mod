using ImmersiveTrader.Components;
using ImmersiveTrader.Models;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

public static class ContractRegistry
{
	public const string PrefabName = "ImmersiveTrader_ContractScroll";

	public static string GetPrefabName(string contractId)
	{
		return "ImmersiveTrader_ContractScroll_" + contractId;
	}

	public static void Register()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Coins");
		if (prefab == null)
		{
			Plugin.Log.LogWarning("Contract scroll base prefab missing: Coins");
			return;
		}
		RegisterItem("ImmersiveTrader_ContractScroll", Tr.T("Hunting Contract"), prefab, ContractIconRegistry.Parchment);
		int num = 0;
		foreach (TraderActivityDefinition activity in TraderActivityRegistry.Activities)
		{
			RegisterItem(GetPrefabName(activity.Id), activity.Title, prefab, ContractIconRegistry.ForSkill(activity.RewardSkill));
			num++;
		}
		Plugin.Log.LogDebug($"Physical hunting contract scrolls registered: {num} named contracts + legacy scroll.");
	}

	private static void RegisterItem(string prefabName, string title, GameObject source, Sprite? parchment)
	{
		CustomItem customItem = new CustomItem(prefabName, source);
		ItemDrop.ItemData.SharedData shared = customItem.ItemDrop.m_itemData.m_shared;
		Sprite[] array = PrefabManager.Instance.GetPrefab("Coins")?.GetComponent<ItemDrop>()?.m_itemData?.m_shared?.m_icons;
		if (parchment != null)
		{
			shared.m_icons = new Sprite[1] { parchment };
		}
		else if (shared.m_icons == null || shared.m_icons.Length == 0 || shared.m_icons[0] == null)
		{
			if (array == null || array.Length == 0 || array[0] == null)
			{
				Plugin.Log.LogError("Contract scroll has no icon and Coins fallback is unavailable; skipping registration.");
				return;
			}
			shared.m_icons = new Sprite[1] { array[0] };
			Plugin.Log.LogWarning("Contract scroll uses temporary Coins icon until dedicated art is available.");
		}
		shared.m_name = title;
		shared.m_description = Tr.T("Hunting contract. Carry this scroll while hunting, then return it to the issuing trader.");
		shared.m_weight = 1f;
		shared.m_maxStackSize = 1;
		shared.m_teleportable = true;
		customItem.ItemDrop.m_autoDestroy = false;
		ContractWorldModel.Attach(customItem.ItemPrefab, parchment);
		customItem.ItemPrefab.AddComponent<GroundContractExpiry>();
		ItemManager.Instance.AddItem(customItem);
	}
}
