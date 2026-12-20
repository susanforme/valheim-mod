using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects.Shards;

public static class GainAdrenalineFromHarvesting
{
	[HarmonyPatch(typeof(TreeBase), "Damage")]
	private static class TreeBase_Damage_Patch
	{
		[UsedImplicitly]
		private static void Prefix(HitData hit)
		{
			OnHarvestHit(hit);
		}
	}

	[HarmonyPatch(typeof(TreeLog), "Damage")]
	private static class TreeLog_Damage_Patch
	{
		[UsedImplicitly]
		private static void Prefix(HitData hit)
		{
			OnHarvestHit(hit);
		}
	}

	[HarmonyPatch(typeof(MineRock), "Damage")]
	private static class MineRock_Damage_Patch
	{
		[UsedImplicitly]
		private static void Prefix(HitData hit)
		{
			OnHarvestHit(hit);
		}
	}

	[HarmonyPatch(typeof(MineRock5), "Damage")]
	private static class MineRock5_Damage_Patch
	{
		[UsedImplicitly]
		private static void Prefix(HitData hit)
		{
			OnHarvestHit(hit);
		}
	}

	private static void OnHarvestHit(HitData hit)
	{
		if (hit != null && !(hit.GetAttacker() != Player.m_localPlayer))
		{
			float totalActiveMagicEffectValue = Player.m_localPlayer.GetTotalActiveMagicEffectValue(MagicEffectType.GainAdrenalineFromHarvesting);
			if (totalActiveMagicEffectValue > 0f)
			{
				Player.m_localPlayer.AddAdrenaline(totalActiveMagicEffectValue);
			}
		}
	}
}
