using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class ChanceToCritOnHit
{
	public const float DefaultDamageMultiplier = 2f;

	private const string DamageMultiplierKey = "DamageMultiplier";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "DamageMultiplier", 2f } };

	private static GameObject effect;

	private static float GetDamageMultiplier()
	{
		return Mathf.Max(1f, EffectConfig.Get(MagicEffectType.ChanceToCritOnHit, "DamageMultiplier", 2f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.ChanceToCritOnHit, (float value) => new object[2]
		{
			value,
			GetDamageMultiplier()
		});
	}

	public static void ModifyOutgoingHit(HitData hit, Character attacker)
	{
		if (hit == null || attacker != Player.m_localPlayer)
		{
			return;
		}
		float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.ChanceToCritOnHit, 0.01f);
		if (totalActiveMagicEffectValue > 0f && Random.value < totalActiveMagicEffectValue)
		{
			hit.m_damage.Modify(GetDamageMultiplier());
			if (effect == null)
			{
				effect = PrefabManager.Instance.GetPrefab("sfx_stonegolem_hurt");
			}
			if (effect != null)
			{
				Object.Instantiate(effect, Player.m_localPlayer.transform.position, Quaternion.identity);
			}
		}
	}
}
