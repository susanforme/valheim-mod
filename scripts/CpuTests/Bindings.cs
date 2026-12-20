using System.Reflection;
using System.Reflection.Emit;
using AllInOne.CommunityPatch;
using HarmonyLib;
using UnityEngine;
using Mono.Cecil;
using Instruction = Mono.Cecil.Cil.Instruction;

// Read the game's IL from the reference, including real locals and branch
// targets. No Unity process or native detours are involved in these checks.
static class Bindings
{
    const BindingFlags Hidden = BindingFlags.Static | BindingFlags.NonPublic;
    static readonly Dictionary<short, OpCode> Opcodes = typeof(OpCodes).GetFields()
        .Select(f => (OpCode)f.GetValue(null)).ToDictionary(op => op.Value);

    internal static (ILGenerator, List<CodeInstruction>) ReadBody(ModuleDefinition game, MethodInfo method, DynamicMethod target)
    {
        var il = target.GetILGenerator();
        var locals = method.GetMethodBody().LocalVariables.Select(v => il.DeclareLocal(v.LocalType)).ToArray();
        var source = (MethodDefinition)game.LookupToken(method.MetadataToken);
        var labels = source.Body.Instructions.Select(op => op.Operand).OfType<Instruction>()
            .Distinct().ToDictionary(i => i, _ => il.DefineLabel());
        var code = new List<CodeInstruction>();
        foreach (var ins in source.Body.Instructions)
        {
            object operand = ins.Operand switch
            {
                Instruction jump => labels[jump],
                ParameterDefinition parameter => (byte)(parameter.Index + (method.IsStatic ? 0 : 1)),
                Mono.Cecil.Cil.VariableDefinition local => locals[local.Index],
                MemberReference member => method.Module.ResolveMember(member.MetadataToken.ToInt32()),
                _ => ins.Operand
            };
            var op = new CodeInstruction(Opcodes[ins.OpCode.Value], operand);
            if (labels.TryGetValue(ins, out var label)) op.labels.Add(label);
            code.Add(op);
        }
        return (il, code);
    }

    internal static Action<HeightmapBuilder, HeightmapBuilder.HMBuildData> Verify()
    {
        using var game = ModuleDefinition.ReadModule(typeof(HeightmapBuilder).Assembly.Location);
        (ILGenerator, List<CodeInstruction>) Read(MethodInfo method, DynamicMethod target) =>
            ReadBody(game, method, target);
        static List<CodeInstruction> Rewrite(Type patch, params object[] args) =>
            ((IEnumerable<CodeInstruction>)patch.GetMethod("Transpiler", Hidden).Invoke(null, args)).ToList();

        foreach (var (patch, method, call) in new[]
        {
            (typeof(PathTiles), typeof(Pathfinding).GetMethod("GetPath"), "Touch"),
            (typeof(SolidHeights), typeof(ZoneSystem).GetMethod("GetSolidHeight", [typeof(UnityEngine.Vector3),
                typeof(float), typeof(float).MakeByRefType(), typeof(UnityEngine.Transform)]), "Read"),
            (typeof(SupportPairs), typeof(WearNTear).GetMethod("UpdateSupport"), "Evaluate")
        })
        {
            var (il, body) = Read(method, new DynamicMethod("probe", typeof(void), Type.EmptyTypes));
            var changed = patch == typeof(PathTiles) ? Rewrite(patch, body, method) : Rewrite(patch, body, il, method);
            if (changed.Count(op => op.operand is MethodInfo m && m.DeclaringType == patch && m.Name == call) != 1)
                throw new Exception("Missing patch on " + method);
            foreach (var branch in changed.Where(op => op.operand is Label))
                if (changed.Count(op => op.labels.Contains((Label)branch.operand)) != 1)
                    throw new Exception("Dangling branch in " + method);
        }

        static List<CodeInstruction> Apply(Type type, string name, params object[] args) =>
            ((IEnumerable<CodeInstruction>)type.GetMethod(name, Hidden).Invoke(null, args)).ToList();
        {
            var carryTarget = new DynamicMethod("capacity", typeof(float), [typeof(Player)], typeof(Bindings), true);
            var (il, capacity) = Read(QueryHooks.Unique(typeof(Player), "GetMaxCarryWeight"), carryTarget);
            Emit(il, Apply(typeof(AllInOne.CarryWeight), "Capacity", capacity));
            AllInOne.CarryChecks.Run(carryTarget.CreateDelegate<Func<Player, float>>());
            var (_, pickup) = Read(QueryHooks.Unique(typeof(Player), "AutoPickup"),
                new DynamicMethod("pickup", typeof(void), Type.EmptyTypes));
            var patched = Apply(typeof(AllInOne.CarryWeight), "Pickup", pickup);
            if (patched.Count(op => op.operand is MethodInfo { Name: "PickupLimit" }) != 1)
                throw new Exception("Auto-pickup weight check missing");
        }
        // Verify the whole rewrite, including rejection of partial/unsafe matches.
        {
            const string method = "LoadChunks";
            var load = QueryHooks.Unique(typeof(ZDOMan), method);
            var enumerate = typeof(List<ZDO>).GetMethod("GetEnumerator", Type.EmptyTypes);
            void Probe(bool expected, Action<List<CodeInstruction>, int, int> mutate)
            {
                var (_, code) = Read(load, new DynamicMethod(method, typeof(void), Type.EmptyTypes));
                int first = code.FindIndex(op => op.Calls(enumerate));
                int second = code.FindLastIndex(op => op.Calls(enumerate));
                mutate(code, first, second);
                var before = code.Select(op => (op.opcode, op.operand)).ToArray();
                var result = Apply(typeof(WorldLoading), "AllInOne_ChunkCode", code, load);
                var calls = result.Select(op => op.operand).OfType<MethodInfo>()
                    .Where(m => m.DeclaringType == typeof(WorldLoading)).Select(m => m.Name);
                bool enabled = (bool)typeof(WorldLoading).GetField("chunkHook", Hidden).GetValue(null);
                if (enabled != expected || (expected ? !calls.SequenceEqual(new[] { "Open", "Index", "Register" })
                    : !result.Select(op => (op.opcode, op.operand)).SequenceEqual(before)))
                    throw new Exception("Incorrect world load rewrite or partial fallback.");
            }
            Probe(true, (_, _, _) => { });
            Probe(false, (c, a, b) => c[b + 9] = new(OpCodes.Nop));
            Probe(false, (c, a, b) => c[b + 14].operand = c[b + 2].operand);
            Probe(false, (c, a, b) => c[b - 1].opcode = OpCodes.Ldloc_2);
            Probe(false, (c, a, b) => c.Insert(b - 1, new(OpCodes.Call, typeof(GC).GetMethod("Collect", Type.EmptyTypes))));
            Probe(false, (c, a, b) => c.Insert(b + 12, new(OpCodes.Nop)));
            Probe(false, (c, a, b) => c.Add(new(OpCodes.Callvirt, enumerate)));
            Probe(false, (c, a, b) => c.RemoveAt(c.FindIndex(i => i.operand is MethodInfo { Name: "CreateZPackageForReading" })));
            Probe(true, (c, a, b) =>
            {
                c[a + 11] = new(OpCodes.Call, QueryHooks.Unique(typeof(WorldLoad), "Insert"));
                c.Insert(b - 1, new(OpCodes.Nop));
                c.Insert(0, new(OpCodes.Nop));
            });
        }
        var collision = QueryHooks.Unique(typeof(Heightmap), "RebuildCollisionMesh");
        var collisionGrid = new DynamicMethod("collision", typeof(int[]), [typeof(int)], typeof(Bindings), true);
        var (gridIL, fromCollision) = Read(collision, collisionGrid);
        int startGrid = fromCollision.FindIndex(op => op.operand is FieldInfo { Name: "s_tempIndices" });
        int setGrid = fromCollision.FindIndex(op => op.operand is MethodInfo { Name: "SetIndices" });
        gridIL.Emit(OpCodes.Ldarg_0);
        gridIL.Emit(OpCodes.Ldc_I4_1);
        gridIL.Emit(OpCodes.Add);
        gridIL.Emit(OpCodes.Stloc_0);
        Emit(gridIL, fromCollision.GetRange(startGrid, setGrid - 6 - startGrid));
        Emit(gridIL, fromCollision.GetRange(setGrid - 4, 2));
        gridIL.Emit(OpCodes.Ret);
        MulticoreChecks.OriginalIndices = collisionGrid.CreateDelegate<Func<int, int[]>>();
        var changedGrid = fromCollision.Where(op => op.operand is not MethodInfo { Name: "ToArray" }).ToList();
        if (Apply(typeof(TerrainMeshJobs), "AllInOne_Collision", changedGrid, collision)
            .Any(op => op.operand is MethodInfo { Name: "AllInOne_TryIndices" }))
            throw new Exception("Unexpected cache branch with modified collision loop");
        var bind = Apply(typeof(TerrainMeshJobs), "AllInOne_Collision", fromCollision, collision);
        int assign = bind.FindIndex(op => op.operand is MethodInfo { Name: "Assign" });
        if (assign <= 0 || bind[assign - 1].opcode != OpCodes.Ldarg_0 ||
            bind.Count != fromCollision.Count + 4 ||
            bind[startGrid + 3].operand is not MethodInfo { Name: "AllInOne_TryIndices" } ||
            bind[startGrid + 4].opcode != OpCodes.Brtrue || !Equals(bind[startGrid + 4].operand, bind[startGrid - 1].operand) ||
            bind.Any(op => op.operand is MethodInfo { Name: "set_sharedMesh" }))
            throw new Exception("Unexpected collider handoff");
        Action<Heightmap, WorldGenerator, Vector3> VertexLoop(bool patch)
        {
            var render = QueryHooks.Unique(typeof(Heightmap), "RebuildRenderMesh");
            var targetLoop = new DynamicMethod("vertices", typeof(void),
                [typeof(Heightmap), typeof(WorldGenerator), typeof(Vector3)], typeof(Bindings), true);
            var (il, inputMesh) = Read(render, targetLoop);
            var ops = patch ? Apply(typeof(TerrainMeshJobs), "AllInOne_Render", inputMesh, il, render) : inputMesh;
            if (patch && ops.Count(op => op.operand is MethodInfo { Name: "AllInOne_TryFillVertices" }) != 1)
                throw new Exception("Missing vertex branch");
            int begin = ops.FindIndex(op => op.operand is FieldInfo { Name: "s_tempVertices" });
            int end = ops.FindIndex(op => op.operand is MethodInfo { Name: "GetVertices" }) - 3;
            il.Emit(OpCodes.Ldarg_1);
            il.Emit(OpCodes.Stloc_0);
            il.Emit(OpCodes.Ldarg_0);
            il.Emit(OpCodes.Ldfld, typeof(Heightmap).GetField("m_width"));
            il.Emit(OpCodes.Ldc_I4_1);
            il.Emit(OpCodes.Add);
            il.Emit(OpCodes.Stloc_1);
            il.Emit(OpCodes.Ldarg_2);
            il.Emit(OpCodes.Stloc_2);
            Emit(il, ops.GetRange(begin, end - begin));
            foreach (var label in ops[end].labels) il.MarkLabel(label);
            il.Emit(OpCodes.Ret);
            return targetLoop.CreateDelegate<Action<Heightmap, WorldGenerator, Vector3>>();
        }
        LoadingChecks.Original = VertexLoop(false);
        LoadingChecks.Patched = VertexLoop(true);

        var walking = game.GetType("Character").Methods.Single(m => m.Name == "UpdateWalking");
        var boolCalls = walking.Body.Instructions.Where(op => op.Operand is MethodReference { Name: "SetBool" } method &&
            method.DeclaringType.Name == "ZSyncAnimation").ToArray();
        var parameters = new HashSet<string>();
        foreach (var call in boolCalls)
        {
            var load = call.Previous;
            while (load != null && load.OpCode != Mono.Cecil.Cil.OpCodes.Ldsfld) load = load.Previous;
            if (load?.Operand is not FieldReference hash || hash.DeclaringType.Name != "Character" ||
                hash.FieldType.FullName != "System.Int32" || !parameters.Add(hash.Name))
                throw new Exception("Review walking animation parameter reuse");
        }
        if (parameters.Count != 7) throw new Exception("Walking parameter count changed");
        System.Console.WriteLine($"Walking: {boolCalls.Length} bool calls, {parameters.Count} distinct hash fields.");

        foreach (var (patch, type, method, expected) in new[]
        {
            (typeof(VegetationSamples), typeof(ZoneSystem), "PlaceVegetation", 3),
            (typeof(EquipmentFields), typeof(VisEquipment), "UpdateEquipmentVisuals", 20),
            (typeof(ActiveAreas), typeof(ZDOMan), "ReleaseNearbyZDOS", 2),
            (typeof(MistQueries), typeof(ParticleMist), "Emit", 4),
            (typeof(MistQueries), typeof(ParticleMist), "MisterEmit", 2)
        })
        {
            var source = QueryHooks.Unique(type, method);
            var (il, inputBody) = Read(source, new DynamicMethod("probe", typeof(void), Type.EmptyTypes));
            var output = Rewrite(patch, inputBody, il, source);
            int count = output.Count(op => op.operand is MethodInfo m && m.DeclaringType == patch);
            if (count != expected || output.Count != inputBody.Count + count)
                throw new Exception($"Missing {method} patch, got {count} calls");
            var untouched = inputBody.Where(op => op.operand is MethodInfo m &&
                m.Name is "SetOwner" or "IsInPeerActiveArea" or "GetOwner" or "Emit" or "Range" or "get_onUnitSphere");
            if (!untouched.SequenceEqual(output.Where(untouched.Contains)))
                throw new Exception("Ownership or particle calls changed");
            if (method == "Emit")
            {
                var broken = inputBody.Where(op => op.operand is not MethodInfo { Name: "IsInsideOtherDemister" }).ToList();
                if (!Rewrite(patch, broken, il, source).SequenceEqual(broken))
                    throw new Exception("Partial mist rewrite");
                Rewrite(patch, inputBody, il, source);
            }
        }

        // Execute the original area predicate, passing the two singleton values
        // as arguments so no graphics manager or network scene is needed.
        var bounds = new DynamicMethod("bounds", typeof(bool),
            [typeof(Vector2s), typeof(Vector3), typeof(SimulationDistance), typeof(float)], typeof(Bindings), true);
        var (areaIL, area) = Read(typeof(ZNetScene).GetMethod("PointInsideActiveArea"), bounds);
        if (area[4].operand is not MethodInfo { Name: "GetSyncedSimulationDistance" } ||
            area[7].operand is not FieldInfo { Name: "m_zoneSize" })
            throw new Exception("Unexpected area inputs");
        area[3] = new(OpCodes.Ldarg_2);
        area[4] = new(OpCodes.Nop);
        area[6] = new(OpCodes.Ldarg_3);
        area[7] = new(OpCodes.Nop);
        Emit(areaIL, area);
        BatchChecks.Area = bounds.CreateDelegate<Func<Vector2s, Vector3, SimulationDistance, float, bool>>();
        var getters = (IEnumerable<MethodBase>)typeof(ZdoReads).GetMethod("Targets", Hidden).Invoke(null, null);
        foreach (MethodInfo get in getters)
        {
            var signature = get.GetParameters().Select(p => p.ParameterType).ToArray();
            var read = new DynamicMethod("read", get.ReturnType, signature, typeof(Bindings), true);
            var (il, inputGet) = Read(get, read);
            var output = Rewrite(typeof(ZdoReads), inputGet, get);
            if (output.Count(op => op.operand is MethodInfo { Name: "Read" }) != 1)
                throw new Exception("ZDO getter mismatch " + get);
            Emit(il, output);
            BatchChecks.Getters.Add(get.ReturnType, read);
        }
        if (BatchChecks.Getters.Count != 7 || QueryHooks.Unique(typeof(ZDOHelper), "GetValueOrDefault")
            .GetMethodBody().GetILAsByteArray().Length != 26) throw new Exception("Missing ZDO getter");

        var ttl = typeof(ZoneSystem).GetMethod("UpdateTTL");
        var (_, ttlCode) = Read(ttl, new DynamicMethod("ttl", typeof(void), Type.EmptyTypes));
        var occupancy = Rewrite(typeof(ZoneOccupancy), ttlCode);
        if (occupancy.Count(op => op.operand is MethodInfo { Name: "Occupied" }) != 1 ||
            occupancy.Count(op => op.operand is MethodInfo { Name: "Destroy" }) != 1 ||
            occupancy.Count(op => op.operand is MethodInfo { Name: "Remove" }) != 1)
            throw new Exception("TTL occupancy hook or original unload missing");
        if (typeof(Location).GetMethod("GetZoneLocation", [typeof(Vector2s)]).GetMethodBody().GetILAsByteArray().Length != 78 ||
            typeof(Location).GetMethod("GetZoneLocation", [typeof(Vector3)]).GetMethodBody().GetILAsByteArray().Length != 85 ||
            typeof(ZNetScene).GetMethod("HaveInstanceInSector").GetMethodBody().GetILAsByteArray().Length != 113 ||
            QueryHooks.Unique(typeof(ZDOHelper), "Init").GetMethodBody().GetILAsByteArray().Length != 22 ||
            QueryHooks.Unique(typeof(ZDOHelper), "InitAndSet").GetMethodBody().GetILAsByteArray().Length != 22)
            throw new Exception("Unexpected reference signatures");
        var writes = (IEnumerable<MethodBase>)typeof(ZdoWrites).GetMethod("Targets", Hidden).Invoke(null, null);
        foreach (MethodInfo set in writes)
        {
            var signature = set.GetParameters().Select(p => p.ParameterType).ToArray();
            var write = new DynamicMethod("set", typeof(bool), signature, typeof(Bindings), true);
            var (il, inputSet) = Read(set, write);
            var changed = Rewrite(typeof(ZdoWrites), inputSet, set, il);
            if (changed.Count(op => op.operand is MethodInfo { Name: "Find" }) != 1)
                throw new Exception("ZDO wrapper mismatch " + set);
            Emit(il, changed);
            WorldChecks.Setters.Add(signature[2], write);
        }
        if (WorldChecks.Setters.Count != 7) throw new Exception("Missing ZDO setter");

        // Execute the reference game's support loop without instantiating a
        // Unity building. Supply the two scratch lists and local inputs directly.
        var support = typeof(WearNTear).GetMethod("UpdateSupport");
        var pairs = new DynamicMethod("pairLoop", typeof(float),
            [typeof(List<Vector3>), typeof(List<float>), typeof(Vector3), typeof(float)], typeof(Bindings), true);
        var (builder, ops) = Read(support, pairs);
        int begin = ops.FindIndex(ops.FindLastIndex(op => op.operand is MethodInfo { Name: "GetSupport" }),
            op => op.operand is FieldInfo { Name: "s_tempSupportPoints" });
        var done = (Label)ops[begin + 3].operand;
        int end = ops.FindIndex(begin, op => op.labels.Contains(done));
        var center = ops.Select(op => op.operand).OfType<LocalBuilder>().First(local => local.LocalIndex == 5);
        var value = ops.Select(op => op.operand).OfType<LocalBuilder>().First(local => local.LocalIndex == 7);
        builder.Emit(OpCodes.Ldarg_2);
        builder.Emit(OpCodes.Stloc, center);
        builder.Emit(OpCodes.Ldarg_3);
        builder.Emit(OpCodes.Stloc, value);
        var loop = ops.GetRange(begin, end - begin);
        foreach (var op in loop)
        {
            if (op.operand is not FieldInfo field || op.opcode != OpCodes.Ldsfld) continue;
            op.opcode = field.Name switch
            {
                "s_tempSupportPoints" => OpCodes.Ldarg_0,
                "s_tempSupportPointValues" => OpCodes.Ldarg_1,
                _ => throw new Exception("Unexpected shared scratch data")
            };
            op.operand = null;
        }
        Emit(builder, loop);
        builder.MarkLabel(done);
        builder.Emit(OpCodes.Ldloc, value);
        builder.Emit(OpCodes.Ret);
        SimulationChecks.ReferencePairs = pairs.CreateDelegate<Func<List<Vector3>, List<float>, Vector3, float, float>>();

        var save = typeof(ZDOExtraData).GetMethod("PrepareSave");
        var (gen, input) = Read(save, new DynamicMethod("save", typeof(void), Type.EmptyTypes));
        var snapshot = Rewrite(typeof(ChunkSnapshot), input, gen);
        if (snapshot.Count(op => op.operand is MethodInfo { Name: "Copy" }) != 7 ||
            snapshot[1].operand is not MethodInfo { Name: "TryBatch" } ||
            !snapshot[24].labels.Contains((Label)snapshot[2].operand))
            throw new Exception("Save branch did not preserve the connection table");

        var methods = (IEnumerable<MethodBase>)typeof(LocalTransforms).GetMethod("TargetMethods", Hidden).Invoke(null, null);
        int replaced = 0;
        foreach (MethodInfo method in methods)
        {
            var (generator, body) = Read(method, new DynamicMethod("transform", typeof(void), Type.EmptyTypes));
            int expected = body.Where((op, i) => i > 0 && body[i - 1].opcode == OpCodes.Ldarg_0 &&
                op.operand is MethodInfo { Name: "get_transform" } && op.labels.Count == 0).Count();
            var output = Rewrite(typeof(LocalTransforms), body, generator);
            int calls = output.Count(op => op.operand is MethodInfo { Name: "Own" });
            if (expected != calls || output.Count != body.Count + calls) throw new Exception(method.Name);
            replaced += calls;
        }
        if (replaced == 0) throw new Exception("No local transform reads found");
        System.Console.WriteLine($"Reference IL matched seven save fields and {replaced} self-transform reads.");

        var original = typeof(HeightmapBuilder).GetMethod("Build");
        var target = new DynamicMethod("build", typeof(void),
            [typeof(HeightmapBuilder), typeof(HeightmapBuilder.HMBuildData)], typeof(Bindings), true);
        var (emit, instructions) = Read(original, target);
        var grid = Rewrite(typeof(TerrainJobs), instructions, emit, original);
        if (grid.Count(op => op.operand is MethodInfo { Name: "Fill" }) != 1) throw new Exception("Missing terrain branch");
        Emit(emit, grid);
        return target.CreateDelegate<Action<HeightmapBuilder, HeightmapBuilder.HMBuildData>>();
    }

    internal static void Emit(ILGenerator emit, List<CodeInstruction> grid)
    {
        foreach (var op in grid)
        {
            foreach (var label in op.labels) emit.MarkLabel(label);
            switch (op.operand)
            {
                case null: emit.Emit(op.opcode); break;
                case FieldInfo f: emit.Emit(op.opcode, f); break;
                case MethodInfo m: emit.Emit(op.opcode, m); break;
                case ConstructorInfo c: emit.Emit(op.opcode, c); break;
                case LocalBuilder l: emit.Emit(op.opcode, l); break;
                case Label l: emit.Emit(op.opcode, l); break;
                case Type t: emit.Emit(op.opcode, t); break;
                case byte i: emit.Emit(op.opcode, i); break;
                case sbyte i: emit.Emit(op.opcode, i); break;
                case float f: emit.Emit(op.opcode, f); break;
                case double d: emit.Emit(op.opcode, d); break;
                default: throw new Exception(op.ToString());
            }
        }
    }
}
