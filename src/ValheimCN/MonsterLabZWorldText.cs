using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;

namespace ValheimCN;

[HarmonyPatch]
internal static class MonsterLabZWorldText
{
    private static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.DeclaredMethod(typeof(MineRock5), nameof(MineRock5.GetHoverName));
        yield return AccessTools.DeclaredMethod(typeof(MineRock5), nameof(MineRock5.GetHoverText));
    }

    private static void Postfix(MineRock5 __instance, ref string __result)
    {
        if (__result == "crystal" && (__instance.name is "ML_RedCrystal_Mineable" or "ML_RedCrystal_Mineable(Clone)") &&
            LocEngine.ShouldTranslate() && LocEngine.Get("MonsterLabZ") is { Active: true } dictionary &&
            dictionary.DeclaredTokens.TryGetValue("valheimcn_monsterlabz_crystal", out string translated))
            __result = translated;
    }
}
