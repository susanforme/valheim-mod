using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Sailing;

internal static class SailingModule
{
	private static readonly global::LongshipUpgrades.LongshipUpgrades Upgrades = new();
	private const string Section = "Sailing - Ships";
	internal static ConfigEntry<bool> AnchorEnabled, RowEnabled;
	internal static ConfigEntry<float> MaxRowSpeedRatio, StaminaCost;
	private static ConfigEntry<bool> showRudder;
	private static ConfigEntry<KeyboardShortcut> anchorShortcut;
	private static Ship rowShip;
	private static float nextStroke;
	private static int gear, pendingGearChange, anchorFrame = -1;
	private static bool forwardHeld, backwardHeld;
	internal static int SelectedGear => gear;

	internal static void Initialize()
	{
		Upgrades.Initialize();
		AnchorEnabled = Bind("Anchor", true, Loc.T("sailing.config.anchor"), Loc.T("sailing.config.anchor.help"));
		RowEnabled = Bind("Rowing", true, Loc.T("sailing.config.row"), Loc.T("sailing.config.row.help"));
		MaxRowSpeedRatio = Bind("MaxRowSpeedRatio", 1f, Loc.T("sailing.config.speed"), Loc.T("sailing.config.speed.help"), range: new AcceptableValueRange<float>(0f, 3f));
		StaminaCost = Bind("StaminaPerStroke", 3f, Loc.T("sailing.config.stamina"), Loc.T("sailing.config.stamina.help"), range: new AcceptableValueRange<float>(0f, 40f));
		anchorShortcut = Bind("AnchorShortcut", new KeyboardShortcut(KeyCode.E, KeyCode.LeftShift), Loc.T("sailing.config.key"), Loc.T("sailing.config.key.help"), local: true);
		showRudder = Bind("RudderHealth", true, Loc.T("sailing.config.hover"), Loc.T("sailing.config.hover.help"), local: true);
		BoatDismantle.Initialize();
		ShipSenseHud.Initialize();
		ShipSenseWind.Initialize();
		RowingCrew.Initialize();
		Oars.Initialize();
	}

	internal static ConfigEntry<T> Bind<T>(string key, T value, string label, string help, bool local = false, AcceptableValueBase range = null) =>
		Settings.Module(Section, key, value, Loc.T("sailing.group"), label, help, local, range);

	internal static void Reset()
	{
		Oars.Shutdown();
		ShipSession.Reset();
		Upgrades.Shutdown();
	}

	internal static void ResetClient()
	{
		ShipSenseHud.Reset();
		ShipSenseWind.ResetClient();
		rowShip = null;
		nextStroke = 0;
		gear = pendingGearChange = 0;
		forwardHeld = backwardHeld = false;
		anchorFrame = -1;
	}

	internal static void Tick()
	{
		Oars.RefreshRecipes();
		ShipSession.Tick();
		if (Settings.Dedicated) return;
		RowVisuals.Tick();
		var player = Player.m_localPlayer;
		if (!Settings.Ready || !player || player.IsDead() || player.IsTeleporting()) { ResetClient(); return; }
		ShipSenseHud.Tick(player);
		ShipSenseWind.Tick(player, InputBlocked());
		if (AnchorEnabled.Value && anchorShortcut.Value.IsDown() && !InputBlocked() &&
			player.GetHoverObject()?.GetComponentInParent<ShipControlls>() is ShipControlls controls && controls &&
			controls.m_ship && controls.InUseDistance(player))
			SendAnchor(controls.m_ship, player);
		int direction = pendingGearChange;
		pendingGearChange = 0;
		if (!RowEnabled.Value || !Oars.TryGetSeat(player, out var ship, out int seat) || ShipPhysics.Anchored(ship.m_nview?.GetZDO()))
		{
			rowShip = null;
			gear = 0;
			return;
		}
		bool justSeated = rowShip != ship;
		if (justSeated)
		{
			rowShip = ship;
			gear = 0;
			nextStroke = 0;
		}
		if (InputBlocked()) return;
		// Depending on Unity update order, the same press may have just seated us.
		if (!justSeated && (ZInput.GetButtonDown("Use") || ZInput.GetButtonDown("JoyUse")))
		{
			player.AttachStop();
			return;
		}
		gear = Mathf.Clamp(gear + direction, -1, 3);
		if (gear == 0 || Time.unscaledTime < nextStroke) return;
		nextStroke = Time.unscaledTime + StrokeInterval(gear);
		if (player.GetStamina() >= StrokeCost) SailingAuthority.RequestRow(ship, seat, gear);
	}

	// Player.UseStamina applies the world rate and AllInOne's stamina prefix
	// applies its own reduction. Only the preflight and receipt use the net cost.
	internal static float StrokeCost => StaminaCost.Value * (Stamina.Infinite ? Stamina.CostRate : 1f) * Game.m_staminaRate;

	internal static float StrokeInterval(int strokeGear) => RowingCrew.Interval(strokeGear);

	private static bool InputBlocked() =>
		GameplayWindows.AnyOpen || InventoryGui.IsVisible() || Menu.IsVisible() || Console.IsVisible() || TextInput.IsVisible() ||
		Chat.instance && Chat.instance.HasFocus() || Minimap.InTextInput();

	internal static void ReadRowingControls(Player player, ref Vector3 movement)
	{
		if (player != Player.m_localPlayer) return;
		if (!Settings.Ready || RowEnabled?.Value != true ||
			!Oars.TryGetBench(player, out var ship, out _) || ShipPhysics.Anchored(ship.m_nview.GetZDO()))
		{
			forwardHeld = backwardHeld = false;
			return;
		}
		bool forward = movement.z > (forwardHeld ? .32f : .6f);
		bool backward = movement.z < (backwardHeld ? -.32f : -.6f);
		if (!InputBlocked())
		{
			int direction = forward && !forwardHeld ? 1 : backward && !backwardHeld ? -1 : 0;
			if (Oars.HasMatchingOar(player, ship))
			{
				if (direction != 0) pendingGearChange = direction;
				movement = Vector3.zero;
			}
			else if (RowingCrew.ShowHint && direction != 0)
				player.Message(MessageHud.MessageType.Center, Oars.IsOar(player.GetRightItem()) ?
					Loc.T("sailing.needLongOar") : Loc.T("sailing.needOar"));
		}
		forwardHeld = forward;
		backwardHeld = backward;
	}

	internal static bool ToggleAnchor(ShipControlls controls, Humanoid character, bool repeat, ref bool result)
	{
		bool shortcut = anchorShortcut?.Value.IsPressed() == true ||
			ZInput.IsGamepadActive() && ZInput.GetButton("JoyAltKeys");
		if (!Settings.Ready || Settings.Dedicated || AnchorEnabled?.Value != true || repeat ||
			!character || character != Player.m_localPlayer || !controls.m_ship || !controls.InUseDistance(character) ||
			InputBlocked() || !shortcut) return true;
		result = SendAnchor(controls.m_ship, character);
		return false;
	}

	private static bool SendAnchor(Ship ship, Humanoid character)
	{
		if (anchorFrame == Time.frameCount) return true;
		anchorFrame = Time.frameCount;
		bool sent = SailingAuthority.RequestAnchor(ship);
		if (!sent) character.Message(MessageHud.MessageType.Center, Loc.T("sailing.denied"));
		return sent;
	}

	internal static void AddRudderText(ShipControlls controls, ref string text)
	{
		if (Settings.Dedicated || !Settings.Ready || !controls.m_ship || !Player.m_localPlayer ||
			!controls.InUseDistance(Player.m_localPlayer)) return;
		if (showRudder.Value && ShipSenseHud.TryHealth(controls.m_ship, out float health, out float maximum))
			text += "\n" + ShipSenseHud.Hull(health, maximum);
		if (AnchorEnabled.Value)
		{
			string action = ShipPhysics.Anchored(controls.m_ship.m_nview?.GetZDO()) ? Loc.T("sailing.raise") : Loc.T("sailing.drop");
			string binding = ZInput.IsGamepadActive() ? Loc.T("sailing.gamepad") : anchorShortcut.Value.ToString();
			text += "\n" + Loc.T("sailing.action", binding, action);
		}
	}

	internal static void Draw()
	{
		RowingCrew.Draw();
		ShipSenseHud.Draw(rowShip, gear);
	}
}

[HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.Interact))]
internal static class SailingAnchorInput
{
	private static bool Prefix(ShipControlls __instance, Humanoid character, bool repeat, ref bool __result) =>
		SailingModule.ToggleAnchor(__instance, character, repeat, ref __result);
}

[HarmonyPatch(typeof(ShipControlls), nameof(ShipControlls.GetHoverText))]
internal static class SailingRudderText
{
	private static void Postfix(ShipControlls __instance, ref string __result) => SailingModule.AddRudderText(__instance, ref __result);
}

[HarmonyPatch(typeof(Player), nameof(Player.SetControls))]
internal static class SailingRowInput
{
	private static void Prefix(Player __instance, ref Vector3 movedir) => SailingModule.ReadRowingControls(__instance, ref movedir);
}
