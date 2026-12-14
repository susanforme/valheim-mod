// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class TeleportHome
{
	private static float _channelStarted = -1f;

	private static Vector3 _channelOrigin;

	internal static float LastDamagedTime = -9999f;

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.TeleportHomeEnabled.Value)
		{
			_channelStarted = -1f;
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			_channelStarted = -1f;
		}
		else if (_channelStarted >= 0f)
		{
			UpdateChannel(localPlayer);
		}
		else if (!ConfigWindow.IsOpen && !BuildCamera.IsActive && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Console.IsVisible() && !TextInput.IsVisible() && AllInOnePlugin.TeleportHomeKey.Value.IsDown())
		{
			TryStart(localPlayer);
		}
	}

	private static void TryStart(Player player)
	{
		if (!player.IsTeleporting())
		{
			float num = Cooldowns.Remaining(SaveKeys.HomeCooldown, AllInOnePlugin.TeleportCooldown.Value);
			if (num > 0f)
			{
				player.Message(MessageHud.MessageType.Center, Cooldowns.Message(num));
				return;
			}
			if (AllInOnePlugin.TeleportBlockInCombat.Value && Time.time - LastDamagedTime < 5f)
			{
				player.Message(MessageHud.MessageType.Center, Loc.T("while_combat", "Not while in combat"));
				return;
			}
			if (!TryGetHome(out var point))
			{
				player.Message(MessageHud.MessageType.Center, Loc.T("sleep_bed_first", "Sleep in a bed first"));
				return;
			}
			if (AllInOnePlugin.TeleportChannelSeconds.Value <= 0f)
			{
				Execute(player, point);
				return;
			}
			_channelStarted = Time.time;
			_channelOrigin = player.transform.position;
			player.Message(MessageHud.MessageType.Center, Loc.T("teleporting_home", "Teleporting home..."));
		}
	}

	private static void UpdateChannel(Player player)
	{
		float value = AllInOnePlugin.TeleportChannelSeconds.Value;
		float num = Time.time - _channelStarted;
		if ((player.transform.position - _channelOrigin).sqrMagnitude > 4f)
		{
			_channelStarted = -1f;
			player.Message(MessageHud.MessageType.Center, Loc.T("teleport_cancelled_2", "Teleport cancelled"));
			return;
		}
		if (AllInOnePlugin.TeleportBlockInCombat.Value && LastDamagedTime > _channelStarted)
		{
			_channelStarted = -1f;
			player.Message(MessageHud.MessageType.Center, Loc.T("teleport_cancelled", "Teleport cancelled"));
			return;
		}
		if (num < value)
		{
			int num2 = Mathf.CeilToInt(value - num);
			player.Message(MessageHud.MessageType.Center, Loc.F("teleporting_home_countdown", "Teleporting home... {0}", num2));
			return;
		}
		_channelStarted = -1f;
		if (TryGetHome(out var point))
		{
			Execute(player, point);
		}
	}

	private static bool TryGetHome(out Vector3 point)
	{
		point = Vector3.zero;
		Game instance = Game.instance;
		if (instance == null)
		{
			return false;
		}
		PlayerProfile playerProfile = instance.GetPlayerProfile();
		if (playerProfile == null || !playerProfile.HaveCustomSpawnPoint())
		{
			return false;
		}
		point = playerProfile.GetCustomSpawnPoint();
		return true;
	}

	private static void Execute(Player player, Vector3 target)
	{
		if (!player.TeleportTo(target, player.transform.rotation, distantTeleport: true))
		{
			player.Message(MessageHud.MessageType.Center, "$msg_blocked");
		}
		else
		{
			Cooldowns.MarkUsed(SaveKeys.HomeCooldown);
		}
	}
}

[HarmonyPatch(typeof(Character), "Damage")]
internal static class Patch_Character_Damage
{
	private static void Postfix(Character __instance)
	{
		if ((object)__instance == Player.m_localPlayer)
		{
			TeleportHome.LastDamagedTime = Time.time;
		}
	}
}
