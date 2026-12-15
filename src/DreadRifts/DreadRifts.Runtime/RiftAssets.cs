using System.Collections.Generic;
using System.Linq;
using Jotunn.Configs;
using Jotunn.Entities;
using Jotunn.Managers;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class RiftAssets
{
	public const string Gate = "DreadRifts_Gate";
	public const string Key = "DreadRifts_Key";
	public const string Guardian = "DreadRifts_Guardian";
	public const string GateKey = "dreadrifts.gate";
	public const string GrantKey = "dreadrifts.grant";
	private static bool registered;
	public static void Register()
	{
		if (!registered)
		{
			PrefabManager instance = PrefabManager.Instance;
			GameObject gameObject = instance.CreateClonedPrefab("DreadRifts_Key", "DvergrKey");
			ItemDrop component = gameObject.GetComponent<ItemDrop>();
			component.m_itemData.m_shared.m_maxStackSize = 1;
			component.m_itemData.m_shared.m_teleportable = true;
			ItemManager.Instance.AddItem(new CustomItem(gameObject, fixReference: false, new ItemConfig
			{
				Name = "⟦dr_text_215⟧",
				Description = "⟦dr_text_216⟧",
				Enabled = false
			}));
			GameObject gameObject2 = instance.CreateClonedPrefab("DreadRifts_Guardian", "Skeleton_Hildir");
			Character component2 = gameObject2.GetComponent<Character>();
			component2.m_name = "⟦dr_text_217⟧";
			component2.m_defeatSetGlobalKey = "";
			component2.m_dreamCinematic = "";
			component2.m_health = 450f;
			component2.m_boss = false;
			component2.m_group = "DreadRifts";
			CharacterDrop component3 = gameObject2.GetComponent<CharacterDrop>();
			if ((bool)component3)
			{
				component3.m_drops = new List<CharacterDrop.Drop>();
			}
			gameObject2.AddComponent<RiftActor>();
			CreatureManager.Instance.AddCreature(new CustomCreature(gameObject2, fixReference: false));
			GameObject gameObject3 = instance.CreateClonedPrefab("DreadRifts_Gate", "dungeon_queen_door");
			Door component4 = gameObject3.GetComponent<Door>();
			component4.m_name = "⟦dr_text_218⟧";
			component4.m_keyItem = null;
			component4.m_consumeKey = false;
			component4.m_canNotBeClosed = false;
			component4.m_checkGuardStone = true;
			(gameObject3.GetComponent<Piece>() ?? gameObject3.AddComponent<Piece>()).m_canBeRemoved = true;
			RiftGateModel.Attach(gameObject3);
			gameObject3.GetComponent<ZNetView>().m_persistent = true;
			gameObject3.AddComponent<RiftGate>();
			gameObject3.AddComponent<RiftEffects>();
			PieceManager.Instance.AddPiece(new CustomPiece(gameObject3, fixReference: true, new PieceConfig
			{
				Name = "⟦dr_text_218⟧",
				Description = "⟦dr_text_219⟧",
				PieceTable = "Hammer",
				Category = "DreadRifts",
				Icon = RiftGateModel.Icon(gameObject3),
				CraftingStation = "piece_workbench",
				Requirements = new RequirementConfig[4]
				{
					new RequirementConfig("Stone", 60),
					new RequirementConfig("Wood", 40),
					new RequirementConfig("BoneFragments", 10),
					new RequirementConfig("SurtlingCore", 2)
				}
			}));
			FortressAssets.Register();
			registered = true;
		}
	}

	public static bool IsGateKey(ItemDrop.ItemData item)
	{
		if (item != null && (bool)item.m_dropPrefab)
		{
			return item.m_dropPrefab.name == "DreadRifts_Key";
		}
		return false;
	}

	public static ItemDrop.ItemData FindKey(Player player, string gateId)
	{
		if ((bool)player)
		{
			return InventoryCompatibility.GetInventories(player).SelectMany((Inventory x) => x.GetAllItems()).FirstOrDefault((ItemDrop.ItemData x) => IsGateKey(x) && x.m_stack > 0 && x.m_customData.TryGetValue("dreadrifts.gate", out var value) && value == gateId);
		}
		return null;
	}

	public static bool HasKey(Player player, string gateId)
	{
		return FindKey(player, gateId) != null;
	}
}
