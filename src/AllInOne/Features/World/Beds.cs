// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

[HarmonyPatch(typeof(Bed), "Interact")]
internal static class Patch_Bed_Interact_Any
{
	private static readonly Func<Bed, bool> _isMine = AccessTools.MethodDelegate<Func<Bed, bool>>(AccessTools.Method(typeof(Bed), "IsMine"));

	private static readonly Func<Bed, long> _owner = AccessTools.MethodDelegate<Func<Bed, long>>(AccessTools.Method(typeof(Bed), "GetOwner"));

	private static readonly Func<Bed, Player, bool> _enemies = Check("CheckEnemies");

	private static readonly Func<Bed, Player, bool> _exposure = Check("CheckExposure");

	private static readonly Func<Bed, Player, bool> _fire = Check("CheckFire");

	private static readonly Func<Bed, Player, bool> _wet = Check("CheckWet");

	private static readonly AccessTools.FieldRef<Bed, ZNetView> _nview = AccessTools.FieldRefAccess<Bed, ZNetView>("m_nview");

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.SleepAnyBed != null)
			{
				return AllInOnePlugin.SleepAnyBed.Value;
			}
			return false;
		}
	}

	private static Func<Bed, Player, bool> Check(string name)
	{
		return AccessTools.MethodDelegate<Func<Bed, Player, bool>>(AccessTools.Method(typeof(Bed), name, new Type[1] { typeof(Player) }));
	}

	internal static bool Ours(Bed bed, bool alt)
	{
		if (!Enabled || bed == null)
		{
			return false;
		}
		ZNetView zNetView = _nview(bed);
		if (zNetView == null || zNetView.GetZDO() == null)
		{
			return false;
		}
		if (_owner(bed) == 0L)
		{
			return false;
		}
		if (!_isMine(bed))
		{
			return true;
		}
		if (alt)
		{
			return !bed.IsCurrent();
		}
		return false;
	}

	private static bool Prefix(Bed __instance, Humanoid human, bool repeat, bool alt, ref bool __result)
	{
		if (repeat || !Ours(__instance, alt))
		{
			return true;
		}
		__result = false;
		Player player = human as Player;
		if (player == null)
		{
			return false;
		}
		if (!EnvMan.CanSleep())
		{
			player.Message(MessageHud.MessageType.Center, "$msg_cantsleep");
			return false;
		}
		if (!_enemies(__instance, player) || !_exposure(__instance, player) || !_fire(__instance, player) || !_wet(__instance, player))
		{
			return false;
		}
		player.AttachStart(__instance.m_spawnPoint, __instance.gameObject, hideWeapons: true, isBed: true, onShip: false, "attach_bed", new Vector3(0f, 0.5f, 0f));
		return false;
	}

	internal static string Hint(Bed bed)
	{
		if (!Enabled || bed == null || _owner(bed) == 0L)
		{
			return null;
		}
		if (!_isMine(bed))
		{
			return "\n[<color=yellow><b>$KEY_Use</b></color>] $piece_bed_sleep";
		}
		if (!bed.IsCurrent())
		{
			return "\n[<color=yellow><b>$KEY_AltPlace + $KEY_Use</b></color>] $piece_bed_sleep";
		}
		return null;
	}
}

[HarmonyPatch(typeof(Bed), "GetHoverText")]
internal static class Patch_Bed_GetHoverText_Any
{
	private static void Postfix(Bed __instance, ref string __result)
	{
		string text = Patch_Bed_Interact_Any.Hint(__instance);
		if (text != null && Localization.instance != null)
		{
			__result += Localization.instance.Localize(text);
		}
	}
}
