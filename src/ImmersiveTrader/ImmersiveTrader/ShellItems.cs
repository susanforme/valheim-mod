using System;
using System.Collections.Generic;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace ImmersiveTrader;

internal static class ShellItems
{
	internal enum Tier
	{
		Reef,
		Deep,
		Pearl
	}

	internal sealed record ShellDefinition(string Id, string Name, string Resource, Tier InfoTier, string Description);

	internal static readonly ShellDefinition[] All = new ShellDefinition[3]
	{
		new ShellDefinition("shell_reef", Tr.T("Reef-Crusted Shell"), "ImmersiveTrader.Assets.ShellReef.png", Tier.Reef, Tr.T("Hold the shell to your ear to hear a sea legend.")),
		new ShellDefinition("shell_deep", Tr.T("Deep Sea Shell"), "ImmersiveTrader.Assets.ShellDeep.png", Tier.Deep, Tr.T("Hold the shell to your ear to hear a sea legend.")),
		new ShellDefinition("shell_pearl", Tr.T("Pearl-Bearing Shell"), "ImmersiveTrader.Assets.ShellPearl.png", Tier.Pearl, Tr.T("Hold the shell to your ear to hear a sea legend."))
	};

	private static readonly HashSet<string> Registered = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	internal static string PrefabName(string id)
	{
		return "ImmersiveTrader_" + id;
	}

	internal static bool IsRegistered(string id)
	{
		return Registered.Contains(id);
	}

	internal static void Register()
	{
		GameObject prefab = PrefabManager.Instance.GetPrefab("Coins");
		if (prefab == null)
		{
			Plugin.Log.LogError("Shells: base prefab Coins missing; skipping.");
			return;
		}
		ShellDefinition[] all = All;
		foreach (ShellDefinition shellDefinition in all)
		{
			try
			{
				RegisterOne(shellDefinition, prefab);
			}
			catch (Exception arg)
			{
				Plugin.Log.LogError($"Shell '{shellDefinition.Id}' registration failed: {arg}");
			}
		}
		Plugin.Log.LogDebug(string.Format("Shells registered: {0}/{1} ({2}).", Registered.Count, All.Length, string.Join(", ", Registered)));
	}

	private static void RegisterOne(ShellDefinition shell, GameObject source)
	{
		Sprite sprite = EmbeddedAssets.LoadSprite(shell.Resource, "ImmersiveTrader_ShellIcon_" + shell.Id, TextureWrapMode.Clamp, "Shell icon missing from DLL: " + shell.Resource, missingIsError: true) ?? ContractIconRegistry.Parchment;
		if (sprite == null)
		{
			Plugin.Log.LogError("Shell '" + shell.Id + "': no icon available; skipping.");
			return;
		}
		SE_ShellCompass sE_ShellCompass = ScriptableObject.CreateInstance<SE_ShellCompass>();
		sE_ShellCompass.name = "ImmersiveTrader_" + shell.Id;
		sE_ShellCompass.m_name = shell.Name;
		sE_ShellCompass.m_tooltip = "";
		sE_ShellCompass.m_icon = sprite;
		sE_ShellCompass.m_ttl = 0.1f;
		sE_ShellCompass.InfoTier = shell.InfoTier;
		ObjectDB.instance.m_StatusEffects.Add(sE_ShellCompass);
		CustomItem customItem = new CustomItem(PrefabName(shell.Id), source);
		ItemDrop itemDrop = customItem.ItemDrop;
		if (itemDrop == null)
		{
			Plugin.Log.LogError("Shell '" + shell.Id + "': clone has no ItemDrop; skipping.");
			return;
		}
		ItemDrop.ItemData.SharedData shared = itemDrop.m_itemData.m_shared;
		shared.m_icons = new Sprite[1] { sprite };
		shared.m_name = shell.Name;
		shared.m_description = shell.Description;
		shared.m_itemType = ItemDrop.ItemData.ItemType.Consumable;
		shared.m_consumeStatusEffect = sE_ShellCompass;
		shared.m_food = 0f;
		shared.m_foodStamina = 0f;
		shared.m_foodEitr = 0f;
		shared.m_foodBurnTime = 0f;
		shared.m_foodRegen = 0f;
		shared.m_maxStackSize = 20;
		shared.m_weight = 1f;
		shared.m_value = 0;
		shared.m_teleportable = true;
		shared.m_questItem = false;
		shared.m_equipStatusEffect = null;
		shared.m_setStatusEffect = null;
		itemDrop.m_itemData.m_variant = 0;
		ShellWorldModel.Attach(customItem.ItemPrefab, shell.InfoTier);
		if (!ItemManager.Instance.AddItem(customItem))
		{
			Plugin.Log.LogError("Shell '" + shell.Id + "': ItemManager rejected the item.");
		}
		else
		{
			Registered.Add(shell.Id);
		}
	}
}
