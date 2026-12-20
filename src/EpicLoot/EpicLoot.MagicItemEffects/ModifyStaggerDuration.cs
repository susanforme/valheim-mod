using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyStaggerDuration
{
	[HarmonyPatch(typeof(Character), "Awake")]
	public static class RegisterRpc_Character_Awake_Patch
	{
		[UsedImplicitly]
		private static void Postfix(Character __instance)
		{
			__instance.m_nview?.Register("EL_TagStaggerDuration", (long sender, float value) =>
			{
				RPC_TagStaggerDuration(__instance, value);
			});
		}
	}

	public const string ZdoKey = "el-sd";

	public const string RpcKey = "EL_TagStaggerDuration";

	private static void RPC_TagStaggerDuration(Character character, float value)
	{
		if (!(character == null) && !(character.m_nview == null) && character.m_nview.IsValid() && character.m_nview.IsOwner())
		{
			character.m_nview.GetZDO().Set("el-sd", value);
		}
	}

	public static void TagTarget(Character target, float staggerValue)
	{
		if (target == null || target.m_nview == null || !target.m_nview.IsValid())
		{
			return;
		}
		ZDO zDO = target.m_nview.GetZDO();
		float num = zDO.GetFloat("el-sd", 1f);
		if (!Mathf.Approximately(num, staggerValue) && (!(staggerValue <= 1f) || !(num <= 1f)))
		{
			if (target.m_nview.IsOwner())
			{
				zDO.Set("el-sd", staggerValue);
				return;
			}
			target.m_nview.InvokeRPC("EL_TagStaggerDuration", staggerValue);
		}
	}
}
