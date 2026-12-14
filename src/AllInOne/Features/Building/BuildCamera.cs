// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class BuildCamera
{
	internal static bool IsActive;

	private static Vector3 _position;

	private static float _yaw;

	private static float _pitch;

	private static Quaternion _rotation = Quaternion.identity;

	private static float _vanillaPlaceDistance = -1f;

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.BuildCameraEnabled.Value)
		{
			if (IsActive)
			{
				Deactivate();
			}
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			if (IsActive)
			{
				Deactivate();
			}
			return;
		}
		if (!ConfigWindow.IsOpen && AllInOnePlugin.BuildCameraKey.Value.IsDown() && !Chat.instance.HasFocus() && !Console.IsVisible() && !TextInput.IsVisible())
		{
			if (IsActive)
			{
				Deactivate();
			}
			else
			{
				Activate(localPlayer);
			}
		}
		if (IsActive)
		{
			if (!localPlayer.InPlaceMode())
			{
				Deactivate();
			}
			else
			{
				UpdateFreeCamera();
			}
		}
	}

	private static void Activate(Player player)
	{
		if (!player.InPlaceMode())
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("equip_hammer_first", "Equip the hammer first"));
			return;
		}
		GameCamera instance = GameCamera.instance;
		if (!(instance == null))
		{
			_position = instance.transform.position;
			Vector3 eulerAngles = instance.transform.eulerAngles;
			_yaw = eulerAngles.y;
			_pitch = eulerAngles.x;
			_rotation = instance.transform.rotation;
			_vanillaPlaceDistance = player.m_maxPlaceDistance;
			player.m_maxPlaceDistance = AllInOnePlugin.BuildCameraPlaceDistance.Value;
			IsActive = true;
			player.Message(MessageHud.MessageType.Center, Loc.T("build_camera", "Build camera ON"));
		}
	}

	private static void Deactivate()
	{
		IsActive = false;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			if (_vanillaPlaceDistance > 0f)
			{
				localPlayer.m_maxPlaceDistance = _vanillaPlaceDistance;
			}
			localPlayer.Message(MessageHud.MessageType.Center, Loc.T("build_camera_off", "Build camera OFF"));
		}
		_vanillaPlaceDistance = -1f;
	}

	private static void UpdateFreeCamera()
	{
		float value = AllInOnePlugin.BuildCameraSensitivity.Value;
		_yaw += Input.GetAxis("Mouse X") * value;
		_pitch -= Input.GetAxis("Mouse Y") * value;
		_pitch = Mathf.Clamp(_pitch, -89f, 89f);
		Quaternion quaternion = Quaternion.Euler(_pitch, _yaw, 0f);
		float num = AllInOnePlugin.BuildCameraSpeed.Value;
		if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
		{
			num *= AllInOnePlugin.BuildCameraFastMultiplier.Value;
		}
		Vector3 zero = Vector3.zero;
		if (Input.GetKey(KeyCode.W))
		{
			zero += quaternion * Vector3.forward;
		}
		if (Input.GetKey(KeyCode.S))
		{
			zero -= quaternion * Vector3.forward;
		}
		if (Input.GetKey(KeyCode.D))
		{
			zero += quaternion * Vector3.right;
		}
		if (Input.GetKey(KeyCode.A))
		{
			zero -= quaternion * Vector3.right;
		}
		if (Input.GetKey(KeyCode.Space))
		{
			zero += Vector3.up;
		}
		if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
		{
			zero += Vector3.down;
		}
		if (zero.sqrMagnitude > 0f)
		{
			_position += zero.normalized * num * Time.unscaledDeltaTime;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer != null)
		{
			float value2 = AllInOnePlugin.BuildCameraPlaceDistance.Value;
			Vector3 vector = localPlayer.transform.position + Vector3.up * 1.5f;
			Vector3 vector2 = _position - vector;
			if (vector2.magnitude > value2)
			{
				_position = vector + vector2.normalized * value2;
			}
		}
		_rotation = quaternion;
	}

	internal static void ApplyTo(GameCamera camera)
	{
		if (!(camera == null))
		{
			camera.transform.position = _position;
			camera.transform.rotation = _rotation;
		}
	}
}

[HarmonyPatch(typeof(GameCamera), "UpdateCamera")]
internal static class Patch_GameCamera_UpdateCamera
{
	private static void Postfix(GameCamera __instance)
	{
		if (BuildCamera.IsActive)
		{
			BuildCamera.ApplyTo(__instance);
		}
	}
}

[HarmonyPatch(typeof(Player), "SetControls")]
internal static class Patch_Player_SetControls
{
	private static void Prefix(ref Vector3 movedir, ref bool jump, ref bool crouch, ref bool run, ref bool autoRun, ref bool dodge)
	{
		if (BuildCamera.IsActive)
		{
			movedir = Vector3.zero;
			jump = false;
			crouch = false;
			run = false;
			autoRun = false;
			dodge = false;
		}
	}
}

[HarmonyPatch(typeof(Location), "IsInsideNoBuildLocation")]
internal static class Patch_Location_IsInsideNoBuildLocation
{
	private static bool Prefix(ref bool __result)
	{
		if (AllInOnePlugin.BuildInNoBuildZones == null || !AllInOnePlugin.BuildInNoBuildZones.Value)
		{
			return true;
		}
		__result = false;
		return false;
	}
}
