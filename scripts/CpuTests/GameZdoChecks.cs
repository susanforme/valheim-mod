using System.Reflection;
using System.Reflection.Emit;
using AllInOne.CommunityPatch;
using HarmonyLib;
using UnityEngine;

// Runs in an isolated context with the local, non-publicized game assemblies.
// Compare two object IDs so both paths use the same unmodified game storage code.
static class GameZdoChecks
{
    const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;

    public static void Run()
    {
        if (!(bool)typeof(ZdoWrites).GetMethod("Prepare", Hidden).Invoke(null, null))
            throw new Exception("Unsupported local ZDO write API: " + typeof(ZDOHelper).Module.ModuleVersionId);
        ZDOID.Reset();
        int count = 0;
        void Compare<T>(string getterName, params T[] values)
        {
            Type[] signature = [typeof(ZDOID), typeof(int), typeof(T)];
            var set = typeof(ZDOExtraData).GetMethod("Set", signature);
            var original = set.CreateDelegate<Func<ZDOID, int, T, bool>>();
            var patched = Rewrite<T>(set, signature);
            var read = typeof(ZDOExtraData).GetMethod(getterName, signature).CreateDelegate<Func<ZDOID, int, T, T>>();
            foreach (bool enabled in new[] { true, false })
            {
                ZdoWrites.Reset();
                typeof(ZdoWrites).GetField("compatible", Hidden).SetValue(null, enabled);
                ZdoWrites.Poll();
                var baseline = new ZDOID(123, enabled ? 1u : 3u);
                var candidate = new ZDOID(123, enabled ? 2u : 4u);
                foreach (int key in new[] { 10, -20, 10 })
                foreach (var value in values)
                {
                    bool changed = original(baseline, key, value);
                    if (patched(candidate, key, value) != changed ||
                        !Equals(read(baseline, key, default), read(candidate, key, default)))
                        throw new Exception($"Game ZDO mismatch: {typeof(T)}, key={key}, active={enabled}, write={count}");
                    count++;
                }
            }
        }
        Compare("GetInt", 1, 1, int.MinValue);
        Compare("GetLong", 1L, 1L, long.MaxValue);
        Compare("GetFloat", 1f, 1f, float.NaN, float.NaN);
        Compare("GetString", "wood", "wood", "stone");
        Compare("GetVec3", Vector3.up, Vector3.up, Vector3.zero);
        Compare("GetQuaternion", Quaternion.identity, Quaternion.identity, new Quaternion(0, 1, 0, 0));
        byte[] data = [4, 5];
        Compare("GetByteArray", data, data, new byte[] { 4, 5 }, Array.Empty<byte>());
        System.Console.WriteLine($"ZDO: {count} writes to seven local game wrappers matched, active and inactive. " +
            $"Game MVID={typeof(ZDOHelper).Module.ModuleVersionId:N}, utils MVID={typeof(BinarySearchDictionary<,>).Module.ModuleVersionId:N}");
    }

    static Func<ZDOID, int, T, bool> Rewrite<T>(MethodInfo set, Type[] signature)
    {
        // Resolve the tokens in each real wrapper, including the non-generic byte[] overload.
        var body = set.GetMethodBody().GetILAsByteArray();
        if (body is not [0x7e, _, _, _, _, 0x02, 0x03, 0x04, 0x28, _, _, _, _, 0x2a])
            throw new Exception("Unexpected Set wrapper: " + set);
        var input = new List<CodeInstruction>
        {
            new(OpCodes.Ldsfld, set.Module.ResolveField(BitConverter.ToInt32(body, 1))),
            new(OpCodes.Ldarg_0), new(OpCodes.Ldarg_1), new(OpCodes.Ldarg_2),
            new(OpCodes.Call, set.Module.ResolveMethod(BitConverter.ToInt32(body, 9))), new(OpCodes.Ret)
        };
        var target = new DynamicMethod("gameSet", typeof(bool), signature, typeof(GameZdoChecks), true);
        var il = target.GetILGenerator();
        var rewrite = typeof(ZdoWrites).GetMethod("Transpiler", Hidden);
        var output = ((IEnumerable<CodeInstruction>)rewrite.Invoke(null, [input, set, il])).ToList();
        if (output.Count(op => op.operand is MethodInfo { Name: "Find" }) != 1)
            throw new Exception("Local setter was not optimized: " + set);
        Bindings.Emit(il, output);
        return target.CreateDelegate<Func<ZDOID, int, T, bool>>();
    }
}
