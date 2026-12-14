// Fishing float lifecycle shared by instant catch, faster reeling and the minigame.
using HarmonyLib;
using AllInOne.Angling.UI;

namespace AllInOne.Angling;

public static class FishingFloatPatches
{
	private static bool Minigame => FishingModule.minigameEnabled.Value != FishingModule.Toggle.Off;
	private static bool Instant => FishingPolicy.Instant(Settings.Ready, AllInOnePlugin.FishingInstant.Value, Minigame);

	private static bool Local(FishingFloat value) =>
		Settings.Ready && Player.m_localPlayer && value && value.m_nview &&
		value.m_nview.IsValid() && value.m_nview.IsOwner() && value.GetOwner() == Player.m_localPlayer;

	[HarmonyPatch(typeof(FishingFloat), "SetCatch")]
	private static class HookMinigame
	{
		private static void Postfix(FishingFloat __instance, Fish fish)
		{
			if (fish && Minigame && Local(__instance)) FishingSession.Start(__instance, fish);
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "Setup")]
	private static class WidenBiteRange
	{
		private static void Postfix(FishingFloat __instance, Character owner)
		{
			if (Settings.Ready && owner != null)
				__instance.m_range += owner.GetSkillFactor(Skills.SkillType.Fishing) * FishingModule.biteRangeBonus.Value;
			if (!Settings.Dedicated) CastStatusView.Ensure();
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "RPC_Nibble")]
	private static class AutoHook
	{
		private static void Postfix(FishingFloat __instance, bool correctBait)
		{
			if (correctBait && (Instant || FishingModule.autoHook.Value != FishingModule.Toggle.Off) && Local(__instance))
				__instance.TryToHook();
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "FixedUpdate")]
	private static class DriveFloat
	{
		private static bool Prefix(FishingFloat __instance, out (bool Applied, float Speed, float Max) __state)
		{
			__state = default;
			FishingSession active = FishingSession.Active;
			if (active != null && active.Owns(__instance))
			{
				if (Minigame && Local(__instance))
				{
					active.PhysicsStep();
					return false;
				}
				FishingSession.Reset();
			}
			float rate = FishingPolicy.Rate(Settings.Ready, AllInOnePlugin.FishingReelSpeed.Value);
			if (rate > 1f && Local(__instance))
			{
				__state = (true, __instance.m_pullLineSpeed, __instance.m_pullLineSpeedMaxSkill);
				__instance.m_pullLineSpeed *= rate;
				__instance.m_pullLineSpeedMaxSkill *= rate;
			}
			return true;
		}

		private static void Finalizer(FishingFloat __instance, (bool Applied, float Speed, float Max) __state)
		{
			if (!__state.Applied || !__instance) return;
			__instance.m_pullLineSpeed = __state.Speed;
			__instance.m_pullLineSpeedMaxSkill = __state.Max;
		}

		private static void Postfix(FishingFloat __instance, bool __runOriginal)
		{
			if (!__runOriginal || !Instant || !Local(__instance)) return;
			var fish = __instance.GetCatch();
			if (!fish) return;
			__instance.Message(FishingFloat.Catch(fish, Player.m_localPlayer), true);
			__instance.SetCatch(null);
			fish.OnHooked(null);
			__instance.m_nview.Destroy();
		}
	}

	[HarmonyPatch(typeof(FishingFloat), "OnDestroy")]
	private static class DropSession
	{
		private static void Postfix(FishingFloat __instance) => FishingSession.Ended(__instance);
	}
}
