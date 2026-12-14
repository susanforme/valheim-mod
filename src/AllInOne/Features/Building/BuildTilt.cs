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

	internal static bool Enabled
	{
		get
		{
			if (AllInOnePlugin.BuildTilt != null)
			{
				return AllInOnePlugin.BuildTilt.Value;
			}
			return false;
		}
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
		if (Enabled && !(localPlayer == null) && localPlayer.InPlaceMode() && !ConfigWindow.AnyOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.TiltResetKey.Value.IsDown() && (_x != 0f || _z != 0f))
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
		player.Message(MessageHud.MessageType.Center, Loc.F("tilt_now", "Tilt: forward {0}°, side {1}°", _x, _z));
	}
}

[HarmonyPatch(typeof(Player), "UpdatePlacementGhost")]
internal static class Patch_Player_UpdatePlacementGhost_Tilt
{
	private static readonly MethodInfo Euler = AccessTools.Method(typeof(Quaternion), "Euler", new Type[3]
	{
		typeof(float),
		typeof(float),
		typeof(float)
	});

	private static readonly MethodInfo Ours = AccessTools.Method(typeof(BuildTilt), "Euler");

	private static void Prefix(Player __instance)
	{
		BuildTilt.BeforeGhost(__instance);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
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
	private static void Prefix(Player __instance)
	{
		BuildTilt.BeforePlacement(__instance);
	}

	private static void Postfix(Player __instance)
	{
		BuildTilt.AfterPlacement(__instance);
	}
}
