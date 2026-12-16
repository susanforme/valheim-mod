using HarmonyLib;

namespace ImmersiveTrader.Quests.Wyrm;

[HarmonyPatch(typeof(Attack), "OnAttackTrigger")]
internal static class WyrmBiteSplash
{
	private static void Postfix(Humanoid ___m_character, ItemDrop.ItemData ___m_weapon)
	{
		if (!___m_character || ___m_weapon == null)
		{
			return;
		}
		if (SeaDragon.SpitShared != null && ___m_weapon.m_shared == SeaDragon.SpitShared)
		{
			SeaDragonBrain component = ___m_character.GetComponent<SeaDragonBrain>();
			if ((bool)component)
			{
				component.Volley();
			}
		}
		else if (WyrmCreatures.BiteShared != null && ___m_weapon.m_shared == WyrmCreatures.BiteShared)
		{
			WyrmBrain component2 = ___m_character.GetComponent<WyrmBrain>();
			if ((bool)component2 && !component2.Air)
			{
				component2.Splash();
			}
		}
	}
}
