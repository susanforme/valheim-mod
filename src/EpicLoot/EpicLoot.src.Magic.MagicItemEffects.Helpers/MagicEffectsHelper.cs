using System.Collections.Generic;
using System.Linq;
using EpicLoot.General;
using UnityEngine;

namespace EpicLoot.src.Magic.MagicItemEffects.Helpers;

public static class MagicEffectsHelper
{
	private static readonly Dictionary<string, string> _setEffectCacheKeys = new Dictionary<string, string>();

	public static float GetTotalActiveMagicEffectValue(Player player, ItemDrop.ItemData itemData, string effectType, float scale = 1f)
	{
		return GetTotalActiveMagicEffectValue(player, itemData.GetMagicItem(), effectType, scale);
	}

	public static float GetTotalActiveMagicEffectValue(Player player, MagicItem magicItem, string effectType, float scale = 1f)
	{
		if (player != null)
		{
			return player.GetTotalActiveMagicEffectValue(effectType, scale);
		}
		return magicItem?.GetTotalEffectValue(effectType, scale) ?? 0f;
	}

	private static bool IsWeapon(ItemDrop.ItemData itemData)
	{
		if (itemData == null)
		{
			return false;
		}
		ItemDrop.ItemData.ItemType itemType = itemData.m_shared.m_itemType;
		if ((uint)(itemType - 3) <= 1u || (uint)(itemType - 14) <= 1u || itemType == ItemDrop.ItemData.ItemType.TwoHandedWeaponLeft)
		{
			return true;
		}
		return false;
	}

	private static ItemDrop.ItemData GetIgnoreWeapon(Player player, ItemDrop.ItemData equippedWeapon)
	{
		if (((Humanoid)player).m_rightItem == equippedWeapon && IsWeapon(((Humanoid)player).m_leftItem))
		{
			return ((Humanoid)player).m_leftItem;
		}
		if (((Humanoid)player).m_leftItem == equippedWeapon && IsWeapon(((Humanoid)player).m_rightItem))
		{
			return ((Humanoid)player).m_rightItem;
		}
		return null;
	}

	public static float GetTotalActiveMagicEffectValueForWeapon(Player player, ItemDrop.ItemData itemData, string effectType, float scale = 1f)
	{
		if (player != null)
		{
			if (itemData != null && !player.IsItemEquiped(itemData))
			{
				if (itemData != HitSource.FiringWeapon)
				{
					return player.GetTotalActiveMagicEffectValue(effectType, scale) + GetStandInAdjustment(player, itemData, effectType, scale);
				}
				return player.GetTotalActiveMagicEffectValue(effectType, scale);
			}
			return player.GetTotalActiveMagicEffectValue(effectType, scale, GetIgnoreWeapon(player, itemData));
		}
		if (itemData.IsMagic(out var magicItem))
		{
			return magicItem.GetTotalEffectValue(effectType, scale);
		}
		return 0f;
	}

	public static float GetFiringWeaponAdjustment(Player player, string effectType, float scale)
	{
		ItemDrop.ItemData firingWeapon = HitSource.FiringWeapon;
		if (firingWeapon == null || player != Player.m_localPlayer || player.IsItemEquiped(firingWeapon))
		{
			return 0f;
		}
		return GetStandInAdjustment(player, firingWeapon, effectType, scale);
	}

	private static float GetStandInAdjustment(Player player, ItemDrop.ItemData weapon, string effectType, float scale)
	{
		float num = GetOwnEffectValue(weapon, effectType, scale);
		if (IsWeapon(((Humanoid)player).m_rightItem))
		{
			num -= GetOwnEffectValue(((Humanoid)player).m_rightItem, effectType, scale);
		}
		if (IsWeapon(((Humanoid)player).m_leftItem))
		{
			num -= GetOwnEffectValue(((Humanoid)player).m_leftItem, effectType, scale);
		}
		return num;
	}

	private static float GetOwnEffectValue(ItemDrop.ItemData item, string effectType, float scale)
	{
		if (item == null || !item.IsMagic(out var magicItem))
		{
			return 0f;
		}
		return magicItem.GetTotalEffectValue(effectType, scale);
	}

	public static bool HasActiveMagicEffect(Player player, ItemDrop.ItemData itemData, string effectType, out float effectValue)
	{
		return HasActiveMagicEffect(player, itemData.GetMagicItem(), effectType, out effectValue);
	}

	public static bool HasActiveMagicEffect(Player player, MagicItem magicItem, string effectType, out float effectValue)
	{
		effectValue = 0f;
		if (player != null)
		{
			return player.HasActiveMagicEffect(effectType, out effectValue);
		}
		return magicItem?.HasEffect(effectType, checkHealthCritical: false, includeSocketed: true) ?? false;
	}

	public static bool HasActiveMagicEffectOnWeapon(Player player, ItemDrop.ItemData itemData, string effectType, out float effectValue, float scale = 1f)
	{
		effectValue = 0f;
		if (player != null)
		{
			effectValue = GetTotalActiveMagicEffectValueForWeapon(player, itemData, effectType, scale);
			return effectValue != 0f;
		}
		if (itemData.IsMagic(out var magicItem))
		{
			effectValue = magicItem.GetTotalEffectValue(effectType, scale);
			return magicItem.HasEffect(effectType, checkHealthCritical: false, includeSocketed: true);
		}
		return false;
	}

	public static float GetTotalActiveSetEffectValue(Player player, string effectType, float scale = 1f)
	{
		if (player == null || effectType == null)
		{
			return 0f;
		}
		if (!_setEffectCacheKeys.TryGetValue(effectType, out var value))
		{
			value = "set|" + effectType;
			_setEffectCacheKeys[effectType] = value;
		}
		if (!EquipmentEffectCache.TryGetValue(player, value, out var value2))
		{
			List<MagicItemEffect> allActiveSetMagicEffects = player.GetAllActiveSetMagicEffects(effectType);
			value2 = ((allActiveSetMagicEffects.Count > 0) ? new float?(allActiveSetMagicEffects.Sum((MagicItemEffect x) => x.EffectValue)) : ((float?)null));
			EquipmentEffectCache.Store(player, value, value2);
		}
		return scale * value2.GetValueOrDefault();
	}

	public static ItemDrop.ItemData GetActiveWeapon(Player player)
	{
		ItemDrop.ItemData itemData = HitSource.FiringWeapon;
		if (itemData == null)
		{
			itemData = Attack_Patch.ActiveAttack?.m_weapon;
			if (itemData == null)
			{
				if ((object)player == null)
				{
					return null;
				}
				itemData = player.GetCurrentWeapon();
			}
		}
		return itemData;
	}

	public static void MovePlayer(Player player, Vector3 point, Quaternion? rotation = null)
	{
		if (rotation.HasValue)
		{
			player.transform.SetPositionAndRotation(point, rotation.Value);
		}
		else
		{
			player.transform.position = point;
		}
		Rigidbody body = ((Character)player).m_body;
		if (body != null)
		{
			body.position = point;
			if (rotation.HasValue)
			{
				body.rotation = rotation.Value;
			}
			body.linearVelocity = Vector3.zero;
		}
		((Character)player).m_maxAirAltitude = point.y;
		Physics.SyncTransforms();
		if (GameCamera.instance != null)
		{
			GameCamera.instance.m_playerPos = point;
		}
	}

	public static float GetCountedDamageFraction(HitData hit, float healthBeforeHit)
	{
		float num = hit.m_damage.EpicLootGetTotalDamage();
		if (!(num > 0f))
		{
			return 0f;
		}
		return Mathf.Clamp01(healthBeforeHit / num);
	}

	public static float GetCountedDamage(HitData hit, float healthBeforeHit)
	{
		return Mathf.Min(hit.m_damage.EpicLootGetTotalDamage(), Mathf.Max(0f, healthBeforeHit));
	}

	public static bool IsLethalHit(Character target, HitData hit)
	{
		if (target == null || hit == null || target.m_nview == null || !target.m_nview.IsValid())
		{
			return false;
		}
		if (target.m_nview.IsOwner())
		{
			if (!(target.GetHealth() <= 0f))
			{
				return target.IsDead();
			}
			return true;
		}
		HitData hitData = hit.Clone();
		BaseAI baseAI = target.GetBaseAI();
		Character attacker = hit.GetAttacker();
		if (baseAI != null && !baseAI.IsAlerted() && hitData.m_backstabBonus > 1f && (!ZoneSystem.instance.GetGlobalKey(GlobalKeys.PassiveMobs) || attacker == null || !baseAI.CanSeeTarget(attacker)))
		{
			hitData.ApplyModifier(hitData.m_backstabBonus);
		}
		if (!target.IsPlayer() && target.IsStaggering())
		{
			hitData.ApplyModifier(2f);
		}
		hitData.ApplyResistance(target.GetDamageModifiers(target.GetWeakSpot(hitData.m_weakSpot)), out var _);
		if (!target.IsPlayer())
		{
			if (Game.m_worldLevel > 0)
			{
				hitData.ApplyArmor(Game.m_worldLevel * Game.instance.m_worldLevelEnemyBaseAC);
			}
			hitData.ApplyModifier(Game.instance.GetDifficultyDamageScaleEnemy(target.transform.position));
			hitData.ApplyModifier(Game.m_playerDamageRate);
		}
		HitData.DamageTypes damage = hitData.m_damage;
		float num = damage.GetTotalDamage() - damage.m_fire - damage.m_poison - damage.m_spirit;
		return target.GetHealth() - num <= 0f;
	}
}
