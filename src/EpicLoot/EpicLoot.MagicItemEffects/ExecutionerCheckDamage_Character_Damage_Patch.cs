using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;

namespace EpicLoot.MagicItemEffects;

public class ExecutionerCheckDamage_Character_Damage_Patch
{
	public static float? ExecutionerMultiplier;

	private static readonly HashSet<ZDOID> _executedTargets = new HashSet<ZDOID>();

	public static void ModifyOutgoingHit(Character __instance, HitData hit)
	{
		if (__instance == null || hit == null || hit.GetAttacker() != Player.m_localPlayer)
		{
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		ZDOID zDOID = __instance.GetZDOID();
		if (!zDOID.IsNone() && _executedTargets.Contains(zDOID))
		{
			return;
		}
		float num = ExecutionerMultiplier ?? ReadExecutionerValue(localPlayer);
		if (num <= 1f || !(__instance.GetHealth() / __instance.GetMaxHealth() < 0.2f))
		{
			return;
		}
		hit.m_damage.Modify(num);
		if (!zDOID.IsNone())
		{
			if (_executedTargets.Count > 1024)
			{
				_executedTargets.Clear();
			}
			_executedTargets.Add(zDOID);
		}
	}

	public static float ReadExecutionerValue(Player player)
	{
		float num = ((Attack_Patch.ActiveAttack == null) ? player.GetTotalActiveMagicEffectValue(MagicEffectType.Executioner, 0.01f) : MagicEffectsHelper.GetTotalActiveMagicEffectValueForWeapon(player, Attack_Patch.ActiveAttack.m_weapon, MagicEffectType.Executioner, 0.01f));
		return 1f + num;
	}
}
