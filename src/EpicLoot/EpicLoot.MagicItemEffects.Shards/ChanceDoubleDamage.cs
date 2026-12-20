using System.Collections.Generic;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ChanceDoubleDamage
{
	public const float DefaultDamageMultiplier = 2f;

	private const string DamageMultiplierKey = "DamageMultiplier";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "DamageMultiplier", 2f } };

	private static GameObject effect = null;

	private static float GetDamageMultiplier()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.ChanceDoubleDamage, "DamageMultiplier", 2f));
	}

	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (!(attacker is Player player) || player != Player.m_localPlayer)
		{
			return;
		}
		MagicItem magicItem = MagicEffectsHelper.GetActiveWeapon(player)?.GetMagicItem();
		if (magicItem == null || !magicItem.HasEffect(MagicEffectType.ChanceDoubleDamage, checkHealthCritical: false, includeSocketed: true))
		{
			return;
		}
		float totalEffectValue = magicItem.GetTotalEffectValue(MagicEffectType.ChanceDoubleDamage, 0.01f);
		if (totalEffectValue > 0f && Random.value < totalEffectValue)
		{
			if (effect == null)
			{
				effect = PrefabManager.Instance.GetPrefab("sfx_archery_target_hit");
			}
			if (effect != null)
			{
				Object.Instantiate(effect, hit.m_point, Quaternion.identity);
			}
			DamageText.instance.ShowText(DamageText.TextType.Bonus, hit.m_point, $"+{Mathf.RoundToInt(hit.m_damage.EpicLootGetTotalDamage())}", player: true);
			hit.m_damage.Modify(GetDamageMultiplier());
		}
	}
}
