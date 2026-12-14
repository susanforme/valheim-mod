// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace AllInOne;

internal static class PortalMap
{
	private static class MapAccess
	{
		internal static readonly AccessTools.FieldRef<Minimap, bool[]> Visible;

		internal static readonly Action<Minimap, Minimap.PinType> ToggleFilter;

		internal static readonly Action<Minimap, bool> HidePinInput;

		static MapAccess()
		{
			Visible = AccessTools.FieldRefAccess<Minimap, bool[]>("m_visibleIconTypes");
			ToggleFilter = AccessTools.MethodDelegate<Action<Minimap, Minimap.PinType>>(AccessTools.Method(typeof(Minimap), "ToggleIconFilter", new Type[1] { typeof(Minimap.PinType) }));
			HidePinInput = AccessTools.MethodDelegate<Action<Minimap, bool>>(AccessTools.Method(typeof(Minimap), "HidePinTextInput", new Type[1] { typeof(bool) }));
		}
	}

	private const Minimap.PinType PinType = Minimap.PinType.Icon4;

	private static readonly Dictionary<ZDOID, Minimap.PinData> Pins = new Dictionary<ZDOID, Minimap.PinData>();

	private static readonly Action PollAction = PollCore;

	private static Player _player;

	private static ZDOMan _manager;

	private static Minimap _map;

	private static TeleportWorld _source;

	private static ZDOID _sourceId;

	private static ZDOID _desired;

	private static ZDOID _requestedDestination;

	private static string _session;

	private static int _serial;

	private static bool _waiting;

	private static bool _restoreFilter;

	private static bool _latched;

	private static bool _faulted;

	private static bool _changingFilter;

	private static Vector3 _latchPosition;

	private static float _sentAt;

	private static float _refreshAt;

	private static float _clickAfter;

	private static float _consumeUntil;

	internal static bool NativeInventoryCheck;

	internal static bool Enabled => Settings.Ready && AllInOnePlugin.PortalMapEnabled?.Value == true;

	internal static bool Available
	{
		get
		{
			if (!_faulted)
			{
				return Enabled;
			}
			return false;
		}
	}

	internal static bool Active => _session != null;

	internal static bool FilterLocked
	{
		get
		{
			if (Active)
			{
				return !_changingFilter;
			}
			return false;
		}
	}

	internal static bool ConsumeMapActions
	{
		get
		{
			if (!Active)
			{
				return Time.unscaledTime < _consumeUntil;
			}
			return true;
		}
	}

	internal static bool Accepts(string session, int serial)
	{
		if (Active)
		{
			return PortalMapPolicy.Matches(_session, _serial, _waiting, session, serial);
		}
		return false;
	}

	private static string Block(Player player, TeleportWorld source)
	{
		string text = PortalMapNetwork.WorldBlock();
		if (text != null)
		{
			return text;
		}
		if (player == null || player.IsDead() || player.IsTeleporting() || source == null)
		{
			return "$msg_blocked";
		}
		if (AllInOnePlugin.PortalMapRestrictItems.Value)
		{
			bool nativeInventoryCheck = NativeInventoryCheck;
			try
			{
				NativeInventoryCheck = true;
				if (!player.IsTeleportable(source.m_allowAllItems))
				{
					return "$msg_noteleport";
				}
			}
			finally
			{
				NativeInventoryCheck = nativeInventoryCheck;
			}
		}
		return null;
	}

	private static bool SourceValid()
	{
		if (!Enabled || _player == null || _player != Player.m_localPlayer || _map == null || _map != Minimap.instance || _manager == null || _manager != ZDOMan.instance || _source == null || _map.m_mode != Minimap.MapMode.Large || TeleportMap.InputBlocked)
		{
			return false;
		}
		ZNetView component = _source.GetComponent<ZNetView>();
		ZDO zDO = ((component == null) ? null : component.GetZDO());
		if (zDO == null || zDO.m_uid != _sourceId || PortalMapNetwork.Prefab(_manager.GetZDO(_sourceId)) == null)
		{
			return false;
		}
		Vector3 vector = _player.transform.position - zDO.GetPosition();
		if (WorldRange.Near(vector.x, vector.y, vector.z, PortalMapPolicy.SourceRange(_source.m_activationRange)))
		{
			return Block(_player, _source) == null;
		}
		return false;
	}

	internal static void Open(TeleportWorld source, Player player)
	{
		if (!Available)
		{
			return;
		}
		try
		{
			OpenCore(source, player);
		}
		catch (Exception error)
		{
			DisableAfterError(error);
		}
	}

	private static void OpenCore(TeleportWorld source, Player player)
	{
		if (player == null || player != Player.m_localPlayer)
		{
			return;
		}
		Poll();
		if (!Available || Active || _latched || player.IsTeleporting())
		{
			return;
		}
		ZNetView component = source.GetComponent<ZNetView>();
		ZDO zDO = ((component == null) ? null : component.GetZDO());
		if (zDO == null || PortalMapNetwork.Prefab(zDO) == null || Minimap.instance == null || ZNet.instance == null || TeleportMap.InputBlocked)
		{
			return;
		}
		Vector3 vector = player.transform.position - zDO.GetPosition();
		if (!WorldRange.Near(vector.x, vector.y, vector.z, PortalMapPolicy.SourceRange(source.m_activationRange)))
		{
			return;
		}
		string text = Block(player, source);
		if (text != null)
		{
			player.Message(MessageHud.MessageType.Center, text);
			return;
		}
		_player = player;
		_manager = ZDOMan.instance;
		_map = Minimap.instance;
		_source = source;
		_sourceId = zDO.m_uid;
		_desired = (_requestedDestination = ZDOID.None);
		_latched = true;
		_latchPosition = zDO.GetPosition();
		_clickAfter = Time.unscaledTime + 0.5f;
		_session = Guid.NewGuid().ToString("N");
		_serial = 0;
		_restoreFilter = !MapAccess.Visible(_map)[6];
		if (_restoreFilter)
		{
			ChangeFilter();
		}
		MapAccess.HidePinInput(_map, arg2: false);
		_map.ShowPointOnMap(zDO.GetPosition());
		PortalPins.Poll();
		Issue(ZDOID.None);
	}

	private static void Issue(ZDOID destination)
	{
		_requestedDestination = destination;
		_waiting = true;
		_sentAt = Time.unscaledTime;
		_serial++;
		if (!PortalMapNetwork.Request(_session, _serial, _sourceId, destination))
		{
			_player.Message(MessageHud.MessageType.Center, Loc.T("portal_map_server"));
			Cancel(closeMap: true);
		}
	}

	internal static void Poll()
	{
		// A local map UI failure must not take down the host's server handler.
		if (PeerSession.Current) PortalMapNetwork.Poll();
		PollSafely(PollAction);
	}

	internal static void ResetSession()
	{
		try { Cancel(closeMap: false); }
		catch (Exception error) { AllInOnePlugin.Log?.LogDebug(error); }
		finally
		{
			_player = null;
			_manager = null;
			_map = null;
			_source = null;
			_faulted = _latched = _changingFilter = NativeInventoryCheck = false;
			_consumeUntil = 0;
		}
	}

	private static void PollSafely(Action poll)
	{
		if (_faulted)
		{
			return;
		}
		try
		{
			poll();
		}
		catch (Exception error)
		{
			DisableAfterError(error);
		}
	}

	private static void DisableAfterError(Exception error)
	{
		if (_faulted)
		{
			return;
		}
		_faulted = true;
		try
		{
			if (Active)
			{
				Cancel(closeMap: true);
			}
		}
		catch (Exception ex)
		{
			error = new AggregateException(error, ex);
		}
		AllInOnePlugin.Log?.LogError(Loc.T("portal.sessionFailed", error));
	}

	private static void PollCore()
	{
		if (_player != Player.m_localPlayer || _manager != ZDOMan.instance)
		{
			Cancel(closeMap: false);
			_latched = false;
			_player = Player.m_localPlayer;
			_manager = ZDOMan.instance;
		}
		if (_latched && _player != null && !_player.IsTeleporting())
		{
			Vector3 vector = _player.transform.position - _latchPosition;
			if (!WorldRange.Near(vector.x, vector.y, vector.z, 3f))
			{
				_latched = false;
			}
		}
		if (!Active)
		{
			return;
		}
		if (!SourceValid())
		{
			Cancel(closeMap: true);
		}
		else if (_waiting && Time.unscaledTime - _sentAt > 8f)
		{
			_player.Message(MessageHud.MessageType.Center, Loc.T("portal_map_server"));
			Cancel(closeMap: true);
		}
		else if (!_waiting && Time.unscaledTime - _sentAt >= 0.35f)
		{
			if (!_desired.IsNone())
			{
				Issue(_desired);
			}
			else if (Time.unscaledTime >= _refreshAt)
			{
				Issue(ZDOID.None);
			}
		}
	}

	internal static void Receive(bool valid, List<PortalMapEntry> entries)
	{
		try { ReceiveCore(valid, entries); }
		catch (Exception error) { DisableAfterError(error); }
	}

	private static void ReceiveCore(bool valid, List<PortalMapEntry> entries)
	{
		_waiting = false;
		if (!SourceValid())
		{
			Cancel(closeMap: true);
			return;
		}
		if (!valid)
		{
			_player.Message(MessageHud.MessageType.Center, Loc.T("portal_map_invalid"));
			Cancel(closeMap: true);
			return;
		}
		if (!_requestedDestination.IsNone())
		{
			if (entries.Count != 1 || entries[0].Id != _requestedDestination || entries[0].Id == _sourceId)
			{
				Cancel(closeMap: true);
			}
			else
			{
				Travel(entries[0]);
			}
			return;
		}
		_refreshAt = Time.unscaledTime + 2f;
		HashSet<ZDOID> hashSet = new HashSet<ZDOID>();
		foreach (PortalMapEntry entry in entries)
		{
			if (entry.Id == _sourceId)
			{
				continue;
			}
			hashSet.Add(entry.Id);
			string text = PortalMapNetwork.FilterTag(entry.Tag, entry.Author);
			if (string.IsNullOrEmpty(text))
			{
				text = Localization.instance.Localize("$piece_portal");
			}
			if (Pins.TryGetValue(entry.Id, out var value) && (value.m_name != text || value.m_pos != entry.Position))
			{
				_map.RemovePin(value);
				Pins.Remove(entry.Id);
				value = null;
			}
			if (value == null)
			{
				value = _map.AddPin(entry.Position, Minimap.PinType.Icon4, text, save: false, isChecked: false, 0L);
				GameObject prefab = ZNetScene.instance.GetPrefab(entry.Prefab);
				Piece piece = ((prefab == null) ? null : prefab.GetComponent<Piece>());
				if (piece != null && piece.m_icon != null)
				{
					value.m_icon = piece.m_icon;
				}
				Pins[entry.Id] = value;
			}
		}
		List<ZDOID> list = new List<ZDOID>();
		foreach (ZDOID key in Pins.Keys)
		{
			if (!hashSet.Contains(key))
			{
				list.Add(key);
			}
		}
		foreach (ZDOID item in list)
		{
			_map.RemovePin(Pins[item]);
			Pins.Remove(item);
		}
	}

	private static void Travel(PortalMapEntry entry)
	{
		if (!SourceValid())
		{
			Cancel(closeMap: true);
			return;
		}
		GameObject prefab = ZNetScene.instance.GetPrefab(entry.Prefab);
		TeleportWorld teleportWorld = ((prefab == null) ? null : prefab.GetComponent<TeleportWorld>());
		Quaternion rotation = entry.Rotation;
		float num = rotation.x * rotation.x + rotation.y * rotation.y + rotation.z * rotation.z + rotation.w * rotation.w;
		if (teleportWorld == null || !Game.instance.PortalPrefabHash.Contains(entry.Prefab) || !WorldRange.Finite(num) || num < 0.99f || num > 1.01f || !WorldRange.Finite(teleportWorld.m_exitDistance) || teleportWorld.m_exitDistance < 0f || teleportWorld.m_exitDistance > 20f)
		{
			Cancel(closeMap: true);
			return;
		}
		Vector3 pos = entry.Position + rotation * Vector3.forward * teleportWorld.m_exitDistance + Vector3.up;
		Vehicles.VehicleAuthority.SetSource(_source);
		bool started;
		try { started = _player.TeleportTo(pos, rotation, distantTeleport: true); }
		finally { Vehicles.VehicleAuthority.SetSource(null); }
		if (!started)
		{
			_desired = ZDOID.None;
			_player.Message(MessageHud.MessageType.Center, "$msg_blocked");
			return;
		}
		_latched = true;
		_latchPosition = entry.Position;
		if (Game.instance != null)
		{
			Game.instance.IncrementPlayerStat(PlayerStatType.PortalsUsed);
		}
		Cancel(closeMap: true);
	}

	internal static void Click(bool center = false)
	{
		if (!Active || Time.unscaledTime < _clickAfter || !_desired.IsNone() || !SourceValid())
		{
			return;
		}
		float num = float.PositiveInfinity;
		ZDOID desired = ZDOID.None;
		Vector2 vector = (center ? new Vector2((float)Screen.width / 2f, (float)Screen.height / 2f) : ((Vector2)ZInput.pointerPosition));
		foreach (KeyValuePair<ZDOID, Minimap.PinData> pin in Pins)
		{
			RectTransform uiElement = pin.Value.m_uiElement;
			if (uiElement == null || !uiElement.gameObject.activeInHierarchy)
			{
				continue;
			}
			Canvas componentInParent = uiElement.GetComponentInParent<Canvas>();
			Camera cam = ((componentInParent == null || componentInParent.renderMode == RenderMode.ScreenSpaceOverlay) ? null : componentInParent.worldCamera);
			if (RectTransformUtility.RectangleContainsScreenPoint(uiElement, vector, cam))
			{
				float sqrMagnitude = (RectTransformUtility.WorldToScreenPoint(cam, uiElement.position) - vector).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					desired = pin.Key;
				}
			}
		}
		if (!desired.IsNone())
		{
			_desired = desired;
			Poll();
		}
	}

	internal static void Cancel(bool closeMap)
	{
		if (!Active)
		{
			return;
		}
		_session = null;
		_waiting = false;
		_desired = (_requestedDestination = ZDOID.None);
		try
		{
			_consumeUntil = Time.unscaledTime + 0.35f;
			if (!(_map != null))
			{
				return;
			}
			foreach (Minimap.PinData value in Pins.Values)
			{
				_map.RemovePin(value);
			}
			if (_restoreFilter && _map == Minimap.instance && MapAccess.Visible(_map)[6])
			{
				ChangeFilter();
			}
			if (closeMap && _map == Minimap.instance && _map.m_mode == Minimap.MapMode.Large)
			{
				_map.SetMapMode(Minimap.MapMode.Small);
			}
		}
		finally
		{
			Pins.Clear();
			_source = null;
			_restoreFilter = false;
		}
	}

	private static void ChangeFilter()
	{
		_changingFilter = true;
		try
		{
			MapAccess.ToggleFilter(_map, Minimap.PinType.Icon4);
		}
		finally
		{
			_changingFilter = false;
		}
	}

	internal static void Draw()
	{
		if (Active && !(_map == null) && _map.m_mode == Minimap.MapMode.Large)
		{
			GUIStyle style = new GUIStyle(GameplayWindows.LabelStyle)
			{
				alignment = TextAnchor.MiddleCenter,
				richText = false
			};
			GUI.Box(new Rect(UiScale.Width / 2f - 290f, 55f, 580f, 66f), GUIContent.none);
			GUI.Label(new Rect(UiScale.Width / 2f - 280f, 59f, 560f, 55f), Loc.T("portal_map_select") + "\n" + (_waiting ? "…" : Pins.Count.ToString()), style);
		}
	}
}
