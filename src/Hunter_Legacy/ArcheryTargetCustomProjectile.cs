using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
[HarmonyPatch(typeof(ArcheryTarget), "Start")]
public static class ArcheryTargetCustomProjectile
{
	public class BoltPair
	{
		public string itemDropName;
		public string projectileName;
		public BoltPair(string item, string proj)
		{
			itemDropName = item;
			projectileName = proj;
		}
	}

	private static readonly List<BoltPair> CustomBolts = new List<BoltPair>
	{
		new BoltPair("BoltFlint_DO", "projectile_bolt_flint_DO"),
		new BoltPair("BoltStone_DO", "projectile_bolt_stone_DO"),
		new BoltPair("BoltObsidian_DO", "projectile_bolt_obsidian_DO"),
		new BoltPair("BoltCrystal_DO", "projectile_bolt_crystal_DO"),
		new BoltPair("BoltMarble_DO", "projectile_bolt_marble_DO"),
		new BoltPair("BoltGrausten_DO", "projectile_bolt_grausten_DO"),
		new BoltPair("ArrowStone_DO", "projectile_arrow_stone_DO"),
		new BoltPair("ArrowCrystal_DO", "projectile_arrow_crystal_DO"),
		new BoltPair("ArrowMarble_DO", "projectile_arrow_marble_DO"),
		new BoltPair("ArrowGrausten_DO", "projectile_arrow_grausten_DO"),
		new BoltPair("PelletStone_DO", "projectile_pellet_stone_DO"),
		new BoltPair("PelletObsidian_DO", "projectile_pellet_obsidian_DO"),
		new BoltPair("PelletMarble_DO", "projectile_pellet_marble_DO"),
		new BoltPair("PelletGrausten_DO", "projectile_pellet_grausten_DO")
	};
	private static void Postfix(ArcheryTarget __instance)
	{
		if (ZNetScene.instance == null)
		{
			Debug.LogError("ArcheryTargetCustomProjectile: ZNetScene is null! Cannot register custom bolts.");
			return;
		}
		foreach (BoltPair customBolt in CustomBolts)
		{
			string itemDropName = customBolt.itemDropName;
			string projectileName = customBolt.projectileName;
			GameObject prefab = ZNetScene.instance.GetPrefab(itemDropName);
			if (prefab == null)
			{
				Debug.LogWarning("ArcheryTargetCustomProjectile: ItemDrop '" + itemDropName + "' not found.");
				continue;
			}
			ItemDrop component = prefab.GetComponent<ItemDrop>();
			if (component == null)
			{
				Debug.LogWarning("ArcheryTargetCustomProjectile: '" + itemDropName + "' has no ItemDrop component.");
				continue;
			}
			GameObject prefab2 = ZNetScene.instance.GetPrefab(projectileName);
			if (prefab2 == null)
			{
				Debug.LogWarning("ArcheryTargetCustomProjectile: Projectile '" + projectileName + "' not found.");
				continue;
			}
			if (component.m_itemData.m_shared.m_attack.m_attackProjectile == null || component.m_itemData.m_shared.m_attack.m_attackProjectile.name != projectileName)
			{
				component.m_itemData.m_shared.m_attack.m_attackProjectile = prefab2;
				Debug.Log("ArcheryTargetCustomProjectile: Assigned projectile '" + projectileName + "' to ItemDrop '" + itemDropName + "'.");
			}
			if (!__instance.m_returnAmmo.Contains(component))
			{
				__instance.m_returnAmmo.Add(component);
				Debug.Log("ArcheryTargetCustomProjectile: Added '" + itemDropName + "' to ArcheryTarget return ammo.");
			}
		}
	}
}
