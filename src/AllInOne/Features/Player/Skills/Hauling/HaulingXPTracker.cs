using System;
using UnityEngine;

namespace AllInOne.SkillFeatures;

// Sample the perk-specific cart and fallback load rewards on the existing player
// update. No second MonoBehaviour, scheduler, or world-lifetime object.
internal static class HaulingXPTracker
{
	private static Player tracked;
	private static Vector3 last;
	private static float next;

	internal static void Create() => Reset();
	internal static void Reset()
	{
		tracked = null;
		next = 0;
	}

	internal static void OnIntervalChanged(object sender, EventArgs e) => Reset();

	internal static void Sample(Player player, bool includeLoad)
	{
		if (player != tracked)
		{
			tracked = player;
			last = player.transform.position;
			next = Time.unscaledTime + PerkConfig.HaulingXPCheckInterval.Value;
			return;
		}
		if (Time.unscaledTime < next) return;
		int seconds = PerkConfig.HaulingXPCheckInterval.Value;
		next = Time.unscaledTime + seconds;
		float distance = Vector3.Distance(last, player.transform.position);
		if (player.IsTeleporting() || player.IsDead() || player.InIntro() || player.IsAttachedToShip() ||
			player.GetStandingOnShip() || distance > seconds * 50f)
		{
			last = player.transform.position;
			return;
		}
		if (distance <= 0f || distance < PerkConfig.HaulingXPMinDistance.Value) return;
		last = player.transform.position;
		float amount = 0;
		foreach (var cart in Vagon.m_instances)
		{
			if (!cart || !cart.IsAttached(player) || cart.m_bodies == null) continue;
			foreach (var body in cart.m_bodies)
				if (body) amount += body.mass * .3f * PerkConfig.HaulingXPRate.Value;
			break;
		}
		if (includeLoad && PerkConfig.EnableHaulingCarryWeightXP.Value)
		{
			float weight = player.GetInventory().GetTotalWeight();
			if (weight >= PerkConfig.HaulingCarryWeightXPMinWeight.Value)
			{
				float capacity = player.GetMaxCarryWeight();
				if (capacity > 0f)
					amount += PerkConfig.HaulingCarryWeightXPRate.Value * Mathf.Min(weight / capacity, PerkConfig.HaulingMaxLoadRatio.Value);
			}
		}
		if (amount > 0f)
			SkillXpRouter.Raise(player, Hauling.HaulingSkill, SkillPairs.LegacyAmount(SkillPairs.Hauling, amount), "Hauling");
	}
}
