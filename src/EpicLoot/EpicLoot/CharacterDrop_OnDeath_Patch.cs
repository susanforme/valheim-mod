using EpicLoot.GatedItemType;
using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(CharacterDrop), "OnDeath")]
public static class CharacterDrop_OnDeath_Patch
{
	public static void Postfix(CharacterDrop __instance)
	{
		if (!EpicLootDropsHelper.InstantDropsEnabled)
		{
			return;
		}
		GatedItemTypeHelper.RollingDefeatKey = ((__instance.m_character != null) ? __instance.m_character.m_defeatSetGlobalKey : null);
		try
		{
			EpicLootDropsHelper.OnCharacterDeath(__instance);
			int num = LuckyLoot.ConsumePendingRolls(__instance);
			if (num > 0 && EpicLootDropsHelper.TryGetDropInfo(__instance, out var characterName, out var level, out var dropPoint))
			{
				LuckyLoot.RollBonusEpicLootDrops(characterName, level, dropPoint, num);
			}
		}
		finally
		{
			GatedItemTypeHelper.RollingDefeatKey = null;
		}
	}
}
