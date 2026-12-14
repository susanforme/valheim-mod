// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class Fishing
{
	private static AccessTools.FieldRef<FishingFloat, ZNetView> _nview;

	private static MethodInfo _getOwner;

	private static MethodInfo _tryToHook;

	private static MethodInfo _setCatch;

	private static MethodInfo _message;

	internal static bool Instant
	{
		get
		{
			if (AllInOnePlugin.FishingInstant != null)
			{
				return Settings.Ready && AllInOnePlugin.FishingInstant.Value && Hooked.HookedPlugin.minigameEnabled.Value == Hooked.HookedPlugin.Toggle.Off;
			}
			return false;
		}
	}

	internal static float ReelRate
	{
		get
		{
			if (AllInOnePlugin.FishingReelSpeed == null)
			{
				return 1f;
			}
			return Mathf.Max(1f, AllInOnePlugin.FishingReelSpeed.Value / 100f);
		}
	}

	private static void Init()
	{
		if (_nview == null)
		{
			_nview = AccessTools.FieldRefAccess<FishingFloat, ZNetView>("m_nview");
			_getOwner = AccessTools.Method(typeof(FishingFloat), "GetOwner");
			_tryToHook = AccessTools.Method(typeof(FishingFloat), "TryToHook");
			_setCatch = AccessTools.Method(typeof(FishingFloat), "SetCatch");
			_message = AccessTools.Method(typeof(FishingFloat), "Message", new Type[2]
			{
				typeof(string),
				typeof(bool)
			});
		}
	}

	internal static bool Mine(FishingFloat f)
	{
		Init();
		ZNetView zNetView = _nview(f);
		if (zNetView == null || !zNetView.IsValid() || !zNetView.IsOwner())
		{
			return false;
		}
		Character character = ((_getOwner != null) ? (_getOwner.Invoke(f, null) as Character) : null);
		if (character != null)
		{
			return (object)character == Player.m_localPlayer;
		}
		return false;
	}

	internal static void HookNow(FishingFloat f)
	{
		if (Instant && !(_tryToHook == null) && Mine(f))
		{
			_tryToHook.Invoke(f, null);
		}
	}

	internal static void CatchNow(FishingFloat f)
	{
		if (!Instant || !Mine(f))
		{
			return;
		}
		Fish fish = f.GetCatch();
		if (!(fish == null))
		{
			string text = FishingFloat.Catch(fish, Player.m_localPlayer);
			if (_message != null)
			{
				_message.Invoke(f, new object[2] { text, true });
			}
			if (_setCatch != null)
			{
				_setCatch.Invoke(f, new object[1]);
			}
			fish.OnHooked(null);
			_nview(f).Destroy();
		}
	}
}

[HarmonyPatch(typeof(FishingFloat), "RPC_Nibble")]
internal static class Patch_FishingFloat_RPC_Nibble_Instant
{
	private static void Postfix(FishingFloat __instance, bool correctBait)
	{
		if (correctBait)
		{
			Fishing.HookNow(__instance);
		}
	}
}

[HarmonyPatch(typeof(FishingFloat), "FixedUpdate")]
internal static class Patch_FishingFloat_FixedUpdate_Fishing
{
	private static readonly Dictionary<FishingFloat, Vector2> Base = new Dictionary<FishingFloat, Vector2>();

	private static void Prefix(FishingFloat __instance)
	{
		if (!Base.TryGetValue(__instance, out var value))
		{
			value = new Vector2(__instance.m_pullLineSpeed, __instance.m_pullLineSpeedMaxSkill);
			Base[__instance] = value;
			if (Base.Count > 16)
			{
				List<FishingFloat> list = new List<FishingFloat>();
				foreach (FishingFloat key in Base.Keys)
				{
					if (key == null)
					{
						list.Add(key);
					}
				}
				foreach (FishingFloat item in list)
				{
					Base.Remove(item);
				}
			}
		}
		float reelRate = Fishing.ReelRate;
		__instance.m_pullLineSpeed = value.x * reelRate;
		__instance.m_pullLineSpeedMaxSkill = value.y * reelRate;
	}

	private static void Postfix(FishingFloat __instance)
	{
		if (!(__instance == null))
		{
			Fishing.CatchNow(__instance);
		}
	}
}
