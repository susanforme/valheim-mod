using EpicLoot.General;
using EpicLoot.MagicItemEffects.Shards;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Hexen
{
	public const float DefaultScale = 0.6f;

	public const float DefaultMinEitr = 10f;

	public const float DefaultWeaponDamage = 150f;

	public const float DefaultMinDamage = 50f;

	public const float DefaultMaxDamage = 300f;

	public const float DefaultAttackEitr = 15f;

	public const float DefaultAttackStamina = 5f;

	private const float EitrCostExponent = 0.4f;

	private const string ScaleKey = "Scale";

	private const string MinEitrKey = "MinEitr";

	private const string WeaponDamageKey = "WeaponDamage";

	private const string MinDamageKey = "MinDamage";

	private const string MaxDamageKey = "MaxDamage";

	private const string AttackEitrKey = "AttackEitr";

	private const string AttackStaminaKey = "AttackStamina";

	public static float Scale => EffectConfig.GetClamped(MagicEffectType.Hexen, "Scale", 0.6f, 0.2f, 1.5f);

	public static float MinEitr => EffectConfig.GetClamped(MagicEffectType.Hexen, "MinEitr", 10f, 1f, 1000f);

	public static float WeaponDamage => EffectConfig.GetClamped(MagicEffectType.Hexen, "WeaponDamage", 150f, 1f, 100000f);

	public static float MinDamage => EffectConfig.GetClamped(MagicEffectType.Hexen, "MinDamage", 50f, 0f, 10000f);

	public static float MaxDamage => Mathf.Max(MinDamage, EffectConfig.GetClamped(MagicEffectType.Hexen, "MaxDamage", 300f, 0f, 10000f));

	public static float AttackEitr => EffectConfig.GetClamped(MagicEffectType.Hexen, "AttackEitr", 15f, 0f, 1000f);

	public static float AttackStamina => EffectConfig.GetClamped(MagicEffectType.Hexen, "AttackStamina", 5f, 0f, 1000f);

	public static float FallbackDrain => MagicItemEffectDefinitions.Get(MagicEffectType.Hexen)?.GetValuesForRarity(ItemRarity.Legendary)?.MinValue ?? 3f;

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.Hexen, (float value) => new object[6] { value, MinEitr, MinDamage, MaxDamage, AttackEitr, AttackStamina });
		MagicItem.RegisterLiveReadout(MagicEffectType.Hexen, "$mod_epicloot_me_hexen_readout", (float _) => (!(Player.m_localPlayer == null)) ? new object[1] { DamageScale(Player.m_localPlayer) * 100f } : null);
	}

	public static float DamageScale(Player player)
	{
		ItemDrop.ItemData itemData = HeldWeapon(player);
		float num = 0f;
		if (itemData != null)
		{
			num = itemData.GetDamage().EpicLootGetTotalDamage();
			Attack attack = itemData.m_shared.m_attack;
			if (attack.m_attackType == Attack.AttackType.Projectile)
			{
				num *= (float)Mathf.Max(1, attack.m_projectiles);
			}
		}
		return Mathf.Clamp(num / WeaponDamage, MinDamage * 0.01f, MaxDamage * 0.01f);
	}

	public static float EitrCostScale(float damageScale)
	{
		return Mathf.Pow(damageScale, 0.4f);
	}

	public static float FlightDrainShare(Player player)
	{
		return Mathf.Max(ModifyAttackCosts.GetEffectPercentage(player.GetTotalActiveMagicEffectValue(MagicEffectType.ModifyAttackEitrUse, 0.01f)) * ReduceEitrCost.GetCostShare(player), ModifyAttackCosts.CostFloor);
	}

	public static ItemDrop.ItemData HeldWeapon(Player player)
	{
		ItemDrop.ItemData rightItem = ((Humanoid)player).m_rightItem;
		if (rightItem != null && rightItem.IsWeapon())
		{
			return rightItem;
		}
		ItemDrop.ItemData leftItem = ((Humanoid)player).m_leftItem;
		if (leftItem == null || !leftItem.IsWeapon() || leftItem.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Torch)
		{
			return null;
		}
		return leftItem;
	}
}
