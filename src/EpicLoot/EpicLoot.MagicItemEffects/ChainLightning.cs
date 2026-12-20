using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public class ChainLightning
{
	public sealed class ChainStrike : MonoBehaviour
	{
	}

	[HarmonyPatch(typeof(Aoe), "CustomFixedUpdate")]
	private static class Aoe_CustomFixedUpdate_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Aoe __instance)
		{
			if (!(__instance.m_chainStartChance <= 0f) && !(__instance.m_chainDelay < 0f) && !(__instance.m_chainChance <= 0f) && __instance.m_chainStartChance != __instance.m_chainChance && __instance.TryGetComponent<ChainStrike>(out var _))
			{
				__instance.m_chainStartChance = __instance.m_chainChance;
			}
		}
	}

	public static void OnDamageDealt(Character __instance, HitData hit, Character attacker)
	{
		if (attacker == null || !attacker.IsPlayer())
		{
			return;
		}
		Player player = attacker as Player;
		ItemDrop.ItemData activeWeapon = MagicEffectsHelper.GetActiveWeapon(player);
		if (activeWeapon == null)
		{
			return;
		}
		MagicItem magicItem = activeWeapon.GetMagicItem();
		if (magicItem != null && magicItem.HasEffect("ChainLightning", checkHealthCritical: false, includeSocketed: true))
		{
			float num = 0.15f;
			Skills.SkillType skill = hit.m_skill;
			if ((skill == Skills.SkillType.Swords || skill == Skills.SkillType.Clubs || skill == Skills.SkillType.Knives || skill == Skills.SkillType.Unarmed || skill == Skills.SkillType.Axes || skill == Skills.SkillType.Polearms || skill == Skills.SkillType.Spears || skill == Skills.SkillType.Bows || skill == Skills.SkillType.Crossbows || skill == Skills.SkillType.ElementalMagic || skill == Skills.SkillType.BloodMagic) && Random.value <= num)
			{
				TriggerChainLightningEffect(__instance, player);
			}
		}
	}

	private static void TriggerChainLightningEffect(Character target, Player player)
	{
		GameObject prefab = ZNetScene.instance.GetPrefab("ChainLightning");
		if (!(prefab == null))
		{
			GameObject gameObject = Object.Instantiate(prefab, target.transform.position, Quaternion.identity);
			HitSource.MarkBonusSource(gameObject);
			gameObject.AddComponent<ChainStrike>();
			Aoe component = gameObject.GetComponent<Aoe>();
			if (component != null)
			{
				component.m_chainChance = 0.8f;
				component.m_chainStartChanceFalloff = 0.8f;
				component.m_owner = player;
				component.m_damage.m_lightning *= player.GetTotalActiveMagicEffectValue(MagicEffectType.ChainLightning, 0.01f);
			}
		}
	}
}
