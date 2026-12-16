using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

internal static class ModHooks
{
	internal const string Levels = "org.bepinex.plugins.creaturelevelcontrol";
	internal const string Trader = "p0kahontazz.immersivetrader";

	internal static bool Matches(string guid, string version, Assembly assembly) =>
		Chainloader.PluginInfos.TryGetValue(guid, out var info) && info.Instance &&
		info.Instance.GetType().Assembly == assembly && info.Metadata.Version.ToString() == version;
	private static readonly Dictionary<string, string> Buttons = new(StringComparer.Ordinal);
	private static readonly Dictionary<string, string> Sections = new(StringComparer.Ordinal);
	private static CultureInfo culture;
	private static object label;
	private static FieldInfo text;
	private static float nextText, nextClock;
	private static ZNetPeer peer;
	private static Func<bool> idle;

	internal static void Reset()
	{
		label = null;
		peer = null;
		nextClock = nextText = 0;
		Sections.Clear();
		Buttons.Clear();
	}

	internal static void Attach(Harmony harmony)
	{
		void AttachPlugin(string guid, Action<Assembly> attach)
		{
			if (!Chainloader.PluginInfos.TryGetValue(guid, out var info) || !info.Instance) return;
			try { attach(info.Instance.GetType().Assembly); }
			catch (Exception e) { AllInOnePlugin.Log.LogWarning(Loc.T("AllInOnePlugin.Patch_failed") + guid + " - " + e.Message); }
		}

		void Hook(Type type, string method, Type[] parameters, string name, bool transpile = false)
		{
			if (type == null) return;
			var target = AccessTools.DeclaredMethod(type, method, parameters);
			if (target == null) return;
			var patch = new HarmonyMethod(typeof(ModHooks), name);
			if (transpile) harmony.Patch(target, transpiler: patch);
			else harmony.Patch(target, prefix: patch);
		}

		if (!Settings.Dedicated)
			AttachPlugin("com.jotunn.jotunn", assembly =>
			{
				var input = assembly.GetType("Jotunn.Managers.InputManager");
				foreach (string method in new[] { "ZInput_GetButtonDown", "ZInput_GetButtonUp", "ZInput_GetButton" })
					Hook(input, method, new[] { typeof(string) }, nameof(ButtonNames), true);
			});
		AttachPlugin("server_devcommands", assembly =>
			Hook(assembly.GetType("ServerDevcommands.PermissionManager"), "GetFeaturePermissionByHash",
				new[] { typeof(string), typeof(int) }, nameof(SectionNames), true));
		AttachPlugin(Levels, assembly =>
		{
			Hook(assembly.GetType("CreatureLevelControl.Utils"), "RequestServerTime", Type.EmptyTypes, nameof(Clock));
			CreatureLevels.Attach(harmony, assembly);
			if (Settings.Dedicated) return;
			var sector = assembly.GetType("CreatureLevelControl.CreatureSector");
			if (sector == null) return;
			text = AccessTools.DeclaredField(sector, "minimapSectorText");
			if (text?.IsStatic == true)
				Hook(AccessTools.Inner(sector, "PatchMinimapSectorUpdate"), "Postfix", Type.EmptyTypes, nameof(Sector));
		});
		AttachPlugin(Levels, assembly => SpawnTimings.Attach(harmony, assembly));
		AttachPlugin("Azumatt.HearthBelow", assembly =>
		{
			if (!Settings.Dedicated) DigPreview.Attach(harmony, assembly);
			var world = assembly.GetType("HearthBelow.VoxelMagic.VoxelWorld");
			var zone = assembly.GetType("HearthBelow.VoxelMagic.VoxelZone");
			var distant = assembly.GetType("HearthBelow.VoxelMagic.DistantLod");
			if (world == null || zone == null || distant == null) return;
			idle = (Func<bool>)AccessTools.Method(typeof(ModHooks), nameof(ZoneCheck)).MakeGenericMethod(zone)
				.Invoke(null, new object[] { world, distant });
			if (idle != null) Hook(world, "PumpAllZones", Type.EmptyTypes, nameof(Pump));
		});
	}

	// Cache strings only. The original permission check runs on every call.
	private static string Lower(string value)
	{
		if (!Performance.Sections.Active() || value == null) return value?.ToLower();
		var current = CultureInfo.CurrentCulture;
		if (culture != current || Sections.Count >= 256) { Sections.Clear(); culture = current; }
		if (!Sections.TryGetValue(value, out var result)) Sections[value] = result = value.ToLower(current);
		return result;
	}

	private static IEnumerable<CodeInstruction> SectionNames(IEnumerable<CodeInstruction> instructions)
	{
		var lower = AccessTools.Method(typeof(string), nameof(string.ToLower), Type.EmptyTypes);
		bool found = false;
		foreach (var op in instructions)
		{
			if (!found && op.Calls(lower))
			{
				op.opcode = OpCodes.Call;
				op.operand = AccessTools.Method(typeof(ModHooks), nameof(Lower));
				found = true;
			}
			yield return op;
		}
	}

	private static string Joy(string prefix, string name)
	{
		if (name == null || !Performance.Gamepad.Value) return prefix + name;
		if (!Buttons.TryGetValue(name, out var result)) Buttons.Add(name, result = prefix + name);
		return result;
	}

	private static IEnumerable<CodeInstruction> ButtonNames(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		var concat = AccessTools.Method(typeof(string), nameof(string.Concat), new[] { typeof(string), typeof(string) });
		for (int i = 2; i < code.Count; ++i)
			if (code[i - 2].opcode == OpCodes.Ldstr && Equals(code[i - 2].operand, "Joy!") &&
				code[i - 1].opcode == OpCodes.Ldarg_1 && code[i].Calls(concat))
				code[i].operand = AccessTools.Method(typeof(ModHooks), nameof(Joy));
		return code;
	}

	private static bool Clock()
	{
		if (!Performance.Clock.Active() || !ZNet.instance || ZNet.instance.IsServer()) return true;
		var server = ZNet.instance.GetServerPeer();
		if (server == null || !server.IsReady()) return true;
		float now = Time.unscaledTime;
		if (server == peer && now < nextClock) return false;
		peer = server;
		nextClock = now + 10;
		return true;
	}

	private static bool Sector()
	{
		if (!Performance.Sector.Value || Performance.Refresh.Value <= 0) return true;
		object current = text.GetValue(null);
		float now = Time.unscaledTime;
		if (current != null && current == label && now < nextText) return false;
		label = current;
		nextText = now + Performance.Refresh.Value;
		return true;
	}

	private static bool Pump(bool __runOriginal) => !__runOriginal || !Performance.Hearth.Active() || !idle();

	// Resolve optional types once. No field reflection or boxed enumerators in the zone loop.
	private static Func<bool> ZoneCheck<T>(Type world, Type distant) where T : class
	{
		var readZones = AccessTools.StaticFieldRefAccess<Dictionary<Heightmap, T>>(AccessTools.DeclaredField(world, "Zones"));
		var dirty = AccessTools.FieldRefAccess<T, HashSet<Vector3Int>>("_dirty");
		var pending = AccessTools.FieldRefAccess<T, bool>("_swapPending");
		var tick = AccessTools.MethodDelegate<Action>(AccessTools.Method(distant, "Tick", Type.EmptyTypes));
		var sync = AccessTools.MethodDelegate<Action>(AccessTools.Method(world, "SyncOverworldVisibility", Type.EmptyTypes));
		if (readZones == null || dirty == null || pending == null || tick == null || sync == null) return null;
		return () =>
		{
			var zones = readZones();
			if (zones == null || zones.Count == 0) return false;
			foreach (var zone in zones.Values)
				if (zone != null && (pending(zone) || dirty(zone)?.Count > 0)) return false;
			tick();
			sync();
			return true;
		};
	}
}
