// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Player), "ConsumeItem")]
internal static class Patch_Player_ConsumeItem_MeadCooldown
{
	private static readonly List<StatusEffect> Expired = new List<StatusEffect>();

	private static void Prefix(Player __instance, ItemDrop.ItemData item, bool __runOriginal)
	{
		if (!__runOriginal || !Settings.Ready || AllInOnePlugin.MeadCooldown == null)
		{
			return;
		}
		float num = Mathf.Clamp01(AllInOnePlugin.MeadCooldown.Value / 100f);
		if (num >= 0.999f || (object)__instance != Player.m_localPlayer || item == null || item.m_shared.m_food > 0f)
		{
			return;
		}
		StatusEffect consumeStatusEffect = item.m_shared.m_consumeStatusEffect;
		if (consumeStatusEffect == null)
		{
			return;
		}
		SEMan sEMan = __instance.GetSEMan();
		if (sEMan == null)
		{
			return;
		}
		int num2 = consumeStatusEffect.NameHash();
		string category = consumeStatusEffect.m_category;
		Expired.Clear();
		foreach (StatusEffect statusEffect in sEMan.GetStatusEffects())
		{
			if (!(statusEffect == null) && (statusEffect.NameHash() == num2 || (!string.IsNullOrEmpty(category) && statusEffect.m_category == category)))
			{
				if (statusEffect.m_ttl <= 0f || statusEffect.GetDuration() < statusEffect.m_ttl * num)
				{
					Expired.Clear();
					return;
				}
				Expired.Add(statusEffect);
			}
		}
		for (int i = 0; i < Expired.Count; i++)
		{
			sEMan.RemoveStatusEffect(Expired[i], quiet: true);
		}
		Expired.Clear();
	}
}

[HarmonyPatch(typeof(Player), "ConsumeItem")]
internal static class Patch_Player_ConsumeItem_MeadDuration
{
	private static void Postfix(Player __instance, ItemDrop.ItemData item, bool __result)
	{
		if (!__result || !Settings.Ready || AllInOnePlugin.MeadDuration == null)
		{
			return;
		}
		float num = Mathf.Clamp(AllInOnePlugin.MeadDuration.Value, 100f, 1000f);
		if (num <= 100.01f || (object)__instance != Player.m_localPlayer || item == null || item.m_shared.m_food > 0f)
		{
			return;
		}
		StatusEffect consumeStatusEffect = item.m_shared.m_consumeStatusEffect;
		if (consumeStatusEffect == null || consumeStatusEffect.m_ttl <= 0f || IsRestore(consumeStatusEffect))
		{
			return;
		}
		SEMan sEMan = __instance.GetSEMan();
		if (sEMan != null)
		{
			StatusEffect statusEffect = sEMan.GetStatusEffect(consumeStatusEffect.NameHash());
			if (!(statusEffect == null))
			{
				statusEffect.m_ttl = consumeStatusEffect.m_ttl * num / 100f;
			}
		}
	}

	private static bool IsRestore(StatusEffect se)
	{
		SE_Stats sE_Stats = se as SE_Stats;
		if (sE_Stats == null)
		{
			return false;
		}
		if (!(sE_Stats.m_healthUpFront > 0f) && !(sE_Stats.m_healthOverTime > 0f) && !(sE_Stats.m_staminaUpFront > 0f) && !(sE_Stats.m_staminaOverTime > 0f) && !(sE_Stats.m_eitrUpFront > 0f))
		{
			return sE_Stats.m_eitrOverTime > 0f;
		}
		return true;
	}
}
