using System.Collections.Generic;
using System.Linq;
using EpicLoot.Compatibility;
using EpicLoot.GatedItemType;
using UnityEngine;

namespace EpicLoot;

public static class EpicLootDropsHelper
{
	public static bool InstantDropsEnabled { get; set; }

	public static void OnCharacterDeath(CharacterDrop characterDrop)
	{
		if (TryGetDropInfo(characterDrop, out var characterName, out var level, out var dropPoint))
		{
			OnCharacterDeath(characterName, level, dropPoint);
		}
	}

	public static bool TryGetDropInfo(CharacterDrop characterDrop, out string characterName, out int level, out Vector3 dropPoint)
	{
		characterName = null;
		level = 0;
		dropPoint = Vector3.zero;
		if (characterDrop == null || !CanCharacterDropLoot(characterDrop.m_character))
		{
			return false;
		}
		characterName = EpicLoot.GetCharacterCleanName(characterDrop.m_character);
		level = characterDrop.m_character.GetLevel();
		dropPoint = characterDrop.m_character.GetCenterPoint() + characterDrop.transform.TransformVector(characterDrop.m_spawnOffset);
		return true;
	}

	public static bool CanCharacterDropLoot(Character character)
	{
		if (character != null && !character.IsTamed())
		{
			return !CreatureLootGate.IsCancelled(character);
		}
		return false;
	}

	public static void OnCharacterDeath(string characterName, int level, Vector3 dropPoint)
	{
		OnCharacterDeath(characterName, level, dropPoint, allowBonusRolls: true);
	}

	public static void OnCharacterDeath(string characterName, int level, Vector3 dropPoint, bool allowBonusRolls)
	{
		using (GradualUnlock.ExemptIfBoss(characterName))
		{
			List<LootTable> lootTable = LootRoller.GetLootTable(characterName);
			if (lootTable != null && lootTable.Count > 0)
			{
				List<GameObject> list = LootRoller.RollLootTableAndSpawnObjects(lootTable, level, characterName, dropPoint, allowBonusRolls);
				EpicLoot.Log($"Rolling on loot table: {characterName} (lvl {level}), " + $"spawned {list.Count} items at drop point({dropPoint}).");
				DropItems(list, dropPoint);
				ItemFavorites.RequestLootRolls(list, characterName, dropPoint);
				{
					foreach (GameObject item in list)
					{
						ItemDrop.ItemData itemData = item.GetComponent<ItemDrop>().m_itemData;
						MagicItem magicItem = itemData.GetMagicItem();
						if (magicItem != null)
						{
							EpicLoot.Log($"  - {itemData.m_shared.m_name} <{item.transform.position}>: " + string.Join(", ", magicItem.Effects.Select((MagicItemEffect x) => x.EffectType.ToString())));
						}
					}
					return;
				}
			}
			EpicLoot.Log($"Could not find loot table for: {characterName} (lvl {level})");
		}
	}

	public static void DropItems(List<GameObject> loot, Vector3 centerPos, float dropHemisphereRadius = 0.5f)
	{
		foreach (GameObject item in loot)
		{
			Vector3 vector = Random.insideUnitSphere * dropHemisphereRadius;
			vector.y = Mathf.Abs(vector.y);
			item.transform.position = centerPos + vector;
			item.transform.rotation = Quaternion.Euler(0f, Random.Range(0, 360), 0f);
			Rigidbody component = item.GetComponent<Rigidbody>();
			if (component != null)
			{
				Vector3 insideUnitSphere = Random.insideUnitSphere;
				if ((double)insideUnitSphere.y < 0.0)
				{
					insideUnitSphere.y = 0f - insideUnitSphere.y;
				}
				component.AddForce(insideUnitSphere * 5f, ForceMode.VelocityChange);
			}
		}
	}
}
