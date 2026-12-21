using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AllInOne;

internal static class WildHighlight
{
	private static ConfigEntry<bool> enabled;
	private static ConfigEntry<float> range;
	private static ConfigEntry<KeyCode> key;
	private static KeyCode held;
	private static float nextScan, lastRange;
	private static Collider[] hits = new Collider[256];
	private static readonly HashSet<Behaviour> Seen = new();

	internal static void Bind()
	{
		enabled = Settings.Bind("27. Loot", "WildHighlight", true, Loc.T("wildHighlight.enabled"), Loc.T("wildHighlight.enabled.help"));
		range = Settings.Bind("27. Loot", "WildHighlightRange", 15f, Loc.T("wildHighlight.range"), Loc.T("wildHighlight.range.help"),
			new AcceptableValueRange<float>(1f, 30f));
		key = Settings.Bind("27. Loot", "WildHighlightKey", KeyCode.LeftAlt, Loc.T("wildHighlight.key"), Loc.T("wildHighlight.key.help"));
	}

	// Only arm on a fresh press in gameplay. Once a shortcut or dialog takes
	// over, releasing its other key must not start a scan under a held Alt.
	private static bool CanSearch(Player player)
	{
		if (!PeerSession.Current || !Settings.Ready || !enabled.Value || !player || !Application.isFocused) return false;
		var code = key.Value;
		if (code == KeyCode.None) return false;
		if (held != KeyCode.None && held != code && !(code == KeyCode.LeftAlt && held == KeyCode.RightAlt)) return false;
		if (held == KeyCode.None)
		{
			if (ZInput.GetKeyDown(code, logWarning: false)) held = code;
			else if (code == KeyCode.LeftAlt && ZInput.GetKeyDown(KeyCode.RightAlt, logWarning: false)) held = KeyCode.RightAlt;
			else return false;
			// Give combinations such as Alt+U or Alt+1 time to complete.
			nextScan = Time.unscaledTime + .18f;
			lastRange = range.Value;
		}
		return ZInput.GetKey(held, logWarning: false) && Hud.instance && player.TakeInput() &&
			!player.InPlaceMode() && !BuildCamera.IsActive && !GameplayWindows.AnyOpen &&
			!ExtraSlots.HotBars.HotbarRows.HoldingRow && !InventoryFeatures.EpicLootCompat.SocketsOpen && !Menu.IsActive() &&
			!Hud.InRadial() && !Hud.IsPieceSelectionVisible() && !Game.IsPaused() &&
			!UnifiedPopup.IsVisible() && !ZInput.VirtualKeyboardOpen && !ZCursor.IsRequested &&
			!Cursor.visible && !OtherInput(held);
	}

	private static bool OtherInput(KeyCode active)
	{
		var keyboard = Keyboard.current;
		if (keyboard != null)
		{
			ZInput.TryKeyCodeToKey(active, out var bound);
			var keys = keyboard.allKeys;
			for (int i = 0; i < keys.Count; i++)
			{
				var other = keys[i];
				if (other.keyCode == bound || other.keyCode is Key.W or Key.A or Key.S or Key.D) continue;
				if (other.isPressed || other.wasPressedThisFrame) return true;
			}
		}
		for (var button = KeyCode.Mouse0; button <= KeyCode.Mouse4; button++)
			if (button != active && (ZInput.GetKey(button, false) || ZInput.GetKeyDown(button, false))) return true;
		return Mouse.current != null && Mouse.current.scroll.ReadValue().sqrMagnitude > 0;
	}

	internal static void Tick()
	{
		var player = Player.m_localPlayer;
		if (!CanSearch(player))
		{
			if (held != KeyCode.None) Clear();
			return;
		}

		float radius = range.Value;
		if (Time.unscaledTime >= nextScan || radius != lastRange)
		{
			lastRange = radius;
			nextScan = Time.unscaledTime + .2f;
			WildOutline.Clear();
			var center = player.transform.position;
			if (!InBase(center)) Scan(player, center, radius);
		}
		WildOutline.Draw();
	}

	// Check both sides of the boundary. A scan from outside a fence must not
	// reveal the contents of a yard covered by an upgraded workbench.
	private static bool InBase(Vector3 point) =>
		EffectArea.IsPointInsideArea(point, EffectArea.Type.PlayerBase) ||
		CraftingStation.HaveBuildStationInRange("$piece_workbench", point);

	private static void Scan(Player player, Vector3 center, float radius)
	{
		int count;
		while ((count = Physics.OverlapSphereNonAlloc(center, radius, hits, player.m_interactMask,
			QueryTriggerInteraction.Collide)) == hits.Length && hits.Length < 4096)
			hits = new Collider[hits.Length * 2];

		for (int i = 0; i < count; i++)
		{
			var hit = hits[i];
			if (!hit || hit.GetComponentInParent<Interactable>() is not Behaviour target ||
				target is not (ItemDrop or Pickable or PickableItem or Container) ||
				!target.isActiveAndEnabled || !Seen.Add(target)) continue;
			var point = target.transform.position;
			float distance = (point - center).sqrMagnitude;
			if (distance > radius * radius || InBase(point) || !Eligible(target, player)) continue;

			WildOutline.Add(target, distance);
		}
		Array.Clear(hits, 0, count);
		Seen.Clear();
		WildOutline.Sort();
	}

	private static bool Wild(ZNetView view) => view && view.IsValid() && view.GetZDO().GetLong(ZDOVars.s_creator) == 0;

	private static bool Eligible(Behaviour target, Player player) => target switch
	{
		ItemDrop drop => drop.m_nview && drop.m_nview.IsValid() && !drop.IsPiece() && drop.m_itemData.m_stack > 0,
		Pickable plant => Wild(plant.m_nview) && !plant.m_picked && !plant.m_pickedLocal &&
			plant.m_enabled != 0 && plant.CanBePicked(),
		PickableItem item => Wild(item.m_nview) && item.m_itemPrefab && !item.m_picked,
		Container box => Wild(box.m_nview) && !box.GetComponentInParent<TombStone>() &&
			!box.GetComponentInParent<Ship>() && !box.GetComponentInParent<Vagon>() &&
			!box.GetComponentInParent<Incinerator>() && !ContainerScanner.IsOpen(box) &&
			ContainerScanner.CanAccess(box, player.GetPlayerID()),
		_ => false
	};

	private static void Clear()
	{
		held = KeyCode.None;
		nextScan = 0;
		WildOutline.Clear();
	}

	internal static void Reset()
	{
		Clear();
		WildOutline.Reset();
	}
}
