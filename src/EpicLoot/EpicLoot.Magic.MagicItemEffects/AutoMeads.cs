using EpicLoot.MagicItemEffects;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.Magic.MagicItemEffects;

public class AutoMeads
{
	[HarmonyPatch(typeof(Character), "ApplyDamage")]
	private static class Character_ApplyDamage_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Character __instance, HitData hit)
		{
			if (hit != null && __instance is Player player && !(player != Player.m_localPlayer) && IsDamageOverTime(hit.m_hitType) && player.HasActiveMagicEffect(MagicEffectType.AutoMead) && ((Humanoid)player).m_inventory != null && ModifyWithLowHealth.PlayerWillBecomeHealthCriticalFromTick(player, hit))
			{
				DrinkHealingMead(player);
			}
		}
	}

	public static bool DrinkingForCriticalHit { get; private set; }

	public static void OnIncomingHit(Character __instance, HitData hit)
	{
		if (__instance is Player player && !(player != Player.m_localPlayer) && player.HasActiveMagicEffect(MagicEffectType.AutoMead) && ((Humanoid)player).m_inventory != null && ModifyWithLowHealth.PlayerWillBecomeHealthCritical(player, hit))
		{
			DrinkHealingMead(player);
		}
	}

	private static bool IsDamageOverTime(HitData.HitType hitType)
	{
		if (hitType != HitData.HitType.Burning && hitType != HitData.HitType.Poisoned)
		{
			return hitType == HitData.HitType.Smoke;
		}
		return true;
	}

	private static void DrinkHealingMead(Player player)
	{
		Inventory inventory = ((Humanoid)player).m_inventory;
		foreach (ItemDrop.ItemData item in inventory.GetAllItemsOfType(ItemDrop.ItemData.ItemType.Consumable))
		{
			if (HasHealthRegen(item) && !((Character)player).m_seman.HaveStatusEffect(item.m_shared.m_consumeStatusEffect.NameHash()) && !((Character)player).m_seman.HaveStatusEffectCategory(item.m_shared.m_consumeStatusEffect.m_category))
			{
				DrinkingForCriticalHit = true;
				bool flag;
				try
				{
					flag = player.ConsumeItem(inventory, item);
				}
				finally
				{
					DrinkingForCriticalHit = false;
				}
				if (flag)
				{
					break;
				}
			}
		}
	}

	public static bool HasHealthRegen(ItemDrop.ItemData itemData)
	{
		StatusEffect consumeStatusEffect = itemData.m_shared.m_consumeStatusEffect;
		if (consumeStatusEffect != null && consumeStatusEffect is SE_Stats sE_Stats)
		{
			if (!(sE_Stats.m_healthOverTime > 0f))
			{
				return sE_Stats.m_healthUpFront > 0f;
			}
			return true;
		}
		return false;
	}
}
