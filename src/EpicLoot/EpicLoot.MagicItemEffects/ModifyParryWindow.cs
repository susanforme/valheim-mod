using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects;

public static class ModifyParryWindow
{
	[HarmonyPatch(typeof(Humanoid), "BlockAttack")]
	private class ModifyParryWindow_Humanoid_BlockAttack_Patch
	{
		private const float DEFAULT_VALUE = -1f;

		[UsedImplicitly]
		private static void Prefix(Humanoid __instance, ref float __state)
		{
			__state = -1f;
			if (__instance == Player.m_localPlayer && Player.m_localPlayer.HasActiveMagicEffect(MagicEffectType.ModifyParryWindow, out var effectValue))
			{
				__state = ((Humanoid)Player.m_localPlayer).m_blockTimer;
				((Humanoid)Player.m_localPlayer).m_blockTimer = GetBlockTimer(((Humanoid)Player.m_localPlayer).m_blockTimer, effectValue);
			}
		}

		[UsedImplicitly]
		private static void Postfix(Humanoid __instance, float __state)
		{
			if (__state != -1f)
			{
				((Humanoid)Player.m_localPlayer).m_blockTimer = __state;
			}
		}
	}

	public static float GetBlockTimer(float original, float effectValue)
	{
		if (original <= 0f)
		{
			return original;
		}
		return Mathf.Clamp(original - effectValue / 1000f, 0f, original);
	}

	public static bool IsParry()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null)
		{
			return false;
		}
		ItemDrop.ItemData currentBlocker = ((Humanoid)localPlayer).GetCurrentBlocker();
		if (currentBlocker != null && currentBlocker.m_shared.m_timedBlockBonus > 1f && ((Humanoid)localPlayer).m_blockTimer != -1f)
		{
			return ((Humanoid)localPlayer).m_blockTimer < 0.25f;
		}
		return false;
	}
}
