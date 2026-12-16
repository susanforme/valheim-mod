using HarmonyLib;
using HypnoCode.Sea;

namespace HypnoCode.ItIsle;

internal static class LevMenPatches
{
	[HarmonyPatch(typeof(BaseAI), "IdleMovement")]
	internal static class Idle
	{
		private static bool Prefix(BaseAI __instance, float dt)
		{
			LevWalker component = __instance.GetComponent<LevWalker>();
			if (component != null)
			{
				component.Walk(__instance, dt);
				return false;
			}
			if (__instance.GetComponent<LevPost>() == null)
			{
				return true;
			}
			__instance.StopMoving();
			return false;
		}
	}

	[HarmonyPatch(typeof(MonsterAI), "UpdateAI")]
	internal static class Returning
	{
		private static bool Prefix(MonsterAI __instance, float dt, ref bool __result)
		{
			LevPost component = __instance.GetComponent<LevPost>();
			LevWalker levWalker = ((component == null) ? __instance.GetComponent<LevWalker>() : null);
			bool flag = component != null && component.Returning && component.Mine;
			bool flag2 = levWalker != null && levWalker.HomeBound && levWalker.Mine;
			if (!flag && !flag2)
			{
				return true;
			}
			SeaCorsair seaCorsair = SeaCorsair.Of(__instance);
			if (seaCorsair != null && seaCorsair.ShootOnTheWay())
			{
				if (flag2)
				{
					levWalker.Delayed();
				}
			}
			else if (flag)
			{
				component.Back.Step(__instance, component.At);
			}
			else
			{
				levWalker.HomeStep(__instance);
			}
			__result = true;
			return false;
		}
	}
}
