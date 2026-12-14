// Adapted from Meldurson, LetMeTameYou 0.1.1.
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Domestication;

[HarmonyPatch]
internal class SpawnedHostilePatches
{
	private static void SetTamedAttacks(Character character)
	{
		Humanoid humanoid = character as Humanoid;
		if (!TameModule.Active || !humanoid || humanoid is Player || !TameModule.Rules.ContainsKey(Utils.GetPrefabName(character.name)))
		{
			return;
		}
		Inventory inventory = humanoid.m_inventory;
		if (inventory == null)
		{
			return;
		}
		if (inventory.NrOfItems() > 0)
		{
			for (int num = inventory.m_inventory.Count - 1; num >= 0; num--)
			{
				if (!(inventory.m_inventory[num].m_dropPrefab == null) && TameManager.TamedAttackVariants.TryGetValue(inventory.m_inventory[num].m_dropPrefab.name, out var value))
				{
					inventory.RemoveItem(num);
					inventory.AddItem(value, 1);
				}
			}
			return;
		}
		if (humanoid.m_defaultItems == null) return;
		for (int i = 0; i < humanoid.m_defaultItems.Length; i++)
		{
			if (humanoid.m_defaultItems[i] && TameManager.TamedAttackVariants.TryGetValue(humanoid.m_defaultItems[i].name, out var value2))
			{
				humanoid.m_defaultItems[i] = value2;
			}
		}
	}

	public static void findTamedAttackVariants(Humanoid humanoid)
	{
		if (humanoid.m_defaultItems == null)
		{
			return;
		}
		int num = humanoid.m_defaultItems.Length;
		for (int i = 0; i < num; i++)
		{
			if (!humanoid.m_defaultItems[i] || TameManager.TamedAttackVariants.ContainsKey(humanoid.m_defaultItems[i].name))
			{
				continue;
			}
			Transform transform = TameManager.Root.transform;
			bool flag = false;
			bool flag2 = false;
			ItemDrop component = humanoid.m_defaultItems[i].GetComponent<ItemDrop>();

			GameObject copy = null;
			if ((bool)component)
			{
				GameObject attackProjectile = component.m_itemData?.m_shared?.m_attack?.m_attackProjectile;
				if ((bool)attackProjectile)
				{
					GameObject copy2 = null;
					if (attackProjectile.TryGetComponent<Projectile>(out var component2))
					{
						GameObject spawnOnHit = component2.m_spawnOnHit;
						if ((bool)spawnOnHit)
						{
							GameObject[] newSpawnPref = null;
							if (spawnOnHit.TryGetComponent<SpawnAbility>(out var component3))
							{
								flag |= findTamedAttackinSpawnAbility(component3, ref newSpawnPref, transform);
							}
							if (flag && SaveAttackPart(spawnOnHit, ref copy2, transform))
							{
								copy2.GetComponent<SpawnAbility>().m_spawnPrefab = newSpawnPref;
							}
						}
						if (flag && (SaveAttackPart(attackProjectile, ref copy, transform) || flag2))
						{
							copy.GetComponent<Projectile>().m_spawnOnHit = copy2;
						}
					}
					GameObject[] newSpawnPref2 = null;
					if (attackProjectile.TryGetComponent<SpawnAbility>(out var component4))
					{
						flag2 |= findTamedAttackinSpawnAbility(component4, ref newSpawnPref2, transform);
					}
					if (flag2 && (SaveAttackPart(attackProjectile, ref copy, transform) || flag))
					{
						copy.GetComponent<SpawnAbility>().m_spawnPrefab = newSpawnPref2;
					}
				}
			}
			if (flag || flag2)
			{
				GameObject gameObject = Object.Instantiate(humanoid.m_defaultItems[i], transform);
				gameObject.name = gameObject.name.Replace("(Clone)", "_tamed");
				ItemDrop component5 = gameObject.GetComponent<ItemDrop>();
				component5.m_itemData.m_shared.m_attack.m_attackProjectile = copy;
				component5.m_itemData.m_dropPrefab = gameObject;

				Utils.addItemToODB(gameObject, ObjectDB.instance);
				int stableHashCode = gameObject.name.GetStableHashCode();
				if (!ObjectDB.instance.m_itemByHash.ContainsKey(stableHashCode))
				{
					ObjectDB.instance.m_items.Add(gameObject);
					ObjectDB.instance.m_itemByHash.Add(stableHashCode, gameObject);
				}
				TameManager.TamedAttackVariants.Add(humanoid.m_defaultItems[i].name, gameObject);
			}
		}
	}

	public static bool findTamedAttackinSpawnAbility(SpawnAbility spawnAbility, ref GameObject[] newSpawnPref, Transform base_go)
	{
		bool result = false;
		GameObject[] spawnPrefab = spawnAbility.m_spawnPrefab;
		newSpawnPref = new GameObject[spawnPrefab.Length];
		for (int i = 0; i < spawnPrefab.Length; i++)
		{
			if (!spawnPrefab[i] || !spawnPrefab[i].GetComponent<Character>())
			{
				newSpawnPref[i] = spawnPrefab[i];
				continue;
			}
			if (SaveAttackPart(spawnPrefab[i], ref newSpawnPref[i], base_go))
			{
				ZDOChanger zDOChanger = newSpawnPref[i].AddComponent<ZDOChanger>();
				zDOChanger.newName = newSpawnPref[i].name.Replace("_tamed", "");
				if (!newSpawnPref[i].TryGetComponent<Tameable>(out var component))
				{
					component = newSpawnPref[i].AddComponent<Tameable>();
				}
				component.m_startsTamed = true;
			}
			result = true;
		}
		return result;
	}

	public static bool SaveAttackPart(GameObject go, ref GameObject copy, Transform base_go)
	{
		string text = go.name.Replace("(Clone)", "") + "_tamed";
		int stableHashCode = text.GetStableHashCode();
		if (ZNetScene.instance.m_namedPrefabs.ContainsKey(stableHashCode))
		{
			copy = ZNetScene.instance.GetPrefab(stableHashCode);
			return false;
		}
		copy = Object.Instantiate(go, base_go);
		copy.name = text;
		Utils.addToZNS(copy);

		return true;
	}

	[HarmonyPostfix]
	[HarmonyPatch(typeof(Character), "Awake")]
	private static void CharacterSetTamedPostfix(Character __instance)
	{
		if (__instance.m_tamed)
		{
			SetTamedAttacks(__instance);
		}
	}

	[HarmonyPatch(typeof(Character), "SetTamed")]
	[HarmonyPostfix]
	private static void CharacterSetTamedPostfix(Character __instance, bool tamed)
	{
		if (tamed)
		{
			SetTamedAttacks(__instance);
		}
	}
	}
