using System.Linq;
using HarmonyLib;
using JetBrains.Annotations;

namespace EpicLoot.MagicItemEffects;

[HarmonyPatch(typeof(Humanoid), "UpdateEquipmentStatusEffects")]
public class FeatherFall_Humanoid_UpdateEquipmentStatusEffects_Patch
{
	[UsedImplicitly]
	public static void Postfix(Humanoid __instance)
	{
		if (!(__instance is Player player))
		{
			return;
		}
		StatusEffect statusEffect = ObjectDB.instance.GetStatusEffect("SlowFall".GetStableHashCode());
		if (statusEffect == null)
		{
			EpicLoot.LogError("Could not find SlowFall status effect!");
			return;
		}
		EquipmentEffectCache.Reset(player);
		bool flag = player.HasActiveMagicEffect(MagicEffectType.FeatherFall, out var _);
		if (!((Humanoid)player).m_equipmentStatusEffects.Contains(statusEffect) & flag)
		{
			((Humanoid)player).m_equipmentStatusEffects.Add(statusEffect);
			((Character)player).m_seman.AddStatusEffect(statusEffect, resetTime: false, 0, 0f, -1);
			string text = string.Join(", ", ((Humanoid)player).m_equipmentStatusEffects.Select((StatusEffect x) => x.name));
			EpicLoot.Log("Adding feather fall. Current equip effects: " + text);
		}
	}
}
