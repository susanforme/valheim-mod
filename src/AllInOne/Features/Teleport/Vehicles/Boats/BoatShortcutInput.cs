// Adapted from OdinPlus TeleportBoats 0.1.8. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.Vehicles.Controls;

namespace AllInOne.Vehicles.Boats;

internal static class BoatShortcutInput
{
	private enum TargetPortalPrefixResult
	{
		Unavailable,
		PickerOpened,
		AllowVanilla
	}

	private enum ShortcutTargetKind
	{
		None,
		Portal,
		Dungeon
	}

	private readonly struct ShortcutContext(ShortcutTargetKind kind, Player player, Ship boat, TeleportWorld portal, Teleport dungeon)
	{
		public ShortcutTargetKind Kind { get; } = kind;

		public Player Player { get; } = player;

		public Ship Boat { get; } = boat;

		public TeleportWorld Portal { get; } = portal;

		public Teleport Dungeon { get; } = dungeon;

		public bool Eligible
		{
			get
			{
				if (Kind != ShortcutTargetKind.None && Player != null)
				{
					return Boat != null;
				}
				return false;
			}
		}
	}

	private static readonly ShortcutConsumptionState Consumption = new ShortcutConsumptionState();

	private static readonly ShortcutPressGate PressGate = new ShortcutPressGate();

	private static int _armedFrame = -1;

	private static int _executedFrame = -1;

	private static ShortcutContext _armedContext;

	private static string _targetPortalAttemptId;

	private static FieldInfo _targetPortalTeleportingField;

	public static bool TrySuppress(string buttonName, ButtonQueryKind kind)
	{
		KeyboardShortcut teleportBoatHotkey = BoatsModule.TeleportBoatHotkey;
		if (teleportBoatHotkey.MainKey == KeyCode.None)
		{
			Consumption.Reset();
			PressGate.Reset();
			return false;
		}
		int frameCount = Time.frameCount;
		bool keyDown = Input.GetKeyDown(teleportBoatHotkey.MainKey);
		bool key = Input.GetKey(teleportBoatHotkey.MainKey);
		bool keyUp = Input.GetKeyUp(teleportBoatHotkey.MainKey);
		bool flag = kind == ButtonQueryKind.Down && keyDown;
		bool flag2 = Consumption.RequiresInspectionForFrame(frameCount);
		bool isConsuming = Consumption.IsConsuming;
		if (!flag && !isConsuming && !flag2)
		{
			return false;
		}
		if (!ShortcutInputWorkGate.ShouldInspectBindings(flag && !isConsuming && CanStartShortcut(), flag, isConsuming, flag2))
		{
			return false;
		}
		if (!keyDown && !key && !keyUp && isConsuming)
		{
			Consumption.ShouldSuppress(new ShortcutButtonQuery(buttonName, teleportBoatHotkey.MainKey.ToString(), kind, frameCount, contextEligible: false, actionMatchesShortcut: false, mainKeyPressed: false, mainKeyHeld: false, mainKeyReleased: false));
			if (!Consumption.RequiresInspectionForFrame(frameCount))
			{
				return false;
			}
		}
		IReadOnlyList<string> effectiveControlPaths = ZInputShortcutBindings.GetEffectiveControlPaths(GetButtonDef, buttonName);
		IReadOnlyList<string> activeControlPaths = ZInputShortcutBindings.GetActiveControlPaths(GetButtonDef, buttonName);
		bool actionMatchesShortcut = ShortcutBindingMatcher.MatchesKeyboardShortcut(effectiveControlPaths, activeControlPaths, teleportBoatHotkey.MainKey.ToString(), keyDown || key || keyUp, (kind == ButtonQueryKind.Down) ? ModifiersHeld(teleportBoatHotkey) : NoModifiersRequired(), kind != ButtonQueryKind.Down);
		ShortcutContext context = ((kind == ButtonQueryKind.Down && ShortcutInputWorkGate.ShouldCaptureContext(actionMatchesShortcut, keyDown, Consumption.IsConsuming)) ? GetContext(frameCount) : default(ShortcutContext));
		bool num = Consumption.ShouldSuppress(new ShortcutButtonQuery(buttonName, teleportBoatHotkey.MainKey.ToString(), kind, frameCount, context.Eligible, actionMatchesShortcut, keyDown, key, keyUp));
		if (num && kind == ButtonQueryKind.Down && PressGate.ShouldStart(keyDown, key) && context.Eligible && _armedFrame != frameCount && _executedFrame != frameCount)
		{
			Arm(frameCount, context);
		}
		return num;
	}

	public static void ProcessPlayerUpdate(Player player)
	{
		if (_targetPortalAttemptId != null && !IsTargetPortalMapTeleporting())
		{
			BoatTransport.ClearUncompletedAttempt(_targetPortalAttemptId);
			_targetPortalAttemptId = null;
		}
		int frameCount = Time.frameCount;
		KeyboardShortcut teleportBoatHotkey = BoatsModule.TeleportBoatHotkey;
		if (teleportBoatHotkey.MainKey == KeyCode.None || !Input.GetKey(teleportBoatHotkey.MainKey))
		{
			PressGate.Reset();
		}
		if (_armedFrame != frameCount && _executedFrame != frameCount && IsRawShortcutDown(teleportBoatHotkey) && PressGate.ShouldStart(Input.GetKeyDown(teleportBoatHotkey.MainKey), Input.GetKey(teleportBoatHotkey.MainKey)))
		{
			ShortcutContext context = GetContext(frameCount);
			if (context.Eligible)
			{
				Arm(frameCount, context);
			}
		}
		ExecuteArmed(player);
	}

	private static void ExecuteArmed(Player player)
	{
		int frameCount = Time.frameCount;
		if (_armedFrame != frameCount || _armedContext.Player != player || _executedFrame == frameCount)
		{
			return;
		}
		ShortcutContext armedContext = _armedContext;
		_armedFrame = -1;
		_armedContext = default(ShortcutContext);
		_executedFrame = frameCount;
		if (armedContext.Eligible && !(armedContext.Boat == null))
		{
			if (armedContext.Kind == ShortcutTargetKind.Portal && armedContext.Portal != null)
			{
				ExecutePortal(player, armedContext.Boat, armedContext.Portal);
			}
			else if (armedContext.Kind == ShortcutTargetKind.Dungeon && armedContext.Dungeon != null)
			{
				ExecuteDungeon(player, armedContext.Boat, armedContext.Dungeon);
			}
		}
	}

	private static void ExecutePortal(Player player, Ship boat, TeleportWorld portal)
	{
		VehicleAuthority.RememberSource(portal);
		if (!BoatTransport.IsCurrentShortcutTarget(player, boat, portal, null, BoatTransitionKind.Portal))
		{
			return;
		}
		if (!BoatTransport.BoatIsTeleportable(boat, portal.m_allowAllItems))
		{
			BoatTransport.RejectAttempt(player, boat, BoatTransitionKind.Portal, portal.transform.position, "hotkey-blocked-cargo");
			VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Event(player, BoatTransitionKind.Portal, "hotkey-blocked-cargo", boat));
		}
		else if (!BoatsModule.Policy.IsTransitionEnabled(BoatTransitionKind.Portal))
		{
			BoatTransport.RejectAttempt(player, boat, BoatTransitionKind.Portal, portal.transform.position, "hotkey-skipped-policy");
			VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Event(player, BoatTransitionKind.Portal, "hotkey-skipped-policy", boat));
		}
		else if (BoatTransport.IsWorldTeleportBlocked())
		{
			BoatTransport.RejectAttempt(player, boat, BoatTransitionKind.Portal, portal.transform.position, "hotkey-blocked-world");
			ShowCenterMessage(Loc.T("BoatShortcutInput.The_world_settings_do_not_allow_teleporting"));
		}
		else if (IsTargetPortalMapTeleporting())
		{
			if (BoatTransport.IsCurrentShortcutTarget(player, boat, portal, null, BoatTransitionKind.Portal))
			{
				_targetPortalAttemptId = BoatTransport.BeginExplicitAttempt(player, boat, BoatTransitionKind.Portal, portal.transform.position);
			}
		}
		else
		{
			if (!BoatTransport.IsCurrentShortcutTarget(player, boat, portal, null, BoatTransitionKind.Portal))
			{
				return;
			}
			string text = BoatTransport.BeginExplicitAttempt(player, boat, BoatTransitionKind.Portal, portal.transform.position);
			if (InvokeTargetPortalPrefix(player, portal) != TargetPortalPrefixResult.PickerOpened)
			{
				try
				{
					portal.Teleport(player);
					return;
				}
				finally
				{
					BoatTransport.ClearUncompletedAttempt(text);
				}
			}
			_targetPortalAttemptId = text;
		}
	}

	private static void ExecuteDungeon(Player player, Ship boat, Teleport dungeon)
	{
		if (!BoatTransport.IsCurrentShortcutTarget(player, boat, null, dungeon, BoatTransitionKind.Dungeon))
		{
			return;
		}
		if (!BoatsModule.Policy.IsTransitionEnabled(BoatTransitionKind.Dungeon))
		{
			BoatTransport.RejectAttempt(player, boat, BoatTransitionKind.Dungeon, dungeon.m_targetPoint.transform.position, "hotkey-skipped-policy");
			VehicleModule.Diagnostics?.Write(BoatTransportDiagnostics.Event(player, BoatTransitionKind.Dungeon, "hotkey-skipped-policy", boat));
		}
		else if (BoatTransport.IsWorldTeleportBlocked())
		{
			BoatTransport.RejectAttempt(player, boat, BoatTransitionKind.Dungeon, dungeon.m_targetPoint.transform.position, "hotkey-blocked-world");
			ShowCenterMessage(Loc.T("BoatShortcutInput.The_world_settings_do_not_allow_teleporting"));
		}
		else if (BoatTransport.IsCurrentShortcutTarget(player, boat, null, dungeon, BoatTransitionKind.Dungeon))
		{
			string attemptId = BoatTransport.BeginExplicitAttempt(player, boat, BoatTransitionKind.Dungeon, dungeon.m_targetPoint.transform.position);
			try
			{
				dungeon.Interact(player, hold: false, alt: false);
			}
			finally
			{
				BoatTransport.ClearUncompletedAttempt(attemptId);
			}
		}
	}

	private static ShortcutContext GetContext(int frame)
	{
		return CaptureContext();
	}

	private static ShortcutContext CaptureContext()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || !BoatsModule.IsEnabled || !BoatsModule.IsHotkeyConfigured)
		{
			return default(ShortcutContext);
		}
		BoatTransitionKind kind;
		bool flag = BoatTransport.TryGetHotkeyTransition(localPlayer, out kind);
		bool transitionEnabled = flag && BoatsModule.Policy.IsTransitionEnabled(kind);
		if (!ShortcutInputWorkGate.ShouldDiscoverTransport(playerAlive: true, moduleEnabled: true, hotkeyConfigured: true, transitionEnabled, flag, uiAllowsInput: true) || IsUiBlocking())
		{
			return default(ShortcutContext);
		}
		if (!BoatTransport.TryGetNearestBoat(localPlayer, BoatsModule.Policy, out Ship boat))
		{
			return default(ShortcutContext);
		}
		GameObject hovering = localPlayer.m_hovering;
		if (hovering == null)
		{
			return default(ShortcutContext);
		}
		TeleportWorld componentInParent = hovering.GetComponentInParent<TeleportWorld>();
		if (componentInParent != null && componentInParent.TargetFound())
		{
			return new ShortcutContext(ShortcutTargetKind.Portal, localPlayer, boat, componentInParent, null);
		}
		Teleport componentInParent2 = hovering.GetComponentInParent<Teleport>();
		if (!(componentInParent2 != null) || !(componentInParent2.m_targetPoint != null))
		{
			return default(ShortcutContext);
		}
		return new ShortcutContext(ShortcutTargetKind.Dungeon, localPlayer, boat, null, componentInParent2);
	}

	private static bool CanStartShortcut()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || !BoatsModule.IsEnabled || !BoatsModule.IsHotkeyConfigured)
		{
			return false;
		}
		if (!BoatTransport.TryGetHotkeyTransition(localPlayer, out var kind))
		{
			return false;
		}
		bool transitionEnabled = BoatsModule.Policy.IsTransitionEnabled(kind);
		if (ShortcutInputWorkGate.ShouldDiscoverTransport(playerAlive: true, moduleEnabled: true, hotkeyConfigured: true, transitionEnabled, usableHoverTarget: true, uiAllowsInput: true))
		{
			return !IsUiBlocking();
		}
		return false;
	}

	private static object GetButtonDef(string buttonName)
	{
		if (ZInput.instance == null)
		{
			return null;
		}
		return ZInput.instance.GetButtonDef(buttonName);
	}

	private static bool IsTargetPortalMapTeleporting()
	{
		if ((object)_targetPortalTeleportingField == null)
		{
			_targetPortalTeleportingField = FindTargetPortalTeleportingField();
		}
		object obj = _targetPortalTeleportingField?.GetValue(null);
		if (obj is bool)
		{
			return (bool)obj;
		}
		return false;
	}

	private static TargetPortalPrefixResult InvokeTargetPortalPrefix(Player player, TeleportWorld portal)
	{
		if (!Chainloader.PluginInfos.ContainsKey("org.bepinex.plugins.targetportal"))
		{
			return TargetPortalPrefixResult.Unavailable;
		}
		Type type = FindTargetPortalMapType();
		MethodInfo methodInfo = FindTargetPortalPrefix(type);
		if (type == null || methodInfo == null || !TryGetTargetPortalTriggerContext(player, portal, out TeleportWorldTrigger trigger, out Collider playerCollider))
		{
			return TargetPortalPrefixResult.Unavailable;
		}
		try
		{
			object obj = methodInfo.Invoke(null, new object[2] { trigger, playerCollider });
			if (obj is bool && (bool)obj)
			{
				return TargetPortalPrefixResult.AllowVanilla;
			}
			return IsTargetPortalMapTeleporting() ? TargetPortalPrefixResult.PickerOpened : TargetPortalPrefixResult.Unavailable;
		}
		catch (TargetInvocationException ex)
		{
			BoatsModule.Log.LogWarning($"Could not open TargetPortal's picker from the boat hotkey: {ex.InnerException ?? ex}");
			return IsTargetPortalMapTeleporting() ? TargetPortalPrefixResult.PickerOpened : TargetPortalPrefixResult.Unavailable;
		}
	}

	private static Type FindTargetPortalMapType()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type = assemblies[i].GetType("TargetPortal.Map", throwOnError: false);
			if (type != null)
			{
				return type;
			}
		}
		return null;
	}

	private static MethodInfo FindTargetPortalPrefix(Type mapType)
	{
		if (mapType == null)
		{
			return null;
		}
		Type[] nestedTypes = mapType.GetNestedTypes(BindingFlags.Public | BindingFlags.NonPublic);
		foreach (Type type in nestedTypes)
		{
			if (!(type.Name != "OpenMapOnPortalEnter"))
			{
				MethodInfo method = type.GetMethod("Prefix", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
				ParameterInfo[] array = method?.GetParameters();
				if (method?.ReturnType == typeof(bool) && array != null && array.Length == 2 && array[0].ParameterType == typeof(TeleportWorldTrigger) && array[1].ParameterType == typeof(Collider))
				{
					return method;
				}
			}
		}
		return null;
	}

	private static bool TryGetTargetPortalTriggerContext(Player player, TeleportWorld portal, out TeleportWorldTrigger trigger, out Collider playerCollider)
	{
		trigger = null;
		playerCollider = null;
		if (player == null || player != Player.m_localPlayer || portal == null || !portal.gameObject.activeInHierarchy)
		{
			return false;
		}
		Collider[] componentsInChildren = player.GetComponentsInChildren<Collider>(includeInactive: true);
		foreach (Collider collider in componentsInChildren)
		{
			if (collider != null && collider.enabled && collider.gameObject.activeInHierarchy && collider.GetComponent<Player>() == player)
			{
				playerCollider = collider;
				break;
			}
		}
		if (playerCollider == null)
		{
			return false;
		}
		TeleportWorldTrigger[] componentsInChildren2 = portal.GetComponentsInChildren<TeleportWorldTrigger>(includeInactive: true);
		foreach (TeleportWorldTrigger teleportWorldTrigger in componentsInChildren2)
		{
			Collider collider2 = ((teleportWorldTrigger != null) ? teleportWorldTrigger.GetComponent<Collider>() : null);
			if (!(teleportWorldTrigger == null) && !(collider2 == null) && collider2.enabled && collider2.isTrigger && teleportWorldTrigger.gameObject.activeInHierarchy && !(teleportWorldTrigger.transform.parent == null) && !(teleportWorldTrigger.GetComponentInParent<TeleportWorld>() != portal))
			{
				trigger = teleportWorldTrigger;
				return true;
			}
		}
		return false;
	}

	private static FieldInfo FindTargetPortalTeleportingField()
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			FieldInfo fieldInfo = assemblies[i].GetType("TargetPortal.Map", throwOnError: false)?.GetField("Teleporting", BindingFlags.Static | BindingFlags.Public);
			if (fieldInfo?.FieldType == typeof(bool))
			{
				return fieldInfo;
			}
		}
		return null;
	}

	private static IEnumerable<bool> ModifiersHeld(KeyboardShortcut shortcut)
	{
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			yield return Input.GetKey(modifier);
		}
	}

	private static IEnumerable<bool> NoModifiersRequired()
	{
		yield break;
	}

	private static bool IsRawShortcutDown(KeyboardShortcut shortcut)
	{
		if (shortcut.MainKey == KeyCode.None || !Input.GetKeyDown(shortcut.MainKey))
		{
			return false;
		}
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			if (!Input.GetKey(modifier))
			{
				return false;
			}
		}
		return true;
	}

	private static void Arm(int frame, ShortcutContext context)
	{
		_armedFrame = frame;
		_armedContext = context;
	}

	internal static bool IsUiBlocking()
	{
		if (!ConfigActions.ManagerOpen && (!(Chat.instance != null) || !Chat.instance.HasFocus()) && !Menu.IsVisible() && !SingletonBool("InventoryGui", "instance", "IsVisible") && !SingletonBool("Console", "instance", "IsVisible") && !SingletonBool("TextInput", "instance", "IsVisible") && !SingletonBool("TextInput", "instance", "HasFocus"))
		{
			return GameplayWindows.AnyOpen;
		}
		return true;
	}

	private static bool SingletonBool(string typeName, string instanceName, string memberName)
	{
		Type type = typeof(Player).Assembly.GetType(typeName) ?? typeof(ShortcutConsumptionState).Assembly.GetType(typeName);
		if (type == null)
		{
			return false;
		}
		object obj = null;
		if (instanceName != null)
		{
			obj = type.GetProperty(instanceName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null) ?? type.GetField(instanceName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(null);
			if (obj == null)
			{
				return false;
			}
		}
		MethodInfo method = type.GetMethod(memberName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic, null, Type.EmptyTypes, null);
		if (method?.ReturnType == typeof(bool))
		{
			return (bool)method.Invoke(obj, null);
		}
		PropertyInfo property = type.GetProperty(memberName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (property?.PropertyType == typeof(bool))
		{
			return (bool)property.GetValue(obj);
		}
		FieldInfo field = type.GetField(memberName, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
		if (field?.FieldType == typeof(bool))
		{
			return (bool)field.GetValue(obj);
		}
		return false;
	}

	private static void ShowCenterMessage(string key)
	{
		if (MessageHud.instance != null && Localization.instance != null)
		{
			MessageHud.instance.ShowMessage(MessageHud.MessageType.Center, Localization.instance.Localize(key));
		}
	}
}
