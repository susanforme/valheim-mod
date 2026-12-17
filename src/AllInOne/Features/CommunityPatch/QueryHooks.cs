using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

internal static class QueryHooks
{
	internal const string TimingOwner = AllInOnePlugin.PluginGuid + ".streaming-diagnostics";
	private static readonly HashSet<string> Warned = new(StringComparer.Ordinal);
	private const BindingFlags Declared = BindingFlags.DeclaredOnly | BindingFlags.Public |
		BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

	// Fallback checks run at every world entry. Inspect metadata only on the first
	// failure and keep the original warning usable if Harmony cannot inspect a patch.
	internal static void Warn(Type type, string name, string detail = null)
	{
		var key = type.FullName + "." + name;
		lock (Warned)
			if (!Warned.Add(key)) return;
		try
		{
			var message = key + " [" + Describe(type, name) + (detail == null ? "" : " | " + detail) + "]";
			AllInOnePlugin.Log?.LogWarning(string.Format("A patch conflict or method change was detected. Keeping the existing behavior for {0}.", message));
		}
		catch (Exception) { /* Diagnostic failures must not interrupt world entry. */ }
	}

	internal static string Describe(Type type, string name)
	{
		var details = new List<string>();
		try
		{
			foreach (var method in type.GetMethods(Declared))
			{
				if (method.Name != name) continue;
				string il, owners;
				try { il = method.GetMethodBody()?.GetILAsByteArray()?.Length.ToString() ?? "-"; }
				catch (Exception e) { il = e.GetType().Name; }
				try
				{
					var patches = Harmony.GetPatchInfo(method);
					owners = patches == null ? "" : string.Join(",", patches.Owners);
				}
				catch (Exception e) { owners = e.GetType().Name; }
				details.Add($"{method} IL={il} Harmony=[{owners}]");
			}
		}
		catch (Exception e) { details.Add(e.GetType().Name); }
		return details.Count == 0 ? "MethodCount=0" : string.Join(" | ", details);
	}

	// Reject new overloads rather than guessing which call belongs to this version.
	internal static MethodInfo Unique(Type type, string name)
	{
		MethodInfo match = null;
		foreach (var method in type.GetMethods(Declared))
		{
			if (method.Name != name) continue;
			if (match != null) return null;
			match = method;
		}
		return match;
	}

	// Skipping a helper can suppress effects even from a third-party postfix.
	internal static bool Exclusive(MethodBase method, string additionalOwner = null)
	{
		if (method == null) return false;
		var info = Harmony.GetPatchInfo(method);
		if (info != null)
			foreach (var owner in info.Owners)
				if (owner != AllInOnePlugin.PluginGuid && owner != TimingOwner && owner != additionalOwner) return false;
		return true;
	}

	// The standalone port keeps the original plugin ID and the reviewed hook
	// contracts. Require the loaded plugin assembly for both supported releases.
	internal static bool KnownTrader(Assembly assembly) =>
		ModHooks.Matches(ModHooks.Trader, "1.6.9", assembly) ||
		ModHooks.Matches(ModHooks.Trader, "1.6.11", assembly);

	// These prefixes run before the original body. They can cancel the call or
	// clean up snow visuals, but never change the loops and subscriptions we edit.
	internal static bool SupportPrefix(string target, string owner, MethodInfo method)
	{
		var type = method?.DeclaringType;
		if (type == null || method.Name != "Prefix") return false;
		if (target == "UpdateSupport")
			return owner == ModHooks.Trader && type.FullName == "HypnoCode.Sea.SeaPiecePatches+NoCollapse" &&
				KnownTrader(type.Assembly);
		return target == "OnDestroy" && owner == "shudnal.Seasons" &&
			type.FullName is "Seasons.WearNTear_OnDestroy_SnowRuntime" or "Seasons.WearNTear_OnDestroy_PooledCaps" &&
			ModHooks.Matches(owner, "1.11.0", type.Assembly);
	}

	internal static bool Compatible(Type type, params string[] methods)
	{
		foreach (string name in methods)
		{
			var method = Unique(type, name);
			if (method == null) return false;
			var patches = Harmony.GetPatchInfo(method);
			if (patches == null) continue;
			// A cached query also skips the original method's side effects.
			if (type == typeof(ZDOMan) || name == "GetNrOfZDOInstances")
				foreach (var owner in patches.Owners)
					if (owner != AllInOnePlugin.PluginGuid) return false;
			foreach (var patch in patches.Transpilers)
				if (patch.owner != AllInOnePlugin.PluginGuid) return false;
			foreach (var patch in patches.Prefixes)
				if (patch.owner != AllInOnePlugin.PluginGuid && patch.owner != TimingOwner &&
					(type != typeof(WearNTear) || !SupportPrefix(name, patch.owner, patch.PatchMethod))) return false;
		}
		return true;
	}

	// Pass a zero-initialized, method-local cache to a known set of calls.
	// Reject partial rewrites and branches targeting the call instruction itself.
	internal static bool WithCache<T>(List<CodeInstruction> code, ILGenerator generator,
		MethodInfo from, MethodInfo to, int expected, LocalBuilder cache = null) where T : struct
	{
		if (from == null || to == null || !to.IsStatic || from.ReturnType != to.ReturnType) return false;
		var args = from.GetParameters();
		var next = to.GetParameters();
		int offset = from.IsStatic ? 0 : 1;
		if (next.Length != args.Length + offset + 1 || next[next.Length - 1].ParameterType != typeof(T).MakeByRefType() ||
			offset == 1 && next[0].ParameterType != from.DeclaringType) return false;
		for (int i = 0; i < args.Length; i++)
			if (args[i].ParameterType != next[i + offset].ParameterType) return false;
		var indices = new List<int>();
		for (int i = 0; i < code.Count; i++)
		{
			if (!code[i].Calls(from)) continue;
			if (code[i].labels.Count != 0 || code[i].blocks.Count != 0) return false;
			indices.Add(i);
		}
		if (indices.Count != expected) return false;
		cache ??= generator.DeclareLocal(typeof(T));
		for (int n = indices.Count - 1; n >= 0; n--)
		{
			int i = indices[n];
			code[i] = new CodeInstruction(OpCodes.Call, to);
			code.Insert(i, new CodeInstruction(OpCodes.Ldloca, cache));
		}
		return true;
	}

	// Preserve the original labels and exception blocks. Never patch a partial match.
	internal static bool Replace(List<CodeInstruction> code, MethodInfo from, Type owner, string name)
	{
		if (from == null) return false;
		var target = Unique(owner, name);
		if (target == null) return false;
		var args = from.GetParameters();
		var parameters = target.GetParameters();
		int offset = from.IsStatic ? 0 : 1;
		if (from.ReturnType != target.ReturnType || args.Length + offset != parameters.Length ||
			offset == 1 && parameters[0].ParameterType != from.DeclaringType) return false;
		for (int i = 0; i < args.Length; i++)
			if (args[i].ParameterType != parameters[i + offset].ParameterType) return false;
		CodeInstruction call = null;
		foreach (var op in code)
		{
			if (!op.Calls(from)) continue;
			if (call != null) return false;
			call = op;
		}
		if (call == null) return false;
		call.opcode = OpCodes.Call;
		call.operand = target;
		return true;
	}
}
