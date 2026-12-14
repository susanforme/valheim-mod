// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal static class PlayerListWindow
{
	internal static bool IsOpen;

	private const int WindowId = 22101;

	private static Rect _rect = new Rect(120f, 120f, 380f, 320f);

	private static Vector2 _scroll;

	private static bool _pendingToggle;

	internal static void HandleInput()
	{
		if (!AllInOnePlugin.TeleportPlayerEnabled.Value)
		{
			IsOpen = false;
			return;
		}
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			IsOpen = false;
			return;
		}
		KeyboardShortcut value = AllInOnePlugin.TeleportPlayerKey.Value;
		if (GuiKey.IsMouse(value) && value.IsDown() && CanToggle())
		{
			IsOpen = !IsOpen;
		}
	}

	private static bool CanToggle()
	{
		if (!ConfigWindow.IsOpen && !BuildCamera.IsActive && Player.m_localPlayer != null && !Player.m_localPlayer.IsDead() && AllInOnePlugin.TeleportPlayerEnabled.Value && (Chat.instance == null || !Chat.instance.HasFocus()) && !Console.IsVisible())
		{
			return !TextInput.IsVisible();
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
			IsOpen = !IsOpen;
		}
		if (IsOpen)
		{
			ConfigWindow.EnsureStylesPublic();
			_rect = GUILayout.Window(22101, _rect, DrawContents, Loc.T("teleport_player_2", "Teleport to player"), ConfigWindow.WindowStyle);
			if (_rect.Contains(Event.current.mousePosition))
			{
				Input.ResetInputAxes();
			}
		}
	}

	private static void DrawContents(int id)
	{
		_scroll = GUILayout.BeginScrollView(_scroll);
		List<ZNet.PlayerInfo> others = GetOthers();
		if (others.Count == 0)
		{
			GUILayout.Label(Loc.T("no_other_players_online", "  No other players online."), ConfigWindow.LabelStyle);
		}
		float num = Cooldowns.Remaining(SaveKeys.PlayerCooldown, AllInOnePlugin.TeleportPlayerCooldown.Value);
		bool flag = num > 0f;
		for (int i = 0; i < others.Count; i++)
		{
			ZNet.PlayerInfo info = others[i];
			GUILayout.BeginHorizontal();
			GUILayout.Label("  " + info.m_name, ConfigWindow.LabelStyle, GUILayout.Width(200f));
			if (!info.m_publicPosition)
			{
				GUILayout.Label(Loc.T("position_hidden", "position hidden"), ConfigWindow.DescStyle);
			}
			else if (flag)
			{
				GUILayout.Label(StationTimers.Format(num), ConfigWindow.DescStyle);
			}
			else if (GUILayout.Button(Loc.T("go", "Go"), ConfigWindow.ButtonStyle, GUILayout.Width(90f)))
			{
				TeleportTo(info);
			}
			GUILayout.EndHorizontal();
		}
		GUILayout.Space(8f);
		GUILayout.Label(Loc.T("players_who_turned_off_map_position", "  Players who turned off map position sharing cannot be reached."), ConfigWindow.DescStyle);
		GUILayout.Space(6f);
		if (GUILayout.Button(Loc.T("close_2", "Close"), ConfigWindow.ButtonStyle, GUILayout.Height(24f)))
		{
			IsOpen = false;
		}
		GUILayout.EndScrollView();
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 22f));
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
			if (!localPlayer.TeleportTo(info.m_position, localPlayer.transform.rotation, distantTeleport: true))
			{
				localPlayer.Message(MessageHud.MessageType.Center, "$msg_blocked");
				return;
			}
			Cooldowns.MarkUsed(SaveKeys.PlayerCooldown);
			IsOpen = false;
			localPlayer.Message(MessageHud.MessageType.Center, Loc.F("teleporting_to", "Teleporting to {0}", info.m_name));
		}
	}
}
