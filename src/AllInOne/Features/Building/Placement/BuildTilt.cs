// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class BuildTilt
{
	private const float Step = 22.5f;

	private static float _x;

	private static float _z;

	private static bool _ghostAllows;

	private static AccessTools.FieldRef<Player, int> _rotRef;

	private static AccessTools.FieldRef<Player, GameObject> _ghostRef;

	private static int _rotBefore;

	internal static bool Enabled => PlacementRules.Enabled && AllInOnePlugin.BuildTilt?.Value == true;

	internal static void Reset()
	{
		_x = _z = 0f;
		_ghostAllows = false;
	}

	private static void EnsureRefs()
	{
		if (_rotRef == null)
		{
			_rotRef = AccessTools.FieldRefAccess<Player, int>("m_placeRotation");
			_ghostRef = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
		}
	}

	public static Quaternion Euler(float x, float y, float z)
	{
		Quaternion quaternion = Quaternion.Euler(x, y, z);
		if (!Enabled || !_ghostAllows)
		{
			return quaternion;
		}
		if (_x == 0f && _z == 0f)
		{
			return quaternion;
		}
		return quaternion * Quaternion.Euler(_x, 0f, _z);
	}

	internal static void BeforeGhost(Player player)
	{
		_ghostAllows = false;
		if (!Enabled || player == null)
		{
			return;
		}
		EnsureRefs();
		GameObject gameObject = _ghostRef(player);
		if (!(gameObject == null))
		{
			Piece component = gameObject.GetComponent<Piece>();
			if (!(component == null) && component.m_canRotate && !component.m_groundPiece && !component.m_cultivatedGroundOnly && !component.m_waterPiece && !(gameObject.GetComponent<Plant>() != null))
			{
				_ghostAllows = true;
			}
		}
	}

	internal static void BeforePlacement(Player player)
	{
		if (Enabled && !(player == null))
		{
			EnsureRefs();
			_rotBefore = _rotRef(player);
		}
	}

	internal static void AfterPlacement(Player player)
	{
		if (!Enabled || player == null)
		{
			return;
		}
		int num = _rotRef(player) - _rotBefore;
		if (num == 0)
		{
			return;
		}
		bool flag = AllInOnePlugin.TiltKeyX.Value.IsPressed();
		bool flag2 = !flag && AllInOnePlugin.TiltKeyZ.Value.IsPressed();
		if (flag || flag2)
		{
			_rotRef(player) = _rotBefore;
			if (flag)
			{
				_x = Wrap(_x + (float)num * 22.5f);
			}
			else
			{
				_z = Wrap(_z + (float)num * 22.5f);
			}
			Show(player);
		}
	}

	internal static void HandleInput()
	{
		Player localPlayer = Player.m_localPlayer;
		if (Enabled && !(localPlayer == null) && localPlayer.InPlaceMode() && !GameplayWindows.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.TiltResetKey.Value.IsDown() && (_x != 0f || _z != 0f))
		{
			_x = 0f;
			_z = 0f;
			Show(localPlayer);
		}
	}

	private static float Wrap(float a)
	{
		a = Mathf.Repeat(a + 180f, 360f) - 180f;
		if (!(Mathf.Abs(a) < 0.01f))
		{
			return a;
		}
		return 0f;
	}

	private static void Show(Player player)
	{
		player.Message(MessageHud.MessageType.Center, Loc.T("tilt_now", _x, _z));
	}
}

[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class Patch_Player_UpdatePlacementGhost_Tilt
{
	private static readonly MethodInfo Euler = ((Func<float, float, float, Quaternion>)Quaternion.Euler).Method;
	private static readonly MethodInfo Ours = ((Func<float, float, float, Quaternion>)BuildTilt.Euler).Method;

	[HarmonyPrefix]
	private static void AllInOne_BeforeGhost(Player __instance)
	{
		BuildTilt.BeforeGhost(__instance);
	}

	[HarmonyTranspiler]
	private static IEnumerable<CodeInstruction> AllInOne_TiltRotation(IEnumerable<CodeInstruction> instructions)
	{
		bool done = false;
		foreach (CodeInstruction instruction in instructions)
		{
			if (!done && instruction.Calls(Euler))
			{
				done = true;
				yield return new CodeInstruction(OpCodes.Call, Ours)
				{
					labels = instruction.labels,
					blocks = instruction.blocks
				};
			}
			else
			{
				yield return instruction;
			}
		}
		if (!done)
		{
			AllInOnePlugin.Log.LogWarning("Build tilt: rotation call not found, tilting is off");
		}
	}
}

[HarmonyPatch(typeof(Player), "UpdatePlacement")]
internal static class Patch_Player_UpdatePlacement_Tilt
{
	[HarmonyPrefix]
	private static void AllInOne_BeforePlacement(Player __instance)
	{
		BuildTilt.BeforePlacement(__instance);
	}

	[HarmonyPostfix]
	private static void AllInOne_AfterPlacement(Player __instance)
	{
		BuildTilt.AfterPlacement(__instance);
	}
}
