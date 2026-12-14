using System;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using static AllInOne.Sailing.SailingModule;

namespace AllInOne.Sailing;

[HarmonyPatch]
internal static class ShipSenseWind
{
	private static ConfigEntry<bool> allowed, requireRudder, boost;
	private static ConfigEntry<float> minimum;
	private static ConfigEntry<KeyboardShortcut> key;
	private static ZDO pending;
	private static bool desired;
	private static float expires;
	[ThreadStatic] private static Ship windFor;

	internal static bool Allowed => Settings.Ready && allowed?.Value == true;

	internal static void Initialize()
	{
		allowed = Bind("AllowTailwind", true, Loc.T("sailing.config.tailwind"), Loc.T("sailing.config.tailwind.help"));
		requireRudder = Bind("TailwindRequiresRudder", false, Loc.T("sailing.config.rudder"), Loc.T("sailing.config.rudder.help"));
		boost = Bind("BoostWindForce", false, Loc.T("sailing.config.boost"), Loc.T("sailing.config.boost.help"));
		minimum = Bind("MinWindIntensity", 1f, Loc.T("sailing.config.minWind"), Loc.T("sailing.config.minWind.help"),
			range: new AcceptableValueRange<float>(.5f, 1f));
		key = Bind("TailwindHotkey", new KeyboardShortcut(KeyCode.F9, KeyCode.LeftControl),
			Loc.T("sailing.config.windKey"), Loc.T("sailing.config.windKey.help"), local: true);
	}

	internal static void ResetClient() => pending = null;

	internal static void Tick(Player player, bool blocked)
	{
		if (pending != null)
		{
			bool confirmed = Allowed && pending.IsValid() && pending.GetBool(SaveKeys.ShipWindOn) == desired;
			if (!confirmed && Allowed && Time.unscaledTime < expires) return;
			pending = null;
			player.Message(MessageHud.MessageType.Center, !confirmed ? Loc.T("sailing.windDenied") :
				desired ? Loc.T("sailing.windOn") : Loc.T("sailing.windOff"));
		}
		if (blocked || !key.Value.IsDown()) return;
		var ship = player.GetControlledShip();
		if (!Allowed || !ship || !ship.m_nview || !ship.m_nview.IsValid())
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("sailing.windDenied"));
			return;
		}
		var record = ship.m_nview.GetZDO();
		desired = !record.GetBool(SaveKeys.ShipWindOn);
		if (!SailingAuthority.RequestWind(record, desired))
		{
			player.Message(MessageHud.MessageType.Center, Loc.T("sailing.windDenied"));
			return;
		}
		pending = record;
		expires = Time.unscaledTime + 3;
	}

	internal static string Status(Ship ship)
	{
		string state = Active(ship) ? Loc.T("sailing.windOn") :
			ship.m_nview && ship.m_nview.IsValid() && ship.m_nview.GetZDO().GetBool(SaveKeys.ShipWindOn)
				? Loc.T("sailing.windIdle") : Loc.T("sailing.windOff");
		return key.Value.MainKey != KeyCode.None && Player.m_localPlayer && Player.m_localPlayer.GetControlledShip() == ship
			? Loc.T("sailing.windHint", state, key.Value) : state;
	}

	private static bool Active(Ship ship) => Allowed && ship && ship.m_nview && ship.m_nview.IsValid() &&
		ship.m_nview.GetZDO().GetBool(SaveKeys.ShipWindOn) && ship.HasPlayerOnboard() &&
		(!requireRudder.Value || ship.m_shipControlls && ship.HaveControllingPlayer());

	internal static void Apply(ZDOID id, uint revision, long user, bool value)
	{
		var record = ZDOMan.instance.GetZDO(id);
		if (!Allowed || record == null || !record.IsValid() || !record.IsOwner() || record.OwnerRevision != revision ||
			user == 0 || record.GetLong(ZDOVars.s_user) != user || record.GetBool(SaveKeys.ShipWindOn) == value) return;
		record.Set(SaveKeys.ShipWindOn, value);
		ZDOMan.instance.ForceSendZDO(id);
	}

	// Scope the simulated wind to this ship's own calculations. This also keeps
	// the sailing skill modifiers in the same wind as the sail and compass,
	// without altering global weather, other ships or vanilla Moder effects.
	private static void Enter(Ship ship, out Ship previous)
	{
		previous = windFor;
		windFor = Active(ship) ? ship : null;
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Ship), nameof(Ship.GetSailForce))]
	private static void BeforeGetSailForce(Ship __instance, out Ship __state) => Enter(__instance, out __state);

	[HarmonyFinalizer, HarmonyPatch(typeof(Ship), nameof(Ship.GetSailForce))]
	private static void AfterGetSailForce(Ship __state) => windFor = __state;

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Ship), nameof(Ship.GetWindAngleFactor))]
	private static void BeforeGetWindAngleFactor(Ship __instance, out Ship __state) => Enter(__instance, out __state);

	[HarmonyFinalizer, HarmonyPatch(typeof(Ship), nameof(Ship.GetWindAngleFactor))]
	private static void AfterGetWindAngleFactor(Ship __state) => windFor = __state;

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Ship), nameof(Ship.GetWindAngle))]
	private static void BeforeGetWindAngle(Ship __instance, out Ship __state) => Enter(__instance, out __state);

	[HarmonyFinalizer, HarmonyPatch(typeof(Ship), nameof(Ship.GetWindAngle))]
	private static void AfterGetWindAngle(Ship __state) => windFor = __state;

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Ship), nameof(Ship.UpdateSail))]
	private static void BeforeUpdateSail(Ship __instance, out Ship __state) => Enter(__instance, out __state);

	[HarmonyFinalizer, HarmonyPatch(typeof(Ship), nameof(Ship.UpdateSail))]
	private static void AfterUpdateSail(Ship __state) => windFor = __state;

	[HarmonyPostfix, HarmonyPatch(typeof(EnvMan), nameof(EnvMan.GetWindDir))]
	private static void Direction(ref Vector3 __result)
	{
		if (!ReferenceEquals(windFor, null)) __result = Vector3.ProjectOnPlane(windFor.transform.forward, Vector3.up).normalized;
	}

	[HarmonyPostfix, HarmonyPatch(typeof(EnvMan), nameof(EnvMan.GetWindIntensity))]
	private static void Strength(ref float __result)
	{
		if (!ReferenceEquals(windFor, null) && boost.Value) __result = Mathf.Max(minimum.Value, __result);
	}
}
