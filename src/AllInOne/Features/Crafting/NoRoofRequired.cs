// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;

namespace AllInOne;

internal static class NoRoofRequired
{
	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.NoRoofNeeded != null)
			{
				return AllInOnePlugin.NoRoofNeeded.Value;
			}
			return false;
		}
	}
}

[HarmonyPatch(typeof(CraftingStation), "CheckUsable")]
internal static class Patch_CraftingStation_CheckUsable
{
	private static void Prefix(ref bool ___m_craftRequireRoof, out bool __state)
	{
		__state = ___m_craftRequireRoof;
		if (NoRoofRequired.Enabled)
		{
			___m_craftRequireRoof = false;
		}
	}

	private static void Postfix(ref bool ___m_craftRequireRoof, bool __state)
	{
		___m_craftRequireRoof = __state;
	}
}

[HarmonyPatch(typeof(Smelter), "UpdateRoof")]
internal static class Patch_Smelter_UpdateRoof
{
	private static void Postfix(ref bool ___m_haveRoof)
	{
		if (NoRoofRequired.Enabled)
		{
			___m_haveRoof = true;
		}
	}
}

[HarmonyPatch(typeof(Fermenter), "UpdateCover")]
internal static class Patch_Fermenter_UpdateCover
{
	private static bool Prefix(ref bool ___m_hasRoof, ref bool ___m_exposed)
	{
		if (!NoRoofRequired.Enabled)
		{
			return true;
		}
		___m_hasRoof = true;
		___m_exposed = false;
		return false;
	}
}
