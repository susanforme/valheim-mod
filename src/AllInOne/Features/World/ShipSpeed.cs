// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Ship), "CustomFixedUpdate")]
internal static class Patch_Ship_CustomFixedUpdate_Speed
{
	private static Ship _ship;

	private static float _sail;

	private static float _paddle;

	private static float _drag;

	private static void Prefix(Ship __instance)
	{
		_ship = null;
		if (AllInOnePlugin.BoatSpeed != null)
		{
			float num = Mathf.Clamp(AllInOnePlugin.BoatSpeed.Value, 100f, 300f);
			if (!(num <= 100.01f))
			{
				float num2 = num / 100f;
				_ship = __instance;
				_sail = __instance.m_sailForceFactor;
				_paddle = __instance.m_backwardForce;
				_drag = __instance.m_dampingForward;
				__instance.m_sailForceFactor = _sail * num2;
				__instance.m_backwardForce = _paddle * num2;
				__instance.m_dampingForward = _drag / num2;
			}
		}
	}

	private static void Finalizer()
	{
		if (!(_ship == null))
		{
			_ship.m_sailForceFactor = _sail;
			_ship.m_backwardForce = _paddle;
			_ship.m_dampingForward = _drag;
			_ship = null;
		}
	}
}
