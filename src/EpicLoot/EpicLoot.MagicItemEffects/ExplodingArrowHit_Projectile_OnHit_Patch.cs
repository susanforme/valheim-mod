using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using EpicLoot.General;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using Jotunn.Managers;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Projectile), "OnHit")]
public static class ExplodingArrowHit_Projectile_OnHit_Patch
{
	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		CodeMatcher codeMatcher = new CodeMatcher(instructions);
		codeMatcher.MatchStartForward(new CodeMatch(OpCodes.Ldarg_0), new CodeMatch(OpCodes.Ldc_I4_1), new CodeMatch(OpCodes.Stfld, AccessTools.Field(typeof(Projectile), "m_didHit")));
		if (codeMatcher.IsInvalid)
		{
			EpicLoot.LogWarningForce("Explosive Arrows: could not find where Projectile.OnHit marks the hit, so arrows will not explode. Another mod may have changed that method.");
			return codeMatcher.Instructions();
		}
		codeMatcher.Advance(3).InsertAndAdvance(new CodeInstruction(OpCodes.Ldarg_2), new CodeInstruction(OpCodes.Ldarg_0), Transpilers.EmitDelegate<Action<Vector3, Projectile>>(SpawnExplosiveArrowOnHit));
		return codeMatcher.Instructions();
	}

	private static void SpawnExplosiveArrowOnHit(Vector3 hitPoint, Projectile instance)
	{
		if (!instance.m_didHit)
		{
			return;
		}
		float num = instance.m_nview.GetZDO().GetFloat("el-aw", float.NaN);
		if (float.IsNaN(num) || instance.m_owner == null)
		{
			return;
		}
		GameObject prefab = PrefabManager.Instance.GetPrefab("EL_ExplosiveArrow");
		if (prefab == null)
		{
			EpicLoot.LogError("Cannot find Explosive Arrow prefab! Magic Effect will not work as expected.");
			return;
		}
		GameObject gameObject = UnityEngine.Object.Instantiate(prefab, hitPoint, Quaternion.identity);
		Aoe component = gameObject.GetComponent<Aoe>();
		if (component == null)
		{
			EpicLoot.LogError("Cannot find Explosive Arrow Aoe! Magic Effect will not work as expected.");
			return;
		}
		component.m_owner = instance.m_owner;
		component.m_hitSame = (component.m_hitFriendly = instance.m_owner.IsPVPEnabled());
		HitSource.MarkBonusSource(gameObject);
		float fire = num * instance.m_damage.EpicLootGetTotalDamage();
		component.m_damage.m_fire = fire;
	}
}
