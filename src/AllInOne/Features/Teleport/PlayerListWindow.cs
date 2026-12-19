// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class PlayerListWindow
{
	internal static bool IsOpen;

	private const int WindowId = 22101;

	private static Rect _rect;

	private static Vector2 _scroll;

	private static bool _pendingToggle;

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.TeleportPlayerEnabled.Value)
		{
			Reset();
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			Reset();
			return;
		}
		KeyboardShortcut value = AllInOnePlugin.TeleportPlayerKey.Value;
		if (GuiKey.IsMouse(value) && value.IsDown() && CanToggle())
		{
			Toggle();
		}
	}

	private static bool CanToggle()
	{
		if ((IsOpen || !GameplayWindows.AnyOpen) && !ConfigActions.ManagerOpen && !BuildCamera.IsActive && Player.m_localPlayer != null && !Player.m_localPlayer.IsDead() && AllInOnePlugin.TeleportPlayerEnabled.Value && (Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible())
		{
			return !TextInput.IsVisible() && !Hud.InRadial();
		}
		return false;
	}

	internal static void Draw()
	{
		if (GuiKey.Pressed(AllInOnePlugin.TeleportPlayerKey.Value) && CanToggle())
		{
			_pendingToggle = true;
		}
		if (_pendingToggle && Event.current.type == EventType.Layout)
		{
			_pendingToggle = false;
			if (CanToggle()) Toggle();
		}
		if (!IsOpen || ConfigActions.ManagerOpen) return;
		_rect = GameplayWindows.Window(WindowId, _rect, DrawContents, Loc.T("teleport_player_2"));
	}

	internal static void Reset()
	{
		IsOpen = _pendingToggle = false;
		_scroll = Vector2.zero;
	}

	private static void Toggle()
	{
		IsOpen = !IsOpen;
		if (!IsOpen) return;
		_scroll = Vector2.zero;
		_rect = new Rect((UiScale.Width - 520) / 2, (UiScale.Height - 414) / 2, 520, 414);
	}

	private static void DrawContents(int id)
	{
		const float row = 46;
		var others = GetOthers();
		float remaining = Cooldowns.Remaining(SaveKeys.PlayerCooldown, AllInOnePlugin.TeleportPlayerCooldown.Value);
		GUI.Label(new Rect(24, 60, 472, 240), GUIContent.none, GameSkin.Inset);
		if (others.Count == 0)
			GUI.Label(new Rect(32, 60, 456, 240), Loc.T("no_other_players_online"), GameSkin.Center);
		_scroll = GUI.BeginScrollView(new Rect(30, 65, 460, 230), _scroll, new Rect(0, 0, 442, others.Count * row));
		var (first, last) = WindowLayout.Visible(_scroll.y, 230, row, others.Count);
		for (int i = first; i < last; i++)
		{
			var info = others[i];
			float y = i * row;
			GUI.Label(new Rect(12, y, 288, row), info.m_name, GameplayWindows.LabelStyle);
			var action = new Rect(308, y + 5, 128, row - 10);
			if (!info.m_publicPosition)
				GUI.Label(action, Loc.T("position_hidden"), GameSkin.Center);
			else if (remaining > 0)
				GUI.Label(action, StationTimers.Format(remaining), GameSkin.Center);
			else if (GUI.Button(action, Loc.T("go")))
				TeleportTo(info);
		}
		GUI.EndScrollView();
		if (others.Count != 0)
			GUI.Label(new Rect(28, 303, 464, 40), Loc.T("players_who_turned_off_map_position"), GameplayWindows.DescStyle);
		if (GUI.Button(new Rect(186, 350, 148, 40), Loc.T("close_2"))) Reset();
	}

	private static List<ZNet.PlayerInfo> GetOthers()
	{
		List<ZNet.PlayerInfo> list = new List<ZNet.PlayerInfo>();
		ZNet instance = ZNet.instance;
		Player localPlayer = Player.m_localPlayer;
		if (instance == null || localPlayer == null)
		{
			return list;
		}
		List<ZNet.PlayerInfo> playerList = instance.GetPlayerList();
		if (playerList == null)
		{
			return list;
		}
		ZDOID zDOID = localPlayer.GetZDOID();
		for (int i = 0; i < playerList.Count; i++)
		{
			if (!(playerList[i].m_characterID == zDOID))
			{
				list.Add(playerList[i]);
			}
		}
		return list;
	}

	private static void TeleportTo(ZNet.PlayerInfo info)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!(localPlayer == null) && !localPlayer.IsTeleporting())
		{
			if (!TransportModule.Travel(localPlayer, info.m_position, localPlayer.transform.rotation, distantTeleport: true))
			{
				localPlayer.Message(MessageHud.MessageType.Center, "$msg_blocked");
				return;
			}
			Cooldowns.MarkUsed(SaveKeys.PlayerCooldown);
			Reset();
			localPlayer.Message(MessageHud.MessageType.Center, Loc.T("teleporting_to", info.m_name));
		}
	}
}
