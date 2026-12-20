using HarmonyLib;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Humanoid), "StartAttack")]
public static class Throwable_Humanoid_StartAttack_Patch
{
	public static bool Prefix(Humanoid __instance, ref bool __result, bool secondaryAttack)
	{
		if (!secondaryAttack)
		{
			return true;
		}
		__instance.ClearActionQueue();
		if ((__instance.InAttack() && !__instance.HaveQueuedChain()) || __instance.InDodge() || !__instance.CanMove() || __instance.IsKnockedBack() || __instance.IsStaggering() || __instance.InMinorAction())
		{
			return true;
		}
		ItemDrop.ItemData currentWeapon = __instance.GetCurrentWeapon();
		if (currentWeapon == null || currentWeapon.m_dropPrefab == null)
		{
			return true;
		}
		if (!currentWeapon.IsMagic() || !currentWeapon.GetMagicItem().HasEffect(MagicEffectType.Throwable, checkHealthCritical: false, includeSocketed: true) || currentWeapon.m_shared.m_tamedOnly)
		{
			return true;
		}
		GameObject gameObject = ObjectDB.instance?.GetItemPrefab("SpearFlint");
		if (gameObject == null)
		{
			return true;
		}
		if (__instance.m_currentAttack != null)
		{
			__instance.m_currentAttack.Stop();
			__instance.m_previousAttack = __instance.m_currentAttack;
			__instance.m_currentAttack = null;
		}
		Attack attack = gameObject.GetComponent<ItemDrop>().m_itemData.m_shared.m_secondaryAttack.Clone();
		if (!attack.Start(__instance, ((Character)__instance).m_body, ((Character)__instance).m_zanim, ((Character)__instance).m_animEvent, __instance.m_visEquipment, currentWeapon, __instance.m_previousAttack, __instance.m_timeSinceLastAttack, __instance.GetAttackDrawPercentage()))
		{
			return false;
		}
		__instance.m_currentAttack = attack;
		__instance.m_lastCombatTimer = 0f;
		__result = true;
		return false;
	}
}
