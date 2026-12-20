using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class Paralyze
{
	[HarmonyPatch(typeof(Character), "Awake")]
	private static class AddRpc_Character_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance)
		{
			__instance.m_nview?.Register("epic loot paralyze", (long sender, float duration) =>
			{
				RPC_Paralyze(__instance, duration);
			});
		}
	}

	private const string RpcKey = "epic loot paralyze";

	private const string SeName = "EL_Paralyze";

	private static SE_Paralyzed _prototype;

	public static void OnDamaged(Character __instance, HitData hit, Character attacker)
	{
		if (hit == null || __instance == null || __instance.m_nview == null || !__instance.m_nview.IsValid() || attacker != Player.m_localPlayer || (double)hit.m_damage.EpicLootGetTotalDamage() <= 0.0)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer.HasActiveMagicEffect(MagicEffectType.Paralyze, out var effectValue))
		{
			float num = effectValue;
			if (Attack_Patch.ActiveAttack != null)
			{
				num = MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(localPlayer, Attack_Patch.ActiveAttack.m_weapon, MagicEffectType.Paralyze);
			}
			if (!(num <= 0f))
			{
				__instance.m_nview.InvokeRPC("epic loot paralyze", num);
			}
		}
	}

	private static void RPC_Paralyze(Character character, float duration)
	{
		if (!(character == null) && character.m_seman != null && !(duration <= 0f) && !(character.m_nview == null) && character.m_nview.IsOwner())
		{
			SE_Paralyzed orCreatePrototype = GetOrCreatePrototype();
			if (character.m_seman.GetStatusEffect(orCreatePrototype.NameHash()) is SE_Paralyzed sE_Paralyzed)
			{
				sE_Paralyzed.Setup(duration);
			}
			else if (character.m_seman.AddStatusEffect(orCreatePrototype, resetTime: false, 0, 0f, -1) is SE_Paralyzed sE_Paralyzed2)
			{
				sE_Paralyzed2.Setup(duration);
			}
		}
	}

	private static SE_Paralyzed GetOrCreatePrototype()
	{
		if (_prototype != null)
		{
			return _prototype;
		}
		SE_Paralyzed sE_Paralyzed = ScriptableObject.CreateInstance<SE_Paralyzed>();
		sE_Paralyzed.name = "EL_Paralyze";
		sE_Paralyzed.m_name = "$mod_epicloot_paralyzed";
		_prototype = sE_Paralyzed;
		return _prototype;
	}
}
