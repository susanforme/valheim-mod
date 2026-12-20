using EpicLoot.MagicItemEffects.Shards;
using HarmonyLib;

namespace EpicLoot;

[HarmonyPatch(typeof(Ragdoll), "Setup")]
public static class Ragdoll_Setup_Patch
{
	public static void Postfix(Ragdoll __instance, CharacterDrop characterDrop)
	{
		if (!(characterDrop == null) && !(characterDrop.m_character == null) && !characterDrop.m_character.IsPlayer() && EpicLootDropsHelper.CanCharacterDropLoot(characterDrop.m_character))
		{
			EpicLootDropsHelper.InstantDropsEnabled = false;
			string characterCleanName = EpicLoot.GetCharacterCleanName(characterDrop.m_character);
			int level = characterDrop.m_character.GetLevel();
			__instance.m_nview.m_zdo.Set("characterName", characterCleanName);
			__instance.m_nview.m_zdo.Set("level", level);
			int num = LuckyLoot.ConsumePendingRolls(characterDrop);
			if (num > 0)
			{
				__instance.m_nview.m_zdo.Set("el-lky-rolls", num);
			}
		}
	}
}
