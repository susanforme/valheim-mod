using System.Linq;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch]
public static class FrostAOE
{
	[HarmonyPatch(typeof(Attack), "DoMeleeAttack")]
	public class Attack_DoMeleeAttack_Transpiler
	{
		public const string FxPrefabName = "IceSpikes";

		public static bool Prefix(Attack __instance, ref bool __state)
		{
			__state = false;
			if (__instance.m_character.IsPlayer() && __instance.m_weapon != null)
			{
				Player player = (Player)__instance.m_character;
				HitData.DamageTypes? damageTypes = __instance.GetWeapon()?.GetDamage();
				if (player.HasActiveMagicEffect(MagicEffectType.FrostDamageAOE, out var _) && damageTypes.HasValue && damageTypes.Value.m_frost > 0f)
				{
					__state = true;
					__instance.m_triggerEffect.m_effectPrefabs = __instance.m_triggerEffect.m_effectPrefabs.AddItem(new EffectList.EffectData
					{
						m_prefab = EpicLoot.LoadAsset<GameObject>("IceSpikes"),
						m_enabled = true
					}).ToArray();
					GameObject original = EpicLoot.LoadAsset<GameObject>("IceSpikesCollider");
					Transform transform = player.transform;
					Transform attackOrigin = __instance.GetAttackOrigin();
					Vector3 position = attackOrigin.position + Vector3.up * __instance.m_attackHeight + transform.forward * __instance.m_attackRange + transform.right * __instance.m_attackOffset;
					FrostAOEDamageController frostAOEDamageController = Object.Instantiate(original, position, transform.rotation, attackOrigin).AddComponent<FrostAOEDamageController>();
					HitData.DamageTypes damage = __instance.m_weapon.GetDamage();
					damage.Modify(__instance.m_damageMultiplier);
					damage.Modify(player.GetRandomSkillFactor(__instance.m_weapon.m_shared.m_skillType));
					damage.Modify(__instance.GetLevelDamageFactor());
					frostAOEDamageController.SetDamage(damage, player);
				}
			}
			return true;
		}

		public static void Finalizer(Attack __instance, bool __state)
		{
			if (__state)
			{
				__instance.m_triggerEffect.m_effectPrefabs = __instance.m_triggerEffect.m_effectPrefabs.Where((EffectList.EffectData x) => x.m_prefab.name != "IceSpikes").ToArray();
			}
		}
	}
}
