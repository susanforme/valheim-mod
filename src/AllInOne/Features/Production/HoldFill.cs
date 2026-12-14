// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class HoldFill
{
	[HarmonyPatch(typeof(Player), "Interact")]
	private static class Patch_Player_Interact
	{
		private static void Prefix(Player __instance, GameObject go, bool hold)
		{
			if (!hold || go == null || __instance != Player.m_localPlayer)
			{
				return;
			}
			float num = Interval();
			if (num <= 0f)
			{
				return;
			}
			Interactable componentInParent = go.GetComponentInParent<Interactable>();
			if (componentInParent != null)
			{
				MonoBehaviour mb;
				float holdRepeat = RepeatOf(componentInParent, out mb);
				if (Allowed(mb, holdRepeat))
				{
					Open(ref _playerLast(__instance), 0.2f, num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Switch), "Interact")]
	private static class Patch_Switch_Interact
	{
		private static void Prefix(Switch __instance, Humanoid character, bool hold)
		{
			if (hold && !(character == null) && !(character != Player.m_localPlayer))
			{
				float num = Interval();
				if (!(num <= 0f) && Allowed(__instance, __instance.m_holdRepeatInterval))
				{
					Open(ref _switchLast(__instance), __instance.m_holdRepeatInterval, num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Fireplace), "Interact")]
	private static class Patch_Fireplace_Interact
	{
		private static void Prefix(Fireplace __instance, Humanoid user, bool hold)
		{
			if (hold && !(user == null) && !(user != Player.m_localPlayer))
			{
				float num = Interval();
				if (!(num <= 0f) && Allowed(__instance, __instance.m_holdRepeatInterval))
				{
					Open(ref _fireLast(__instance), __instance.m_holdRepeatInterval, num);
				}
			}
		}
	}

	[HarmonyPatch(typeof(Turret), "Interact")]
	private static class Patch_Turret_Interact
	{
		private static void Prefix(Turret __instance, Humanoid character, bool hold)
		{
			if (hold && !(character == null) && !(character != Player.m_localPlayer))
			{
				float num = Interval();
				if (!(num <= 0f) && Allowed(__instance, __instance.m_holdRepeatInterval))
				{
					Open(ref _turretLast(__instance), __instance.m_holdRepeatInterval, num);
				}
			}
		}
	}

	internal const float VanillaRate = 5f;

	private const float VanillaGate = 0.2f;

	private static readonly AccessTools.FieldRef<Player, float> _playerLast = AccessTools.FieldRefAccess<Player, float>("m_lastHoverInteractTime");

	private static readonly AccessTools.FieldRef<Switch, float> _switchLast = AccessTools.FieldRefAccess<Switch, float>("m_lastUseTime");

	private static readonly AccessTools.FieldRef<Fireplace, float> _fireLast = AccessTools.FieldRefAccess<Fireplace, float>("m_lastUseTime");

	private static readonly AccessTools.FieldRef<Turret, float> _turretLast = AccessTools.FieldRefAccess<Turret, float>("m_lastUseTime");

	private static float Interval()
	{
		if (AllInOnePlugin.HoldFillRate == null)
		{
			return 0f;
		}
		float value = AllInOnePlugin.HoldFillRate.Value;
		if (value <= 5.01f)
		{
			return 0f;
		}
		return 1f / value;
	}

	private static bool Allowed(MonoBehaviour target, float holdRepeat)
	{
		if (target == null)
		{
			return false;
		}
		if (holdRepeat <= 0f || holdRepeat > 0.21000001f)
		{
			return false;
		}
		ZNetView componentInParent = target.GetComponentInParent<ZNetView>();
		if (componentInParent != null && componentInParent.IsValid())
		{
			return componentInParent.IsOwner();
		}
		return false;
	}

	private static float RepeatOf(Interactable it, out MonoBehaviour mb)
	{
		mb = it as MonoBehaviour;
		Switch obj = it as Switch;
		if (obj != null)
		{
			return obj.m_holdRepeatInterval;
		}
		Fireplace fireplace = it as Fireplace;
		if (fireplace != null)
		{
			return fireplace.m_holdRepeatInterval;
		}
		Turret turret = it as Turret;
		if (turret != null)
		{
			return turret.m_holdRepeatInterval;
		}
		return 0f;
	}

	private static void Open(ref float last, float gate, float interval)
	{
		float time = Time.time;
		if (time - last >= interval && time - last < gate)
		{
			last = time - gate - 0.01f;
		}
	}
}
