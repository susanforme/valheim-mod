// ZenRedecorate 1.5.0 controls and defaults, reimplemented without Zen.ModLib.
using System;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.Furniture;

internal static class MoveModule
{
	private const string Section = "Redecorate - General";
	private static readonly string Group = Loc.T("MoveModule.Move_furniture");
	private static ConfigEntry<bool> enabled, encumbered, protect, warning;
	private static ConfigEntry<string> allowed, denied;
	private static ConfigEntry<KeyCode> modifier, pickup;
	private static ConfigEntry<int> carry, grip;
	internal static bool Active => StationGround.Ready && enabled?.Value == true;
	internal static int Carry => carry.Value;
	internal static int Grip => grip.Value;
	internal static int Hammer => "Hammer".GetStableHashCode();
	internal static int Tray => "Feaster".GetStableHashCode();

	internal static void Initialize()
	{
		enabled = Settings.Module(Section, "Enabled", true, Group, Loc.T("MoveModule.Enabled"), Loc.T("config.MoveModule.Enabled.help"));
		encumbered = Settings.Module(Section, "Encumbered When Redecorating", true, Group, Loc.T("MoveModule.Encumbered_When_Redecorating"), Loc.T("config.MoveModule.Encumbered_When_Redecorating.help"));
		protect = Settings.Module(Section, "Provides Support Is Immovable", true, Group, Loc.T("MoveModule.Provides_Support_Is_Immovable"), Loc.T("config.MoveModule.Provides_Support_Is_Immovable.help"));
		warning = Settings.Module(Section, "Provides Support Warning", false, Group, Loc.T("MoveModule.Provides_Support_Warning"), Loc.T("config.MoveModule.Provides_Support_Warning.help"), local: true);
		allowed = Settings.Module(Section, "Allowed Prefabs", "piece_beehive,piece_birdnest", Group, Loc.T("MoveModule.Allowed_Prefabs"), Loc.T("config.MoveModule.Allowed_Prefabs.help"));
		denied = Settings.Module(Section, "Denied Prefabs", "", Group, Loc.T("MoveModule.Denied_Prefabs"), Loc.T("config.MoveModule.Denied_Prefabs.help"));
		carry = Settings.Module(Section, "Max Carry Range", 35, Group, Loc.T("MoveModule.Max_Carry_Range"), Loc.T("config.MoveModule.Max_Carry_Range.help"), range: new AcceptableValueRange<int>(5, 50));
		grip = Settings.Module(Section, "Max Grip Range", 5, Group, Loc.T("MoveModule.Max_Grip_Range"), Loc.T("config.MoveModule.Max_Grip_Range.help"), range: new AcceptableValueRange<int>(5, 50));
		modifier = Settings.Module("Redecorate - Input", "Mode Select Modifier Key", KeyCode.LeftControl, Group, Loc.T("MoveModule.Input_Mode_Select_Modifier_Key"), Loc.T("config.MoveModule.Mode_Select_Modifier_Key.help"), local: true);
		pickup = Settings.Module("Redecorate - Input", "Pickup", KeyCode.Mouse0, Group, Loc.T("MoveModule.Pickup"), Loc.T("config.MoveModule.Pickup.help"), local: true);
	}

	private static ZNet session;
	internal static void Tick()
	{
		if (!ReferenceEquals(session, ZNet.instance))
		{
			Shutdown();
			session = ZNet.instance;
		}
		if (!session || session.HaveStopped || !ZNetScene.instance || ZDOMan.instance == null)
		{
			if (state != State.Idle) Reset(false);
			return;
		}
		MoveAuthority.Tick();
		if (Settings.Dedicated || state == State.Idle) return;
		if (Preview) MovePreview.HideSource(MovingInstance);
		if (state == State.Placing)
		{
			if (!actor || actor != Player.m_localPlayer || Time.unscaledTime > timeout)
				Cancel(Loc.T("MoveModule.Placement_unconfirmed_Check_object_position"));
			return;
		}
		if (!Active || !actor || actor != Player.m_localPlayer || actor.IsDead() || !actor.InPlaceMode() ||
			actor.IsTeleporting() || Tool(actor) != tool || Time.unscaledTime > timeout ||
			Vector3.Distance(actor.transform.position, origin) > Carry)
			Cancel(Loc.T("MoveModule.Move_canceled_or_timed_out"));
	}

	internal static void Shutdown()
	{
		Reset(false);
		MoveAuthority.Clear();
		session = null;
	}

	private static bool Listed(string list, string name) =>
		list.Split(',').Any(s => string.Equals(s.Trim(), name, StringComparison.OrdinalIgnoreCase));

	// Called on the server with a prefab even when no peer is simulating the zone there.
	internal static bool Allowed(GameObject prefab, ZDO record, long user, int equipped)
	{
		if (!prefab || prefab.name == TemporaryTorch.Name || !prefab.TryGetComponent(out Piece piece) || !piece.m_canBeRemoved ||
			record.GetLong(ZDOVars.s_creator) == 0 || Listed(denied.Value, prefab.name) ||
			prefab.GetComponent<Ship>() || prefab.GetComponent<Vagon>() || prefab.GetComponent<Plant>() ||
			prefab.GetComponent<ZSyncTransform>() || prefab.GetComponent<ShieldGenerator>() ||
			prefab.GetComponent<TerrainOp>() || prefab.GetComponent<TeleportWorld>() ||
			(prefab.TryGetComponent(out PrivateArea ward) && record.GetBool(ZDOVars.s_enabled, ward.m_enabledByDefault)) ||
			(prefab.GetComponent<Trap>() && record.GetInt(ZDOVars.s_state) == 1)) return false;
		bool food = prefab.TryGetComponent(out ItemDrop item) && item.m_itemData.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Consumable;
		if (equipped != (food ? Tray : Hammer)) return false;
		long owner = record.GetLong(ZDOVars.s_owner);
		if (prefab.GetComponent<Bed>() && owner != 0 && owner != user) return false;
		if (prefab.GetComponentInChildren<Container>() is Container box &&
			(record.GetInt(ZDOVars.s_inUse) != 0 || MultiUser.ChestRequests.Blocked(record) || !ContainerAccess.Allows(box, record, user))) return false;
		// The lease moves the original ZDO, including its inventory and production queue.
		// Never move a separate network object's inventory with its parent.
		if (prefab.GetComponent<Container>() || StationGround.For(piece) != null ||
			Listed(allowed.Value, prefab.name)) return true;
		if (piece.m_category is Piece.PieceCategory.BuildingWorkbench or Piece.PieceCategory.BuildingStonecutter) return false;
		if (piece.m_inCeilingOnly || (piece.m_usage & Piece.UsageTagFlags.Stacks) != 0) return true;
		if (prefab.GetComponentInChildren<Aoe>() is Aoe hit && hit.m_useAttackSettings && !prefab.GetComponent<Fireplace>()) return false;
		return !protect.Value || piece.m_category == Piece.PieceCategory.Furniture ||
			!prefab.TryGetComponent(out WearNTear wear) || !wear.m_supports;
	}

	private enum State { Idle, Request, Moving, Placing }
	private static State state;
	private static Player actor;
	private static Vector3 origin;
	private static GameObject prefab;
	private static ZDOID id, warned;
	private static float timeout, warnUntil, scroll;
	private static int token, tool, oldRotation, lastInputFrame = -1;
	private static bool appliesPenalty;
	internal static string PreviewName { get; private set; }

	private static class Client
	{
		internal static readonly AccessTools.FieldRef<Player, int> Rotation = AccessTools.FieldRefAccess<Player, int>("m_placeRotation");
		internal static readonly AccessTools.FieldRef<Player, GameObject> Ghost = AccessTools.FieldRefAccess<Player, GameObject>("m_placementGhost");
		internal static readonly Action<Player, bool> UpdateGhost = AccessTools.MethodDelegate<Action<Player, bool>>(AccessTools.Method(typeof(Player), "UpdatePlacementGhost"));
		internal static readonly Action<Player> UpdateHover = AccessTools.MethodDelegate<Action<Player>>(AccessTools.Method(typeof(Player), "UpdateWearNTearHover"));
	}

	private static int Tool(Player player) => player.RightItem?.m_dropPrefab?.name.GetStableHashCode() ?? 0;
	private static void Hint(string msg) => Player.m_localPlayer?.Message(MessageHud.MessageType.Center, msg);
	internal static bool CanCancel(Player player) => actor == player && state is State.Request or State.Moving;
	internal static bool Heavy(Player player) => Active && actor == player && Preview && appliesPenalty && encumbered.Value;
	internal static GameObject Preview => state is State.Moving or State.Placing ? prefab : null;

	internal static GameObject MovingInstance => Preview && ZNetScene.instance ? ZNetScene.instance.FindInstance(id) : null;

	private static void Reset(bool restore)
	{
		bool showing = Preview;
		MovePreview.RestoreSource();
		appliesPenalty = false;
		PreviewName = null;
		state = State.Idle;
		prefab = null;
		warned = ZDOID.None;
		if (showing && restore && actor && actor == Player.m_localPlayer)
		{
			Client.Rotation(actor) = oldRotation;
			actor.SetupPlacementGhost();
		}
		actor = null;
	}

	internal static void Cancel(string message = null)
	{
		if ((state is State.Request or State.Moving) && session && ZNet.instance == session)
			MoveAuthority.Release(token, id);
		Reset(true);
		if (message != null) Hint(message);
	}

	internal static void Reply(int request, ZDOID target, bool accepted, bool placed)
	{
		if (request != token || target != id || state == State.Idle || !actor) return;
		if (!accepted || placed)
		{
			Reset(true);
			Hint(accepted ? Loc.T("MoveModule.Furniture_placed") : Loc.T("MoveModule.Move_unconfirmed_Check_permissions_occupancy_range_and"));
			return;
		}
		if (state != State.Request || !prefab || !Active) return;
		StationRecipeMenu.Close();
		appliesPenalty = MovePreview.AppliesPenalty(prefab);
		var zdo = ZDOMan.instance.GetZDO(id);
		PreviewName = prefab.GetComponentInChildren<Container>(true) ? PieceLabel.BoxName(zdo) : PieceLabel.StationName(zdo);
		state = State.Moving;
		scroll = 0;
		timeout = Time.unscaledTime + 115f;
		oldRotation = Client.Rotation(actor);
		actor.SetupPlacementGhost();
		if (!Client.Ghost(actor)) { Cancel(Loc.T("MoveModule.Cannot_preview_this_object")); return; }
		MovePreview.HideSource(MovingInstance);
		if (zdo != null) Client.Rotation(actor) = Mathf.RoundToInt(zdo.GetRotation().eulerAngles.y / actor.m_placeRotationDegrees);
		Hint(ZInput.IsGamepadActive() ? Loc.T("MoveModule.Press_build_to_place_B_to_cancel") : Loc.T("MoveModule.Press_to_place_right_click_to_cancel", pickup.Value));
	}

	private static void Pick(Player player, int equipped)
	{
		Client.UpdateHover(player);
		var piece = player.GetHoveringPiece();
		var view = piece ? piece.GetComponent<ZNetView>() : null;
		if (!view || !view.IsValid()) { Hint(Loc.T("MoveModule.Aim_at_the_object_to_move")); return; }
		var record = view.GetZDO();
		var source = ZNetScene.instance.GetPrefab(record.GetPrefab());
		if (!Allowed(source, record, player.GetPlayerID(), equipped) ||
			Vector3.Distance(record.GetPosition(), player.transform.position) > Grip ||
			!PrivateArea.CheckAccess(record.GetPosition())) { Hint(Loc.T("MoveModule.Cannot_move_this_object")); return; }
		if (warning.Value && piece.TryGetComponent(out WearNTear wear) && wear.m_supports &&
			(warned != record.m_uid || Time.unscaledTime > warnUntil))
		{
			warned = record.m_uid;
			warnUntil = Time.unscaledTime + 4;
			Hint(Loc.T("MoveModule.This_supports_another_object_Press_again_to"));
			return;
		}
		actor = player;
		tool = equipped;
		state = State.Request;
		id = record.m_uid;
		origin = record.GetPosition();
		prefab = source;
		timeout = Time.unscaledTime + 6;
		MoveAuthority.Pick(++token, id, origin, record.GetLong(SaveKeys.MovedFurniture));
	}

	internal static bool Input(Player player, bool takeInput)
	{
		if (player != Player.m_localPlayer || !player.InPlaceMode() || player.IsDead()) return true;
		// Multiple physics ticks can observe the same mouse-down. A local host can
		// receive its reservation synchronously within the pickup frame.
		if (lastInputFrame == Time.frameCount) return false;
		if (!Active) return state == State.Idle;
		if (!takeInput || ConfigActions.ManagerOpen || GameplayWindows.AnyOpen || Hud.IsPieceSelectionVisible()) return state == State.Idle;
		bool pad = ZInput.IsGamepadActive();
		bool click = ZInput.GetKeyDown(pickup.Value, logWarning: false);
		if (state == State.Idle)
		{
			int equipped = Tool(player);
			if ((equipped != Hammer && equipped != Tray) ||
				!(pad ? ZInput.GetButtonDown("JoyButtonX") : click && ZInput.GetKey(modifier.Value, logWarning: false))) return true;
			lastInputFrame = Time.frameCount;
			Pick(player, equipped);
			return false;
		}
		lastInputFrame = Time.frameCount;
		if (state != State.Placing && (ZInput.GetKeyDown(KeyCode.Mouse1) || ZInput.GetButtonDown("JoyButtonB") || ZInput.GetKeyDown(KeyCode.Escape)))
		{
			Cancel(Loc.T("MoveModule.Move_canceled"));
			return false;
		}
		if (state != State.Moving || !Client.Ghost(player)) return false;
		scroll += ZInput.GetMouseScrollWheel();
		if (Mathf.Abs(scroll) > .05f || ZInput.GetButtonDown("JoyRotate") || ZInput.GetButtonDown("JoyRotateRight"))
		{
			Client.Rotation(player) += scroll > 0 || ZInput.GetButtonDown("JoyRotate") ? 1 : -1;
			scroll = 0;
		}
		if (!(pad ? ZInput.GetButtonDown("JoyPlace") : click)) return false;
		Client.UpdateGhost(player, true);
		var ghost = Client.Ghost(player);
		if (!ghost || !ghost.activeInHierarchy || ghost.name != prefab.name || player.GetPlacementStatus() != Player.PlacementStatus.Valid ||
			Vector3.Distance(ghost.transform.position, player.transform.position) > Grip ||
			Vector3.Distance(ghost.transform.position, origin) > Carry) { Hint("$msg_invalidplacement"); return false; }
		state = State.Placing;
		timeout = Time.unscaledTime + 10;
		MoveAuthority.Place(token, id, ghost.transform.position, ghost.transform.rotation);
		return false;
	}
}

[HarmonyPatch]
internal static class MoveControls
{
	[HarmonyPrefix, HarmonyPatch(typeof(PieceTable), "GetSelectedPrefab")]
	private static bool AllInOne_Select(PieceTable __instance, ref GameObject __result)
	{
		if (!MoveModule.Preview || !Player.m_localPlayer || __instance != Player.m_localPlayer.GetBuildTool()) return true;
		__result = MoveModule.Preview;
		return false;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "UpdatePlacement"), HarmonyPriority(Priority.First)]
	private static bool AllInOne_Placement(Player __instance, bool takeInput) => MoveModule.Input(__instance, takeInput);

	[HarmonyPostfix, HarmonyPatch(typeof(Player), "IsEncumbered")]
	private static void AllInOne_Weight(Player __instance, ref bool __result)
	{
		if (MoveModule.Heavy(__instance)) __result = true;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Player), "OnDamaged")]
	private static void AllInOne_Damage(Player __instance)
	{
		if (MoveModule.CanCancel(__instance)) MoveModule.Cancel(Loc.T("MoveModule.Damage_taken_Move_canceled"));
	}
}
