using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Patch the concrete Set wrappers, not the shared generic method. Keep the
// game's SetValue, pooled allocation and outer ZDO revision handling intact.
[HarmonyPatch]
internal static class ZdoWrites
{
	internal static readonly (Type Type, string Getter)[] Values =
	{
		(typeof(int), "GetInt"), (typeof(long), "GetLong"), (typeof(float), "GetFloat"), (typeof(string), "GetString"),
		(typeof(UnityEngine.Vector3), "GetVec3"), (typeof(UnityEngine.Quaternion), "GetQuaternion"), (typeof(byte[]), "GetByteArray")
	};
	private static bool compatible;
	private static volatile bool active;

	internal static void Reset() => active = compatible = false;

	// Match the game's actual Init(table, id); table[id].<setter>(key, value, ...)
	// sequence. Mono would resolve even an unreachable direct call to an old setter.
	[HarmonyPrepare]
	private static bool Prepare() => Resolve(typeof(int), out _, out _) != null;

	private static MethodInfo Resolve(Type type, out byte[] body, out string detail)
	{
		body = null;
		var init = QueryHooks.Unique(typeof(ZDOHelper), "Init");
		var set = QueryHooks.Unique(typeof(ZDOHelper), "InitAndSet");
		detail = null;
		try
		{
			var il = set?.GetMethodBody()?.GetILAsByteArray();
			body = il;
			if (body == null || !set.IsGenericMethodDefinition || set.GetGenericArguments().Length != 1 ||
				body.Length < 22 || set.ReturnType != typeof(bool) || body[0] != OpCodes.Ldarg_0.Value || body[1] != OpCodes.Ldarg_1.Value ||
				body[2] != OpCodes.Call.Value || body[7] != OpCodes.Ldarg_0.Value || body[8] != OpCodes.Ldarg_1.Value ||
				body[9] != OpCodes.Callvirt.Value || body[body.Length - 6] != OpCodes.Callvirt.Value ||
				body[body.Length - 1] != OpCodes.Ret.Value) return null;

			var args = new[] { type };
			MethodInfo Call(int offset) => set.Module.ResolveMethod(BitConverter.ToInt32(il, offset + 1), null, args) as MethodInfo;
			var first = Call(2);
			var lookup = Call(9);
			var setter = Call(body.Length - 6);
			detail = setter?.DeclaringType + "." + setter;
			var table = typeof(BinarySearchDictionary<,>).MakeGenericType(typeof(int), type);
			if (init?.GetMethodBody()?.GetILAsByteArray().Length != 22 || first?.IsGenericMethod != true ||
				first.GetGenericMethodDefinition() != init || first.GetGenericArguments()[0] != type ||
				lookup?.Name != "get_Item" || lookup.ReturnType != table ||
				lookup.DeclaringType != typeof(Dictionary<,>).MakeGenericType(typeof(ZDOID), table) ||
				setter?.DeclaringType != table || setter.IsStatic || setter.ContainsGenericParameters ||
				setter.ReturnType != typeof(bool)) return null;
			// Only forward the unmodified key, value and optional literal flags.
			var parameters = setter.GetParameters();
			if (parameters.Length != body.Length - 20 || parameters[0].ParameterType != typeof(int) ||
				parameters[1].ParameterType != type || body[14] != OpCodes.Ldarg_2.Value ||
				body[15] != OpCodes.Ldarg_3.Value) return null;
			for (int i = 16; i < body.Length - 6; i++)
				if (body[i] < OpCodes.Ldc_I4_M1.Value || body[i] > OpCodes.Ldc_I4_8.Value) return null;
			return setter;
		}
		catch (Exception e)
		{
			detail = e.GetType().Name;
			return null;
		}
	}

	private static bool reported;
	private static void Report(MethodInfo setter, byte[] body, string detail)
	{
		if (reported) return;
		reported = true;
		if (setter?.Name == "SetValue" && body.Length == 22) return;
		try
		{
			var methods = new List<string>();
			foreach (var method in typeof(BinarySearchDictionary<,>).GetMethods(BindingFlags.Instance |
				BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic))
				if (method.ReturnType == typeof(bool) || method.Name.Contains("Set")) methods.Add(method.ToString());
			var helper = QueryHooks.Unique(typeof(ZDOHelper), "InitAndSet");
			if (detail == null && helper?.IsGenericMethodDefinition == true && helper.GetGenericArguments().Length == 1)
			{
				// Gather the actual call targets even when the lookup sequence changed.
				try
				{
					var calls = new List<string>();
					foreach (var op in PatchProcessor.GetOriginalInstructions(helper.MakeGenericMethod(typeof(int))))
						if (op.operand is MethodInfo call) calls.Add(call.DeclaringType + "." + call);
					detail = string.Join(" | ", calls);
				}
				catch (Exception e) { detail = e.GetType().Name; }
			}
			var info = Loc.T(setter == null ? "CommunityPatch.zdo.unmatched" : "CommunityPatch.zdo.matched",
				helper?.ToString() ?? "∅", body == null ? "∅" : BitConverter.ToString(body),
				detail ?? "∅", string.Join(" | ", methods));
			if (setter == null) AllInOnePlugin.Log.LogWarning(info);
			else AllInOnePlugin.Log.LogInfo(info);
		}
		catch (Exception) { QueryHooks.Warn(typeof(ZDOHelper), "InitAndSet"); }
	}

	internal static void Check()
	{
		Reset();
		var setter = Resolve(typeof(int), out var body, out var detail);
		Report(setter, body, detail);
		if (setter == null) return;
		foreach (var method in Harmony.GetAllPatchedMethods())
		{
			if (method.DeclaringType == typeof(ZDOHelper) && method.Name is "Init" or "InitAndSet" &&
				!QueryHooks.Exclusive(method))
			{
				QueryHooks.Warn(typeof(ZDOHelper), method.Name);
				return;
			}
		}
		compatible = true;
	}

	// Called on the main thread so Set never polls Unity objects or ServerSync.
	internal static void Poll() => active = compatible && Rules.ZdoWrites.Active();

	[HarmonyTargetMethods]
	private static IEnumerable<MethodBase> Targets()
	{
		foreach (var (type, _) in Values)
		{
			var method = typeof(ZDOExtraData).GetMethod("Set", BindingFlags.Public | BindingFlags.NonPublic |
				BindingFlags.Static, null, new[] { typeof(ZDOID), typeof(int), type }, null);
			if (method != null && method.ReturnType == typeof(bool)) yield return method;
		}
	}

	private static BinarySearchDictionary<int, T> Find<T>(Dictionary<ZDOID, BinarySearchDictionary<int, T>> table, ZDOID id) =>
		active && table.TryGetValue(id, out var fields) ? fields : null;

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions,
		MethodBase original, ILGenerator generator)
	{
		var code = new List<CodeInstruction>(instructions);
		var type = original.GetParameters()[2].ParameterType;
		if (code.Count != 6 || code[0].opcode != OpCodes.Ldsfld || code[0].operand is not FieldInfo field ||
			code[1].opcode != OpCodes.Ldarg_0 || code[2].opcode != OpCodes.Ldarg_1 || code[3].opcode != OpCodes.Ldarg_2 ||
			code[4].opcode != OpCodes.Call || code[4].operand is not MethodInfo { IsGenericMethod: true } call ||
			call.GetGenericMethodDefinition() != QueryHooks.Unique(typeof(ZDOHelper), "InitAndSet") ||
			call.GetGenericArguments()[0] != type || code[5].opcode != OpCodes.Ret ||
			code.Exists(op => op.labels.Count != 0 || op.blocks.Count != 0))
		{
			QueryHooks.Warn(typeof(ZDOExtraData), "Set");
			return code;
		}
		var setter = Resolve(type, out var body, out _);
		var find = QueryHooks.Unique(typeof(ZdoWrites), nameof(Find)).MakeGenericMethod(type);
		if (setter == null || field.FieldType != find.GetParameters()[0].ParameterType)
		{
			QueryHooks.Warn(typeof(ZDOExtraData), "Set");
			return code;
		}

		// Reuse the original call operand and literal arguments. A miss (or a
		// disabled optimization) takes the complete original allocation path.
		var miss = generator.DefineLabel();
		var fast = new List<CodeInstruction>
		{
			new(OpCodes.Ldsfld, field), new(OpCodes.Ldarg_0), new(OpCodes.Call, find),
			new(OpCodes.Dup), new(OpCodes.Brfalse, miss), new(OpCodes.Ldarg_1), new(OpCodes.Ldarg_2)
		};
		for (int i = 16; i < body.Length - 6; i++)
			fast.Add(new CodeInstruction(OpCodes.Ldc_I4_S, (sbyte)(body[i] - OpCodes.Ldc_I4_0.Value)));
		fast.Add(new CodeInstruction(OpCodes.Callvirt, setter));
		fast.Add(new CodeInstruction(OpCodes.Ret));
		var pop = new CodeInstruction(OpCodes.Pop);
		pop.labels.Add(miss);
		fast.Add(pop);
		fast.AddRange(code);
		return fast;
	}
}
