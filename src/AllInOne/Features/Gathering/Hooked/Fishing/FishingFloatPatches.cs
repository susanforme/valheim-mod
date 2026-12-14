using HarmonyLib;
using Hooked.UI;

namespace Hooked.Fishing;

public static class FishingFloatPatches
{
	[HarmonyPatch(typeof(FishingFloat), "SetCatch")]
	private static class HookMinigame
	{
		private static void Postfix(FishingFloat __instance, Fish fish)
		{
			if (AllInOne.Settings.Ready && !AllInOne.Fishing.Instant && fish != null && __instance.m_nview && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
			{
				FishingSession.Start(__instance, fish);
			}
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "Setup")]
	private static class WidenBiteRange
	{
		private static void Postfix(FishingFloat __instance, Character owner)
		{
			if (AllInOne.Settings.Ready && owner != null)
			{
				__instance.m_range += owner.GetSkillFactor(Skills.SkillType.Fishing) * HookedPlugin.biteRangeBonus.Value;
			}
			if (!AllInOne.Settings.Dedicated) CastStatusView.Ensure();
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "RPC_Nibble")]
	private static class AutoHook
	{
		private static void Postfix(FishingFloat __instance, bool correctBait)
		{
			if (AllInOne.Settings.Ready && !AllInOne.Fishing.Instant && HookedPlugin.autoHook.Value != HookedPlugin.Toggle.Off && correctBait && __instance.m_nview != null && __instance.m_nview.IsValid() && __instance.m_nview.IsOwner())
			{
				__instance.TryToHook();
			}
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "FixedUpdate")]
	private static class DriveFloat
	{
		private static bool Prefix(FishingFloat __instance)
		{
			FishingSession active = FishingSession.Active;
			if (active == null || !active.Owns(__instance) || !__instance.m_nview.IsOwner())
			{
				return true;
			}
			active.PhysicsStep();
			return false;
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "OnDestroy")]
	private static class DropSession
	{
		private static void Postfix(FishingFloat __instance)
		{
			FishingSession.Ended(__instance);
		}
	}
}
