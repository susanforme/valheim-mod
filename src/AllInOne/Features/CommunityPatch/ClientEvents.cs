using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;
using Valheim.SettingsGui;

namespace AllInOne.CommunityPatch.Client;

[HarmonyPatch(typeof(global::Settings), "OnDestroy")]
internal static class GraphicsWindow
{
	private static void Prefix(global::Settings __instance)
	{
		if (__instance.SettingsTabs == null || !Rules.Graphics.Value) return;
		foreach (var tab in __instance.SettingsTabs)
			if (tab is GraphicsSettings graphics) GraphicsSettingsManager.GraphicsSettingsChanged -= graphics.UpdateUI;
	}
}

[HarmonyPatch(typeof(InventoryGui), "OnDisable")]
internal static class TouchEvents
{
	private static void Postfix(InventoryGui __instance)
	{
		for (int i = 0; i < 2; ++i)
		{
			TouchLongPress.Started -= __instance.TouchLongPressStarted;
			TouchLongPress.Performed -= __instance.TouchLongPressPerformed;
		}
	}
}

[HarmonyPatch(typeof(Game), "UpdateNoMap")]
internal static class MapMode
{
	private static void Set(Minimap map, Minimap.MapMode mode)
	{
		var player = Player.m_localPlayer;
		if (mode == Minimap.MapMode.Small && map.m_mode == Minimap.MapMode.Large && player && Rules.Map.Value)
		{
			float range = Rules.BossRange.Value;
			if (range <= 0) return;
			var position = player.transform.position;
			foreach (var other in Character.GetAllCharacters())
				if (other && other.IsBoss() && (other.transform.position - position).sqrMagnitude <= range * range)
				{
					map.SetMapMode(mode);
					return;
				}
			return;
		}
		map.SetMapMode(mode);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(Minimap), "SetMapMode", new[] { typeof(Minimap.MapMode) }),
			AccessTools.Method(typeof(MapMode), nameof(Set)));
}

[HarmonyPatch(typeof(Game))]
internal static class Respawn
{
	private static float deadline = -1;
	[HarmonyPostfix, HarmonyPatch("_RequestRespawn")]
	private static void Reset() => deadline = -1;

	[HarmonyTranspiler, HarmonyPatch("FindSpawnPoint")]
	private static IEnumerable<CodeInstruction> Guard(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(PlayerProfile), "ClearCustomSpawnPoint"),
			AccessTools.Method(typeof(Respawn), nameof(Clear)));

	private static void Clear(PlayerProfile profile)
	{
		if (Rules.Bed.Active() && ZNet.instance && !ZNet.instance.IsServer() && profile.HaveCustomSpawnPoint() &&
			ZDOMan.instance != null)
		{
			var key = ZoneSystem.SectorToIndex(ZoneSystem.GetZone(profile.GetCustomSpawnPoint()));
			var sectors = ZDOMan.instance.m_objectsBySector;
			if (key.Sector > 0 && sectors != null && key.Sector < sectors.Length &&
				!(sectors[key.Sector]?.Count > 0) &&
				(!ZDOMan.instance.m_portalObjects.TryGetValue(key, out var portals) || portals.Count == 0))
			{
				if (deadline < 0) deadline = Time.unscaledTime + 30;
				if (Time.unscaledTime < deadline) return;
			}
		}
		deadline = -1;
		profile.ClearCustomSpawnPoint();
	}
}

[HarmonyPatch(typeof(Player), "Update")]
internal static class Hotbar
{
	private static readonly string[] Keys = Build("Hotbar{0}");
	private static readonly string[] Alternatives = Build("Hotbar{0}Alt");

	private static string[] Build(string pattern)
	{
		var keys = new string[16];
		for (int i = 0; i < keys.Length; i++) keys[i] = string.Format(pattern, i);
		return keys;
	}

	private static string Key(string pattern, int slot)
	{
		if ((uint)slot >= Keys.Length) return string.Format(pattern, slot);
		return pattern == "Hotbar{0}" ? Keys[slot] : Alternatives[slot];
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var format = AccessTools.Method(typeof(string), "Format", new[] { typeof(string), typeof(object) });
		var key = AccessTools.Method(typeof(Hotbar), nameof(Key));
		for (int i = 3; i < code.Count; ++i)
		{
			if (!code[i].Calls(format) || code[i - 1].opcode != OpCodes.Box || !Equals(code[i - 1].operand, typeof(int)) ||
				!code[i - 2].IsLdloc() || code[i - 3].opcode != OpCodes.Ldstr ||
				code[i - 3].operand is not ("Hotbar{0}" or "Hotbar{0}Alt")) continue;
			code[i - 1].opcode = OpCodes.Nop;
			code[i - 1].operand = null;
			code[i].operand = key;
		}
		return code;
	}
}

[HarmonyPatch(typeof(ZNet), "SendPeriodicData")]
internal static class ReportZoneJump
{
	private static ZNet session;
	private static Vector2s last;
	private static void Prefix(ZNet __instance, float dt)
	{
		if (__instance.IsServer() || !Rules.PortalDelay.Active()) return;
		var zone = ZoneSystem.GetZone(__instance.GetReferencePosition());
		if (session != __instance) { session = __instance; last = zone; }
		if (System.Math.Abs(zone.x - last.x) >= 2 || System.Math.Abs(zone.y - last.y) >= 2)
			__instance.m_periodicSendTimer = Mathf.Max(__instance.m_periodicSendTimer, 2);
		if (__instance.m_periodicSendTimer + dt >= 2 && __instance.GetServerPeer()?.IsReady() == true) last = zone;
	}
}
