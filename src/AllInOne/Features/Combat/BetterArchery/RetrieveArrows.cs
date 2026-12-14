using HarmonyLib;
using UnityEngine;

namespace BetterArchery;

[HarmonyPatch(typeof(Projectile), "Setup")]
public static class RetrieveArrows
{
	public static bool Prefix(ref Projectile __instance, Character owner, Vector3 velocity, float hitNoise, HitData hitData, ItemDrop.ItemData item, ItemDrop.ItemData ammo)
	{
		if (!AllInOne.Settings.Ready || __instance == null || item == null)
		{
			return true;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || owner != Player.m_localPlayer)
		{
			return true;
		}
		if (item.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Bow)
		{
			return true;
		}
		if (BetterArchery.ConfigArrowImprovementsEnabled.Value && IsVanillaArrowProjectile(__instance))
		{
			__instance.m_gravity = BetterArchery.ArrowGravity.Value;
		}
		if (!BetterArchery.ConfigRetrievableArrowsEnabled.Value)
		{
			return true;
		}
		ItemDrop.ItemData itemData = ammo ?? localPlayer.GetAmmoItem();
		string text = (itemData?.m_dropPrefab ? itemData.m_dropPrefab.name : null);
		if (string.IsNullOrEmpty(text))
		{
			return true;
		}
		if (!BetterArchery.ArrowRetrieves.TryGetValue(text, out var value))
		{
			float value2 = BetterArchery.UnlistedAmmoRetrieveChance.Value;
			if (value2 <= 0f || itemData.m_shared.m_itemType != ItemDrop.ItemData.ItemType.Ammo)
			{
				return true;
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
				BetterArchery.Log("Retrieve spawn prefab '" + value.SpawnArrow + "' not found in ObjectDB.", 1);
				return true;
			}
			RetrievableArrow retrievableArrow = __instance.gameObject.AddComponent<RetrievableArrow>();
			retrievableArrow.itemPrefab = itemPrefab;
			retrievableArrow.dropAsItem = BetterArchery.ArrowAutoPickup.Value;
		}
		else if (BetterArchery.ArrowDisappearOnHit.Value)
		{
			__instance.m_hideOnHit = __instance.gameObject;
		}
		else
		{
			__instance.m_stayTTL = BetterArchery.ArrowDisappearTime.Value;
			if ((bool)__instance.GetComponentInChildren<MeshRenderer>())
			{
				__instance.GetComponentInChildren<MeshRenderer>().material.color = Color.black;
			}
		}
		return true;
	}

	internal static bool IsVanillaArrowProjectile(Projectile projectile)
	{
		return projectile.name.Contains("bow_projectile") || projectile.name.Contains("arbalest_projectile");
	}
}
