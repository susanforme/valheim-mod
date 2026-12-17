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
		PartyLookup.Attach(harmony);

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
				Hook(AccessTools.Inner(sector, "PatchMinimapSectorUpdate"), "Postfix", Type.EmptyTypes, nameof(AllInOne_Sector));
		});
		AttachPlugin(Levels, assembly => SpawnTimings.Attach(harmony, assembly));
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

	[HarmonyPrefix]
	private static bool AllInOne_Sector()
	{
		if (!Performance.Sector.Value) return true;
		object current = text.GetValue(null);
		float now = Time.unscaledTime;
		if (current != null && current == label && now < nextText) return false;
		label = current;
		nextText = now + Performance.Refresh;
		return true;
	}
}
