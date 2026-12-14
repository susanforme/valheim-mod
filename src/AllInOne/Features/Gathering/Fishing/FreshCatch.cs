using UnityEngine;

namespace AllInOne.Angling;

public static class FreshCatch
{
	private static SE_Stats? effect;

	public static void Apply(Player player, Sprite? icon, bool perfect, bool lunker)
	{
		if (FishingModule.freshCatch.Value != FishingModule.Toggle.Off && !(icon == null) && (FishingModule.freshCatchNeedsPerfect.Value != FishingModule.Toggle.On || perfect || lunker))
		{
			if (effect == null)
			{
				effect = Build();
			}
			effect.m_icon = icon;
			effect.m_ttl = FishingModule.freshCatchDuration.Value * (lunker ? 2f : 1f);
			effect.m_addMaxCarryWeight = FishingModule.freshCatchCarryWeight.Value;
			effect.m_staminaRegenMultiplier = FishingModule.freshCatchStaminaRegen.Value;
			effect.m_eitrRegenMultiplier = FishingModule.freshCatchEitrRegen.Value;
			player.GetSEMan().RemoveStatusEffect(effect.NameHash(), quiet: true);
			player.GetSEMan().AddStatusEffect(effect, resetTime: false, 0, 0f, -1);
		}
	}

	private static SE_Stats Build()
	{
		SE_Stats sE_Stats = ScriptableObject.CreateInstance<SE_Stats>();
		sE_Stats.name = "Hooked_FreshCatch";
		sE_Stats.m_name = "$hooked_freshcatch";
		sE_Stats.m_tooltip = "$hooked_freshcatch_tooltip";
		sE_Stats.m_startMessage = "$hooked_freshcatch_start";
		sE_Stats.m_startMessageType = MessageHud.MessageType.TopLeft;
		return sE_Stats;
	}
}
