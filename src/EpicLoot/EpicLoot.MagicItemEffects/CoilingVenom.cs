using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class CoilingVenom
{
	[HarmonyPatch(typeof(Character), "Awake")]
	private static class RegisterRpc_Character_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance)
		{
			__instance.m_nview?.Register("EL_CoilVenom", (long sender, ZDOID attacker, float doomThreshold) =>
			{
				RPC_CoilVenom(__instance, attacker, doomThreshold);
			});
		}
	}

	[HarmonyPatch(typeof(Character), "GetDamageModifiers")]
	private static class Character_GetDamageModifiers_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance, ref HitData.DamageModifiers __result)
		{
			if (CoiledVenom.Count != 0 && __instance.TryGetComponent<CoiledVenom>(out var component) && component.Armed)
			{
				HitData.DamageModifier poison = __result.m_poison;
				if (poison == HitData.DamageModifier.Resistant || poison == HitData.DamageModifier.VeryResistant || poison == HitData.DamageModifier.SlightlyResistant)
				{
					__result.m_poison = HitData.DamageModifier.Normal;
				}
			}
		}
	}

	[HarmonyPatch(typeof(Character), "AddPoisonDamage")]
	private static class Character_AddPoisonDamage_Patch
	{
		[UsedImplicitly]
		private static bool Prefix(Character __instance, ref float damage)
		{
			if (CoiledVenom.Count == 0 || damage <= 0f || !__instance.TryGetComponent<CoiledVenom>(out var component))
			{
				return true;
			}
			if (component.Doomed)
			{
				return false;
			}
			if (!component.Armed)
			{
				return true;
			}
			component.Armed = false;
			component.Added = damage;
			if (__instance.GetSEMan().GetStatusEffect(SEMan.s_statusEffectPoison) is SE_Poison sE_Poison)
			{
				component.Carried = Mathf.Max(0f, sE_Poison.m_damageLeft);
				damage += component.Carried;
			}
			return true;
		}
	}

	private const string RpcKey = "EL_CoilVenom";

	public static void ModifyWeaponDamage(ref HitData.DamageTypes damage)
	{
		float num = Mathf.Clamp01(Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.CoilingVenom, 0.01f));
		if (!(num <= 0f))
		{
			float num2 = damage.m_blunt + damage.m_slash + damage.m_pierce;
			if (!(num2 <= 0f))
			{
				damage.m_poison += num2 * num;
				DamageConversionHelper.RemovePhysicalShare(ref damage, num);
			}
		}
	}

	public static void TagOutgoingHit(Character victim, HitData hit, Character attacker)
	{
		if (hit.m_damage.m_poison <= 0f || attacker == null || attacker != Player.m_localPlayer)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer.HasActiveMagicEffect(MagicEffectType.CoilingVenom, out var _) && !(victim == null) && !victim.IsPlayer() && !victim.IsTamed() && !(victim.m_nview == null) && victim.m_nview.IsValid())
		{
			localPlayer.HasActiveMagicEffect(MagicEffectType.NineSteps, out var effectValue2);
			if (EpicLoot.IsLogEnabled(LogLevel.Info))
			{
				EpicLoot.Log($"[NineSteps] Tagged {Utils.GetPrefabName(victim.gameObject)}: {hit.m_damage.m_poison:0.##} poison outgoing, " + ((effectValue2 > 0f) ? $"doom threshold {effectValue2:0.#}%" : "Nine Steps not active"));
			}
			victim.m_nview.InvokeRPC("EL_CoilVenom", localPlayer.GetZDOID(), effectValue2);
		}
	}

	private static void RPC_CoilVenom(Character character, ZDOID attacker, float doomThreshold)
	{
		if (!(character == null) && !character.IsPlayer() && !(character.m_nview == null) && character.m_nview.IsValid() && character.m_nview.IsOwner())
		{
			if (!character.TryGetComponent<CoiledVenom>(out var component))
			{
				component = character.gameObject.AddComponent<CoiledVenom>();
			}
			component.Attacker = attacker;
			component.DoomThreshold = NineSteps.ClampThreshold(doomThreshold);
			component.Tagged = true;
		}
	}

	public static void OnIncomingHit(Character victim, HitData hit, Character attacker)
	{
		if (CoiledVenom.Count != 0 && victim.TryGetComponent<CoiledVenom>(out var component))
		{
			component.Armed = false;
			component.Added = 0f;
			component.Carried = 0f;
			if (component.Tagged && attacker != null && attacker.GetZDOID() == component.Attacker)
			{
				component.Tagged = false;
				component.Armed = hit.m_damage.m_poison > 0f;
			}
		}
	}

	public static void OnDamageTaken(Character victim)
	{
		if (CoiledVenom.Count != 0 && victim.TryGetComponent<CoiledVenom>(out var component))
		{
			bool armed = component.Armed;
			component.Armed = false;
			NineSteps.Evaluate(victim, component, armed);
		}
	}
}
