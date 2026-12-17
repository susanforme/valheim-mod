using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;

namespace AllInOne.CommunityPatch;

// Patch the concrete Set wrappers, not the shared generic method. Keep the
// game's equality, pooled allocation and outer ZDO revision handling intact.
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

	// 1.0.32 has a constrained generic overload and a separate byte[] overload.
	// Select the same closed helper used by the concrete game wrapper.
	private static MethodInfo Helper(Type type)
	{
		MethodInfo generic = null;
		foreach (var method in typeof(ZDOHelper).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
		{
			if (method.Name != "InitAndSet" || method.ReturnType != typeof(bool)) continue;
			var args = method.GetParameters();
			if (args.Length != 4 || args[1].ParameterType != typeof(ZDOID) || args[2].ParameterType != typeof(int)) continue;
			if (!method.IsGenericMethod && args[3].ParameterType == type) return method;
			if (method.IsGenericMethodDefinition && method.GetGenericArguments().Length == 1 &&
				args[3].ParameterType == method.GetGenericArguments()[0]) generic = method;
		}
		return generic?.MakeGenericMethod(type);
	}

	// Match the game's actual Init(table, id); table[id].<setter>(key, value, ...)
	// sequence. Mono would resolve even an unreachable direct call to an old setter.
	[HarmonyPrepare]
	private static bool Prepare() => Resolve(typeof(int), out _, out _) != null;

	private static MethodInfo Resolve(Type type, out byte[] body, out string detail)
	{
		body = null;
		var init = QueryHooks.Unique(typeof(ZDOHelper), "Init");
		detail = null;
		try
		{
			var set = Helper(type);
			var il = set?.GetMethodBody()?.GetILAsByteArray();
			body = il;
			if (body == null ||
				body.Length < 22 || set.ReturnType != typeof(bool) || body[0] != OpCodes.Ldarg_0.Value || body[1] != OpCodes.Ldarg_1.Value ||
				body[2] != OpCodes.Call.Value || body[7] != OpCodes.Ldarg_0.Value || body[8] != OpCodes.Ldarg_1.Value ||
				body[9] != OpCodes.Callvirt.Value ||
				body[body.Length - 1] != OpCodes.Ret.Value) return null;

			var args = set.GetGenericArguments();
			MethodInfo Call(int offset) => set.Module.ResolveMethod(BitConverter.ToInt32(il, offset + 1), null, args) as MethodInfo;
			var first = Call(2);
			var lookup = Call(9);
			var table = typeof(BinarySearchDictionary<,>).MakeGenericType(typeof(int), type);
			if (init?.GetMethodBody()?.GetILAsByteArray().Length != 22 || first?.IsGenericMethod != true ||
				first.GetGenericMethodDefinition() != init || first.GetGenericArguments()[0] != type ||
				lookup?.Name != "get_Item" || lookup.ReturnType != table ||
				lookup.DeclaringType != typeof(Dictionary<,>).MakeGenericType(typeof(ZDOID), table)) return null;

			bool bytes = type == typeof(byte[]) && !set.IsGenericMethod;
			if (body.Length == (bytes ? 65 : 74))
			{
				var find = Call(19);
				var get = Call(30);
				var equals = Call(bytes ? 36 : 45);
				var put = Call(bytes ? 48 : 57);
				var add = Call(bytes ? 58 : 67);
				detail = $"{find} | {get} | {equals} | {put} | {add}";
				if (find?.DeclaringType != table || find.Name != "BinaryFindKeyIndex" ||
					get?.DeclaringType != table || get.Name != "GetValueByIndex" || get.ReturnType != type ||
					equals?.Name != "Equals" || equals.DeclaringType != (bytes ? typeof(object) : typeof(IEquatable<>).MakeGenericType(type)) ||
					put?.DeclaringType != table || put.Name != "SetValueByIndex" || put.ReturnType != typeof(void) ||
					add?.DeclaringType != table || add.Name != "Add") return null;
				var bind = QueryHooks.Unique(typeof(ZdoWrites), nameof(BindIndexed)).MakeGenericMethod(type);
				bind.Invoke(null, new object[] { get, put });
				return QueryHooks.Unique(typeof(ZdoWrites), nameof(WriteIndexed)).MakeGenericMethod(type);
			}
			if (body[body.Length - 6] != OpCodes.Callvirt.Value) return null;
			var setter = Call(body.Length - 6);
			detail = setter?.DeclaringType + "." + setter;
			if (setter?.DeclaringType != table || setter.IsStatic || setter.ContainsGenericParameters ||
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
			var helper = Helper(typeof(int));
			if (detail == null && helper != null)
			{
				// Gather the actual call targets even when the lookup sequence changed.
				try
				{
					var calls = new List<string>();
					foreach (var op in PatchProcessor.GetOriginalInstructions(helper))
						if (op.operand is MethodInfo call) calls.Add(call.DeclaringType + "." + call);
					detail = string.Join(" | ", calls);
				}
				catch (Exception e) { detail = e.GetType().Name; }
			}
			var info = string.Format(setter == null
				? "Unrecognized ZDO setter, retaining the original write path [ZDOHelper.{0} IL={1}] [Call target={2}] [BinarySearchDictionary Candidates={3}]"
				: "Matched the game’s ZDO setter [ZDOHelper.{0} IL={1}] [Call target={2}] [BinarySearchDictionary Candidates={3}]",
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

	// The build references predate the indexed API. Bind open delegates once
	// during patching, without a reflection call or allocation per field update.
	private static class Indexed<T>
	{
		internal static Func<BinarySearchDictionary<int, T>, int, T> Get;
		internal static Action<BinarySearchDictionary<int, T>, int, T> Put;
	}

	private static void BindIndexed<T>(MethodInfo get, MethodInfo put)
	{
		if (Indexed<T>.Put != null) return;
		Indexed<T>.Get = (Func<BinarySearchDictionary<int, T>, int, T>)get.CreateDelegate(
			typeof(Func<BinarySearchDictionary<int, T>, int, T>));
		Indexed<T>.Put = (Action<BinarySearchDictionary<int, T>, int, T>)put.CreateDelegate(
			typeof(Action<BinarySearchDictionary<int, T>, int, T>));
	}

	private static bool WriteIndexed<T>(BinarySearchDictionary<int, T> fields, int key, T value)
	{
		int index = fields.BinaryFindKeyIndex(key, out bool found);
		if (!found) fields.Add(key, value);
		else
		{
			// Default uses IEquatable<T> for the six scalar types and reference
			// equality for byte[], matching the two game overloads.
			if (EqualityComparer<T>.Default.Equals(Indexed<T>.Get(fields, index), value)) return false;
			Indexed<T>.Put(fields, index, value);
		}
		return true;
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
			code[4].opcode != OpCodes.Call || code[4].operand is not MethodInfo call ||
			call != Helper(type) || code[5].opcode != OpCodes.Ret ||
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
		if (!setter.IsStatic)
			for (int i = 16; i < body.Length - 6; i++)
				fast.Add(new CodeInstruction(OpCodes.Ldc_I4_S, (sbyte)(body[i] - OpCodes.Ldc_I4_0.Value)));
		fast.Add(new CodeInstruction(setter.IsStatic ? OpCodes.Call : OpCodes.Callvirt, setter));
		fast.Add(new CodeInstruction(OpCodes.Ret));
		var pop = new CodeInstruction(OpCodes.Pop);
		pop.labels.Add(miss);
		fast.Add(pop);
		fast.AddRange(code);
		return fast;
	}
}
