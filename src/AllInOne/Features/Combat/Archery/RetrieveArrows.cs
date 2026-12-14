using UnityEngine;

namespace AllInOne.Combat;

internal static class RetrieveArrows
{
	internal static void Prepare(Projectile projectile, Player localPlayer, ItemDrop.ItemData ammo)
	{
		ItemDrop.ItemData itemData = ammo ?? localPlayer.GetAmmoItem();
		string text = (itemData?.m_dropPrefab ? itemData.m_dropPrefab.name : null);
		if (string.IsNullOrEmpty(text))
		{
			return;
		}
		if (!ArcheryModule.ArrowRetrieves.TryGetValue(text, out var value))
		{
			float value2 = ArcheryModule.UnlistedAmmoRetrieveChance.Value;
			if (value2 <= 0f || itemData.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Ammo)
			{
				return;
			}
			value = new Arrow
			{
				Name = text,
				SpawnChance = Mathf.Clamp01(value2),
				SpawnArrow = text
			};
		}
		float num = Random.Range(0f, 1f);
		if (num < value.SpawnChance)
		{
			GameObject itemPrefab = ObjectDB.instance.GetItemPrefab(value.SpawnArrow);
			if (!itemPrefab)
			{
				ArcheryModule.Log("Retrieve spawn prefab '" + value.SpawnArrow + "' not found in ObjectDB.", 1);
				return;
			}
			RetrievableArrow retrievableArrow = projectile.gameObject.AddComponent<RetrievableArrow>();
			retrievableArrow.itemPrefab = itemPrefab;
			retrievableArrow.dropAsItem = ArcheryModule.ArrowAutoPickup.Value;
		}
		else if (ArcheryModule.ArrowDisappearOnHit.Value)
		{
			projectile.m_hideOnHit = projectile.gameObject;
		}
		else
		{
			projectile.m_stayTTL = ArcheryModule.ArrowDisappearTime.Value;
			var renderer = projectile.GetComponentInChildren<MeshRenderer>();
			if (renderer)
			{
				renderer.material.color = Color.black;
			}
		}
	}

	internal static bool IsVanillaArrowProjectile(Projectile projectile)
	{
		return projectile.name.Contains("bow_projectile") || projectile.name.Contains("arbalest_projectile");
	}
}
