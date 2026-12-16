using HarmonyLib;
using AllInOne.Terrain.Caves.Digging;
using AllInOne.Terrain.Caves.Voxels;

namespace AllInOne.Terrain.Caves.Patches;

[HarmonyPatch(typeof(Attack), "Start")]
internal static class Attack_Start_DigCost_Patch
{
	private static bool Prefix(Humanoid character, ItemDrop.ItemData weapon, ref bool __result)
	{
		if (!CaveSettings.DiggingEnabled)
		{
			return true;
		}
		if (character == null || Player.m_localPlayer != character)
		{
			return true;
		}
		ItemDrop.ItemData.SharedData sharedData = weapon?.m_shared;
		if (sharedData == null || !sharedData.m_useDurability || !DigSettings.IsDigTool(weapon))
		{
			return true;
		}
		if (!MeleeAim.WillDig(Player.m_localPlayer, weapon))
		{
			return true;
		}
		if (weapon.m_shared.m_useDurabilityDrain * DigSettings.CostFor(ToolLimits.Swing(weapon)) <= weapon.m_durability)
		{
			return true;
		}
		character.Message(MessageHud.MessageType.Center, "$hearthbelow_tool_too_worn");
		__result = false;
		return false;
	}

	private static void Postfix(Humanoid character, ItemDrop.ItemData weapon, bool __result)
	{
		if (__result && CaveSettings.DiggingEnabled && !(character == null) && !(Player.m_localPlayer != character) && DigSettings.IsDigTool(weapon) && MeleeAim.Predict(Player.m_localPlayer, weapon, out var point, out var _))
		{
			VoxelWorld.Prewarm(point, ToolLimits.Swing(weapon).Radius);
		}
	}
}
