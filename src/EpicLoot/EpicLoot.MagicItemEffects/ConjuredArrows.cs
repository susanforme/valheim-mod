using System;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ConjuredArrows
{
	[HarmonyPatch(typeof(Attack), "HaveAmmo")]
	private static class Attack_HaveAmmo_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
		{
			if (!IsConjuring(character, weapon))
			{
				return true;
			}
			__result = character.TryUseEitr(GetShotCost(character, weapon));
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "EquipAmmoItem")]
	private static class Attack_EquipAmmoItem_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
		{
			if (!IsConjuring(character, weapon))
			{
				return true;
			}
			__result = true;
			return false;
		}
	}

	[HarmonyPatch(typeof(Attack), "UseAmmo")]
	private static class Attack_UseAmmo_Patch
	{
		[HarmonyPrefix]
		private static bool Prefix(Attack __instance, ref ItemDrop.ItemData ammoItem, ref bool __result)
		{
			if (!IsConjuring(__instance.m_character, __instance.m_weapon))
			{
				return true;
			}
			ammoItem = _ammo.Clone();
			__instance.m_ammoItem = ammoItem;
			MultiShot.IsTripleShotActive = false;
			MultiShot.ShotProjectiles = 0;
			__result = true;
			return false;
		}
	}

	[HarmonyPriority(500)]
	[HarmonyPatch(typeof(Attack), "GetAttackEitr", new Type[]
	{
		typeof(Character),
		typeof(ItemDrop.ItemData)
	})]
	private static class Attack_GetAttackEitr_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(Character character, ItemDrop.ItemData weapon, ref float __result)
		{
			if (IsConjuring(character, weapon))
			{
				__result += GetBaseShotCost(character);
			}
		}
	}

	[HarmonyPatch(typeof(ItemDrop.ItemData), "GetDamage", new Type[]
	{
		typeof(int),
		typeof(float)
	})]
	private static class ItemData_GetDamage_Patch
	{
		[HarmonyPostfix]
		private static void Postfix(ItemDrop.ItemData __instance, ref HitData.DamageTypes __result)
		{
			if (_ammo != null && __instance.m_shared == _ammo.m_shared)
			{
				__result = new HitData.DamageTypes
				{
					m_frost = GetFrostDamage()
				};
			}
		}
	}

	public const float DefaultEitrCost = 8f;

	private const string EitrCostKey = "EitrCost";

	private const float SkillCostReduction = 0.33f;

	private const string SourceArrow = "ArrowFrost";

	public const string ProjectileName = "EL_ConjuredArrow_projectile";

	private const string ArrowName = "$mod_epicloot_conjuredarrow";

	private const float EmissionBoost = 5f;

	private static readonly Color FallbackEmission = new Color(0.3f, 0.8f, 1f);

	private static GameObject _container;

	private static GameObject _projectile;

	private static ItemDrop.ItemData _ammo;

	private static bool _missingLogged;

	private static float EitrCost => Mathf.Max(0f, EffectConfig.Get(MagicEffectType.ConjuredArrows, "EitrCost", 8f));

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.ConjuredArrows, (float value) => new object[2] { value, EitrCost });
	}

	public static void RegisterPrefabs()
	{
		ZNetScene instance = ZNetScene.instance;
		if (!(instance == null) && BuildTemplates(instance))
		{
			if (!instance.m_prefabs.Contains(_projectile))
			{
				instance.m_prefabs.Add(_projectile);
			}
			instance.m_namedPrefabs["EL_ConjuredArrow_projectile".GetStableHashCode()] = _projectile;
		}
	}

	private static bool BuildTemplates(ZNetScene zns)
	{
		if (_projectile != null && _ammo != null)
		{
			return true;
		}
		GameObject prefab = zns.GetPrefab("ArrowFrost");
		ItemDrop itemDrop = ((prefab != null) ? prefab.GetComponent<ItemDrop>() : null);
		GameObject gameObject = ((itemDrop != null) ? itemDrop.m_itemData.m_shared.m_attack.m_attackProjectile : null);
		if (gameObject == null)
		{
			if (!_missingLogged)
			{
				_missingLogged = true;
				EpicLoot.LogWarning("ConjuredArrows: could not find the 'ArrowFrost' projectile; bows keep using real arrows.");
			}
			return false;
		}
		if (_container == null)
		{
			_container = new GameObject("EL_ConjuredArrowContainer");
			_container.SetActive(value: false);
			UnityEngine.Object.DontDestroyOnLoad(_container);
		}
		_projectile = UnityEngine.Object.Instantiate(gameObject, _container.transform);
		_projectile.name = "EL_ConjuredArrow_projectile";
		Brighten(_projectile);
		GameObject gameObject2 = UnityEngine.Object.Instantiate(prefab, _container.transform);
		gameObject2.name = "EL_ConjuredArrow";
		_ammo = gameObject2.GetComponent<ItemDrop>().m_itemData;
		_ammo.m_shared.m_name = "$mod_epicloot_conjuredarrow";
		_ammo.m_shared.m_damages = default;
		_ammo.m_shared.m_damagesPerLevel = default;
		_ammo.m_shared.m_attack.m_attackProjectile = _projectile;
		_ammo.m_dropPrefab = null;
		_ammo.m_stack = 1;
		return true;
	}

	private static void Brighten(GameObject projectile)
	{
		MeshRenderer[] componentsInChildren = projectile.GetComponentsInChildren<MeshRenderer>(includeInactive: true);
		foreach (MeshRenderer meshRenderer in componentsInChildren)
		{
			Material[] sharedMaterials = meshRenderer.sharedMaterials;
			for (int j = 0; j < sharedMaterials.Length; j++)
			{
				if (!(sharedMaterials[j] == null) && sharedMaterials[j].HasProperty("_EmissionColor"))
				{
					Material material = new Material(sharedMaterials[j])
					{
						name = sharedMaterials[j].name + "_conjured"
					};
					Color color = material.GetColor("_EmissionColor");
					if (color.maxColorComponent <= 0.01f)
					{
						color = FallbackEmission;
					}
					material.EnableKeyword("_EMISSION");
					material.SetColor("_EmissionColor", color * 5f);
					sharedMaterials[j] = material;
				}
			}
			meshRenderer.sharedMaterials = sharedMaterials;
		}
	}

	private static bool IsConjuring(Character character, ItemDrop.ItemData weapon)
	{
		float effectValue;
		if (_ammo != null && character != null && character == Player.m_localPlayer && ElementalArchery.IsDrawnBow(weapon))
		{
			return Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ConjuredArrows, out effectValue);
		}
		return false;
	}

	private static float GetBaseShotCost(Character character)
	{
		return EitrCost * (1f - 0.33f * character.GetSkillFactor(Skills.SkillType.ElementalMagic));
	}

	public static float GetShotCost(Character character, ItemDrop.ItemData weapon)
	{
		return weapon.m_shared.m_attack.GetAttackEitr(character, weapon);
	}

	public static bool TryGetShotCost(ItemDrop.ItemData weapon, out float cost)
	{
		cost = 0f;
		if (!IsConjuring(Player.m_localPlayer, weapon))
		{
			return false;
		}
		cost = GetShotCost(Player.m_localPlayer, weapon);
		return true;
	}

	private static float GetFrostDamage()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || !localPlayer.HasActiveMagicEffect(MagicEffectType.ConjuredArrows, out var effectValue))
		{
			return 0f;
		}
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(localPlayer);
		if (!ElementalArchery.IsDrawnBow(activeWeapon))
		{
			return 0f;
		}
		return activeWeapon.GetDamage().EpicLootGetTotalDamage() * effectValue / 100f;
	}
}
