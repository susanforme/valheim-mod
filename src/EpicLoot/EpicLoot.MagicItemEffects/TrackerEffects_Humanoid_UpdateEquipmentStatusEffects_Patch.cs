using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
public class TrackerEffects_Humanoid_UpdateEquipmentStatusEffects_Patch
{
	[UsedImplicitly]
	public static void Postfix(Humanoid __instance)
	{
		if (__instance is Player player)
		{
			EquipmentEffectCache.Reset(player);
			Apply(player, MagicEffectType.Andvaranaut, "Andvaranaut");
			Apply(player, MagicEffectType.SkuldsThread, "SkuldsThread");
		}
	}

	private static void Apply(Player player, string effectType, string itemPrefabName)
	{
		StatusEffect statusEffect = ObjectDB.instance.GetItemPrefab(itemPrefabName)?.GetComponent<ItemDrop>()?.m_itemData.m_shared.m_equipStatusEffect;
		if (statusEffect == null)
		{
			return;
		}
		bool flag = ((Character)player).m_seman.HaveStatusEffect(statusEffect.NameHash());
		if (player.HasActiveMagicEffect(effectType, out var _))
		{
			if (!flag)
			{
				((Character)player).m_seman.AddStatusEffect(statusEffect, resetTime: false, 0, 0f, -1);
			}
		}
		else if (flag && !((Humanoid)player).m_equipmentStatusEffects.Contains(statusEffect))
		{
			((Character)player).m_seman.RemoveStatusEffect(statusEffect.NameHash());
		}
	}
}
