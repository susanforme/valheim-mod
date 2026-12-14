// Adapted from OdinPlus TeleportCarts 0.3.0. See Modules.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using UnityEngine;
using AllInOne.Vehicles.Controls;

namespace AllInOne.Vehicles.Carts;

internal static class CartShortcutInput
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

	private readonly struct ShortcutContext(ShortcutTargetKind kind, Player player, Vagon cart, TeleportWorld portal, Teleport dungeon, bool attached = false)
	{
		public bool Attached { get; } = attached;

		public ShortcutTargetKind Kind { get; } = kind;

		public Player Player { get; } = player;

		public Vagon Cart { get; } = cart;

		public TeleportWorld Portal { get; } = portal;

		public Teleport Dungeon { get; } = dungeon;

		public bool Eligible
		{
			get
			{
				if (Kind != ShortcutTargetKind.None && Player != null)
				{
					return Cart != null;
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

	private static Vagon _targetPortalCart;

	private static FieldInfo _targetPortalTeleportingField;

	private static bool _reportedUnbound;

	public static bool TrySuppress(string buttonName, ButtonQueryKind kind)
	{
		KeyboardShortcut teleportCartHotkey = CartsModule.TeleportCartHotkey;
		if (teleportCartHotkey.MainKey == KeyCode.None)
		{
			Consumption.Reset();
			PressGate.Reset();
			return false;
		}
		int frameCount = Time.frameCount;
		bool keyDown = Input.GetKeyDown(teleportCartHotkey.MainKey);
		bool key = Input.GetKey(teleportCartHotkey.MainKey);
		bool keyUp = Input.GetKeyUp(teleportCartHotkey.MainKey);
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
			Consumption.ShouldSuppress(new ShortcutButtonQuery(buttonName, teleportCartHotkey.MainKey.ToString(), kind, frameCount, contextEligible: false, actionMatchesShortcut: false, mainKeyPressed: false, mainKeyHeld: false, mainKeyReleased: false));
			if (!Consumption.RequiresInspectionForFrame(frameCount))
			{
				return false;
			}
		}
		IReadOnlyList<string> effectiveControlPaths = ZInputShortcutBindings.GetEffectiveControlPaths(GetButtonDef, buttonName);
		IReadOnlyList<string> activeControlPaths = ZInputShortcutBindings.GetActiveControlPaths(GetButtonDef, buttonName);
		bool actionMatchesShortcut = ShortcutBindingMatcher.MatchesKeyboardShortcut(effectiveControlPaths, activeControlPaths, teleportCartHotkey.MainKey.ToString(), keyDown || key || keyUp, (kind == ButtonQueryKind.Down) ? ModifiersHeld(teleportCartHotkey) : NoModifiersRequired(), kind != ButtonQueryKind.Down);
		ShortcutContext context = ((kind == ButtonQueryKind.Down && ShortcutInputWorkGate.ShouldCaptureContext(actionMatchesShortcut, keyDown, Consumption.IsConsuming)) ? GetContext(frameCount) : default(ShortcutContext));
		bool num = Consumption.ShouldSuppress(new ShortcutButtonQuery(buttonName, teleportCartHotkey.MainKey.ToString(), kind, frameCount, context.Eligible, actionMatchesShortcut, keyDown, key, keyUp));
		if (num && kind == ButtonQueryKind.Down && PressGate.ShouldStart(keyDown, key) && context.Eligible && _armedFrame != frameCount && _executedFrame != frameCount)
		{
			Arm(frameCount, context);
		}
		return num;
	}

	public static void ProcessPlayerUpdate(Player player)
	{
		if (_targetPortalCart != null && !IsTargetPortalMapTeleporting())
		{
			CartTransport.ClearTargetPortalHotkey(_targetPortalCart);
			_targetPortalCart = null;
		}
		int frameCount = Time.frameCount;
		KeyboardShortcut teleportCartHotkey = CartsModule.TeleportCartHotkey;
		if (teleportCartHotkey.MainKey == KeyCode.None)
		{
			if (!_reportedUnbound && CartsModule.DiagnosticsEnabled)
			{
				CartsModule.LogDiagnostic("hotkey-binding main=None modifiers=none outcome=hotkey-unbound");
				_reportedUnbound = true;
			}
		}
		else
		{
			_reportedUnbound = false;
		}
		if (teleportCartHotkey.MainKey == KeyCode.None || !Input.GetKey(teleportCartHotkey.MainKey))
		{
			PressGate.Reset();
		}
		bool flag = teleportCartHotkey.MainKey != KeyCode.None && Input.GetKeyDown(teleportCartHotkey.MainKey);
		bool flag2 = flag && IsRawShortcutDown(teleportCartHotkey);
		string reason = "not-armed";
		bool? usableHoverTarget = null;
		if (_armedFrame == frameCount)
		{
			reason = "eligible-armed";
			if (_armedContext.Player == player)
			{
				usableHoverTarget = _armedContext.Eligible;
			}
		}
		else if (_executedFrame == frameCount)
		{
			reason = "already-executed";
		}
		else if (flag2 && PressGate.ShouldStart(flag, Input.GetKey(teleportCartHotkey.MainKey)))
		{
			ShortcutContext context = CaptureContext(out reason, out usableHoverTarget);
			if (context.Eligible)
			{
				Arm(frameCount, context);
				reason = "eligible-armed";
			}
		}
		else if (flag2)
		{
			reason = "press-gate-closed";
		}
		if (flag && CartsModule.DiagnosticsEnabled && (usableHoverTarget ?? CartTransport.TryGetHotkeyTransition(player, out var _)))
		{
			bool allHeld;
			string arg = FormatModifierState(teleportCartHotkey, out allHeld);
			if (!CartsModule.IsEnabled)
			{
				reason = "module-disabled";
			}
			else if (!CartsModule.IsHotkeyConfigured)
			{
				reason = "hotkey-unbound";
			}
			else if (!allHeld)
			{
				reason = "modifier-missing";
			}
			else if (!flag2)
			{
				reason = "shortcut-not-matched";
			}
			CartsModule.LogDiagnostic($"hotkey-press main={teleportCartHotkey.MainKey}:down modifiers={arg} outcome={reason}");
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
		if (armedContext.Eligible && !(armedContext.Cart == null))
		{
			if (armedContext.Attached)
			{
				ExecuteAttached(player, armedContext);
			}
			else if (armedContext.Kind == ShortcutTargetKind.Portal && armedContext.Portal != null)
			{
				ExecutePortal(player, armedContext.Cart, armedContext.Portal);
			}
			else if (armedContext.Kind == ShortcutTargetKind.Dungeon && armedContext.Dungeon != null)
			{
				ExecuteDungeon(player, armedContext.Cart, armedContext.Dungeon);
			}
		}
	}

	private static void ExecutePortal(Player player, Vagon cart, TeleportWorld portal)
	{
		VehicleAuthority.RememberSource(portal);
		if (!CartTransport.IsCurrentShortcutTarget(player, cart, portal, null, CartTransitionKind.Portal))
		{
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "context-invalidated", cart);
			return;
		}
		bool allowAllItems = portal.m_allowAllItems;
		if (!CartTransport.CartIsTeleportable(cart, allowAllItems))
		{
			ShowCenterMessage(Loc.T("CartShortcutInput.Cannot_teleport_with_cart_its_cargo_contains"));
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(player, CartTransitionKind.Portal, "hotkey-blocked-cargo", cart, false));
			return;
		}
		if (CartTransport.IsWorldTeleportBlocked())
		{
			ShowCenterMessage(Loc.T("CartShortcutInput.The_world_settings_do_not_allow_teleporting"));
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "world-blocked", cart);
			return;
		}
		if (IsTargetPortalMapTeleporting())
		{
			if (!CartTransport.IsCurrentShortcutTarget(player, cart, portal, null, CartTransitionKind.Portal))
			{
				LogHotkeyOutcome(player, CartTransitionKind.Portal, "context-invalidated", cart);
				return;
			}
			CartTransport.SetTeleportOrigin(cart.transform.position);
			CartTransport.SetExplicitTargetCart(cart);
			_targetPortalCart = cart;
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "targetportal-picker-active", cart);
			return;
		}
		if (InvokeTargetPortalPrefix(player, portal) == TargetPortalPrefixResult.PickerOpened)
		{
			if (!CartTransport.IsCurrentShortcutTarget(player, cart, portal, null, CartTransitionKind.Portal))
			{
				LogHotkeyOutcome(player, CartTransitionKind.Portal, "context-invalidated", cart);
				return;
			}
			CartTransport.SetTeleportOrigin(cart.transform.position);
			CartTransport.SetExplicitTargetCart(cart);
			_targetPortalCart = cart;
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "targetportal-picker-opened", cart);
			return;
		}
		Vector3 position = portal.transform.position;
		if (!CartTransport.IsPlacementSafe(cart, position, portal.transform.rotation, out string failureReason))
		{
			CartsModule.Log.LogWarning(CartTransportDiagnostics.Event(player, CartTransitionKind.Portal, "hotkey-blocked-placement", cart, false) + " reason=" + failureReason);
			ShowCenterMessage(Loc.T("CartShortcutInput.Cannot_teleport_with_the_cart_the_destination"));
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(player, CartTransitionKind.Portal, "hotkey-blocked-placement", cart, false));
		}
		else if (!CartTransport.IsCurrentShortcutTarget(player, cart, portal, null, CartTransitionKind.Portal))
		{
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "context-invalidated", cart);
		}
		else
		{
			CartTransport.SetTeleportOrigin(cart.transform.position);
			CartTransport.SetExplicitTargetCart(cart);
			LogHotkeyOutcome(player, CartTransitionKind.Portal, "portal-invoked", cart);
			portal.Teleport(player);
		}
	}

	private static void ExecuteAttached(Player player, ShortcutContext context)
	{
		CartTransitionKind transition = ((context.Kind != ShortcutTargetKind.Portal) ? CartTransport.GetDungeonHoverTransitionKind() : CartTransitionKind.Portal);
		Vagon cart = context.Cart;
		if (!IsCurrentAttachedShortcutTarget(player, context, transition))
		{
			LogHotkeyOutcome(player, transition, "attached-context-invalidated", cart);
		}
		else if (context.Kind == ShortcutTargetKind.Portal && context.Portal != null)
		{
			if (IsTargetPortalMapTeleporting())
			{
				LogHotkeyOutcome(player, transition, "attached-targetportal-picker-active", cart);
				return;
			}
			if (InvokeTargetPortalPrefix(player, context.Portal) == TargetPortalPrefixResult.PickerOpened)
			{
				LogHotkeyOutcome(player, transition, "attached-targetportal-picker-opened", cart);
				return;
			}
			LogHotkeyOutcome(player, transition, "attached-portal-invoked", cart);
			context.Portal.Teleport(player);
		}
		else if (context.Kind == ShortcutTargetKind.Dungeon && context.Dungeon != null)
		{
			bool flag = context.Dungeon.Interact(player, hold: false, alt: false);
			LogHotkeyOutcome(player, transition, flag ? "attached-interaction-started" : "attached-interaction-rejected", cart);
		}
	}

	private static bool IsCurrentAttachedShortcutTarget(Player player, ShortcutContext context, CartTransitionKind transition)
	{
		if (player == null || player.IsDead() || !CartsModule.IsEnabled || !CartsModule.IsHotkeyConfigured || IsUiBlocking() || !CartsModule.Policy.IsTransitionEnabled(transition, CartsModule.BasementsInstalled) || !CartTransport.TryGetAttachedOrMountCart(player, CartsModule.Policy, out Vagon cart) || (object)cart != context.Cart)
		{
			return false;
		}
		GameObject hovering = player.m_hovering;
		if (context.Kind != ShortcutTargetKind.Portal)
		{
			if (context.Dungeon != null && context.Dungeon.m_targetPoint != null && hovering != null)
			{
				return (object)hovering.GetComponentInParent<Teleport>() == context.Dungeon;
			}
			return false;
		}
		if (context.Portal != null && context.Portal.TargetFound() && hovering != null)
		{
			return (object)hovering.GetComponentInParent<TeleportWorld>() == context.Portal;
		}
		return false;
	}

	private static void ExecuteDungeon(Player player, Vagon cart, Teleport dungeon)
	{
		CartTransitionKind dungeonHoverTransitionKind = CartTransport.GetDungeonHoverTransitionKind();
		if (!CartTransport.IsCurrentShortcutTarget(player, cart, null, dungeon, dungeonHoverTransitionKind))
		{
			LogHotkeyOutcome(player, dungeonHoverTransitionKind, "context-invalidated", cart);
			return;
		}
		CartTransport.EnterDungeonTransition();
		CartTransport.SetTeleportOrigin(cart.transform.position);
		CartTransport.SetExplicitTargetCart(cart);
		if (!dungeon.Interact(player, hold: false, alt: false))
		{
			CartTransport.ClearDungeonTransition();
			CartTransport.ClearExplicitTargetCart();
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(player, CartTransitionKind.Dungeon, "hotkey-interaction-rejected", cart, false));
		}
		else
		{
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(player, CartTransitionKind.Dungeon, "hotkey-interaction-started", cart, false));
		}
	}

	private static ShortcutContext GetContext(int frame)
	{
		string reason;
		bool? usableHoverTarget;
		return CaptureContext(out reason, out usableHoverTarget);
	}

	private static ShortcutContext CaptureContext(out string reason, out bool? usableHoverTarget)
	{
		reason = "player-missing-or-dead";
		usableHoverTarget = null;
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead())
		{
			return default(ShortcutContext);
		}
		if (!CartsModule.IsEnabled || !CartsModule.IsHotkeyConfigured)
		{
			reason = ((!CartsModule.IsEnabled) ? "module-disabled" : "hotkey-unbound");
			return default(ShortcutContext);
		}
		CartTransitionKind kind;
		bool flag = CartTransport.TryGetHotkeyTransition(localPlayer, out kind);
		usableHoverTarget = flag;
		reason = "hover-target-unusable";
		if (!flag)
		{
			return default(ShortcutContext);
		}
		bool flag2 = flag && CartsModule.Policy.IsTransitionEnabled(kind, CartsModule.BasementsInstalled);
		reason = "transition-disabled";
		if (!flag2)
		{
			return default(ShortcutContext);
		}
		reason = "ui-blocking";
		if (!ShortcutInputWorkGate.ShouldDiscoverTransport(playerAlive: true, moduleEnabled: true, hotkeyConfigured: true, flag2, flag, uiAllowsInput: true) || IsUiBlocking())
		{
			return default(ShortcutContext);
		}
		Vagon cart;
		bool flag3 = CartTransport.TryGetAttachedOrMountCart(localPlayer, CartsModule.Policy, out cart);
		reason = "no-nearby-unattached-cart";
		if (!flag3 && !CartTransport.TryGetClosestUnattached(localPlayer, CartsModule.Policy, out cart))
		{
			return default(ShortcutContext);
		}
		GameObject hovering = localPlayer.m_hovering;
		reason = "hover-target-lost";
		if (hovering == null)
		{
			return default(ShortcutContext);
		}
		TeleportWorld componentInParent = hovering.GetComponentInParent<TeleportWorld>();
		if (componentInParent != null && componentInParent.TargetFound())
		{
			reason = (flag3 ? "eligible-armed-attached" : "eligible-armed");
			return new ShortcutContext(ShortcutTargetKind.Portal, localPlayer, cart, componentInParent, null, flag3);
		}
		Teleport componentInParent2 = hovering.GetComponentInParent<Teleport>();
		if (componentInParent2 != null && componentInParent2.m_targetPoint != null)
		{
			reason = (flag3 ? "eligible-armed-attached" : "eligible-armed");
		}
		if (!(componentInParent2 != null) || !(componentInParent2.m_targetPoint != null))
		{
			return default(ShortcutContext);
		}
		return new ShortcutContext(ShortcutTargetKind.Dungeon, localPlayer, cart, null, componentInParent2, flag3);
	}

	private static bool CanStartShortcut()
	{
		Player localPlayer = Player.m_localPlayer;
		if (localPlayer == null || localPlayer.IsDead() || !CartsModule.IsEnabled || !CartsModule.IsHotkeyConfigured)
		{
			return false;
		}
		if (!CartTransport.TryGetHotkeyTransition(localPlayer, out var kind))
		{
			return false;
		}
		bool transitionEnabled = CartsModule.Policy.IsTransitionEnabled(kind, CartsModule.BasementsInstalled);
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
			CartsModule.Log.LogWarning($"Could not open TargetPortal's picker from the cart hotkey: {ex.InnerException ?? ex}");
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

	private static string FormatModifierState(KeyboardShortcut shortcut, out bool allHeld)
	{
		List<string> list = new List<string>();
		allHeld = true;
		foreach (KeyCode modifier in shortcut.Modifiers)
		{
			bool key = Input.GetKey(modifier);
			list.Add(string.Format("{0}:{1}", modifier, key ? "held" : "up"));
			allHeld &= key;
		}
		if (list.Count != 0)
		{
			return string.Join(",", list);
		}
		return "none";
	}

	private static void LogHotkeyOutcome(Player player, CartTransitionKind transition, string outcome, Vagon cart)
	{
		if (CartsModule.DiagnosticsEnabled)
		{
			CartsModule.LogDiagnostic(CartTransportDiagnostics.Event(player, transition, "hotkey-" + outcome, cart, false));
		}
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
