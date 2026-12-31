using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.Loader;
using HarmonyLib;
using Mono.Cecil;

// Use the installed build's metadata, including non-public members. Never start
// the plugin or install Harmony detours in the offline test process.
static class GameCompatibility
{
    public static void Run(string managed, string path)
    {
        using var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(managed);
        using var plugin = ModuleDefinition.ReadModule(path, new ReaderParameters { AssemblyResolver = resolver });
        var names = plugin.AssemblyReferences.Select(a => a.Name)
            .Where(n => File.Exists(Path.Combine(managed, n + ".dll"))).ToHashSet();
        int references = 0, patches = 0;
        foreach (var type in plugin.GetTypeReferences().Where(t => names.Contains(t.Scope.Name)))
        {
            if (type.Resolve() == null) throw new TypeLoadException(type.FullName);
            references++;
        }
        foreach (var member in plugin.GetMemberReferences())
        {
            if (member.DeclaringType is ArrayType || !names.Contains(member.DeclaringType.Scope.Name)) continue;
            if (member.Resolve() == null) throw new MissingMemberException(member.FullName);
            references++;
        }

        // Harmony combines type-level and method-level target attributes.
        // Dynamic TargetMethods are outside the scope of this metadata check.
        foreach (var type in plugin.GetTypes())
        {
            var common = type.CustomAttributes.Where(a => a.AttributeType.Name == "HarmonyPatch").ToArray();
            if (common.Length == 0) continue;
            foreach (var patch in type.Methods)
            {
                var specific = patch.CustomAttributes.Where(a => a.AttributeType.Name == "HarmonyPatch").ToArray();
                var transpiler = patch.Name == "Transpiler" || patch.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyTranspiler");
                if (!transpiler && specific.Length == 0 && patch.Name is not ("Prefix" or "Postfix" or "Finalizer") &&
                    !patch.CustomAttributes.Any(a => a.AttributeType.Name is "HarmonyPrefix" or "HarmonyPostfix" or "HarmonyFinalizer")) continue;
                var args = common.Concat(specific).SelectMany(a => a.ConstructorArguments).ToArray();
                var owner = args.Select(a => a.Value).OfType<TypeReference>().LastOrDefault();
                if (owner == null || !names.Contains(owner.Scope.Name)) continue;
                var name = args.Select(a => a.Value).OfType<string>().LastOrDefault();
                name = args.LastOrDefault(a => a.Type.Name == "MethodType").Value switch
                {
                    (int)MethodType.Getter => "get_" + name, (int)MethodType.Setter => "set_" + name,
                    (int)MethodType.Constructor => ".ctor", (int)MethodType.StaticConstructor => ".cctor", _ => name
                };
                if (name == null) continue;
                var signature = args.LastOrDefault(a => a.Type.FullName == "System.Type[]").Value as CustomAttributeArgument[];
                var matches = owner.Resolve().Methods.Where(m => m.Name == name && (signature == null ||
                    m.Parameters.Select(p => p.ParameterType.FullName.TrimEnd('&')).SequenceEqual(
                        signature.Select(a => ((TypeReference)a.Value).FullName)))).ToArray();
                if (matches.Length != 1) throw new Exception($"{patch} matched {matches.Length} targets for {owner}.{name}");
                patches++;
                if (transpiler) continue;
                foreach (var arg in patch.Parameters)
                    if (!arg.Name.StartsWith("__") && !arg.CustomAttributes.Any(a => a.AttributeType.Name == "HarmonyArgument")
                        && !matches[0].Parameters.Any(p => p.Name == arg.Name))
                        throw new Exception($"{patch}: missing argument {arg.Name} on {matches[0]}");
            }
        }
        System.Console.WriteLine($"Compatibility: {references} references, {patches} Harmony bindings in {names.Count} assemblies.");
        var assembly = AssemblyLoadContext.GetLoadContext(typeof(GameCompatibility).Assembly).LoadFromAssemblyPath(path);
        CheckUpgrade(assembly);
        CheckStations(assembly);
        CheckChestItems(assembly);
        CheckPickupReach(assembly);
        CheckHandledInteractions(assembly);
        CheckBaseHooks(assembly);
        var party = Path.Combine(managed, "PlayFabParty.dll");
        if (File.Exists(party))
        {
            using var sdk = ModuleDefinition.ReadModule(party);
            var manager = sdk.GetType("PlayFab.Party.PlayFabMultiplayerManager");
            var get = manager.Methods.Single(m => m.Name == "Get");
            var token = manager.Methods.Single(m => m.Name == "UpdateEntityToken");
            var start = manager.Methods.Single(m => m.Name == "Start");
            var state = manager.Methods.Single(m => m.Name == "get_State");
            if (!get.IsStatic || get.HasParameters || get.ReturnType.FullName != manager.FullName ||
                token.IsStatic || token.Parameters.Count != 1 || token.Parameters[0].ParameterType.FullName != "System.String" ||
                start.IsStatic || start.HasParameters || state.IsStatic || state.HasParameters ||
                !state.ReturnType.Resolve().Fields.Any(f => f.Name == "Initialized"))
                throw new Exception("Party lookup hook no longer matches the installed SDK.");
        }
        CheckRewrites(assembly);
    }

    // HarmonyX continues calling prefixes after Seasons, Epic Loot or OdinHorse
    // has handled the action. The other mod may deliberately return false.
    static void CheckHandledInteractions(Assembly plugin)
    {
        foreach (var (type, hook) in new[] {
            ("AllInOne.Patch_Player_Repair_Area", "AllInOne_RepairArea"),
            ("AllInOne.Domestication.TameInteraction", "AllInOne_UseTamingItem"),
            ("AllInOne.SkillFeatures.AnimalTaming+HandFeed", "AllInOne_HandFeed"),
            ("AllInOne.Patch_Tameable_Interact_Command", "AllInOne_EnableCommand") })
        {
            var method = plugin.GetType(type, true).GetMethod(hook, BindingFlags.NonPublic | BindingFlags.Static);
            if (hook == "AllInOne_HandFeed" ? !method.IsDefined(typeof(HarmonyPostfix)) :
                !method.IsDefined(typeof(HarmonyPrefix)) || method.GetCustomAttribute<HarmonyPriority>()?.info.priority != Priority.Low)
                throw new Exception($"Wrong patch order for {hook}");
            var parameters = method.GetParameters();
            if (!parameters.Any(p => p.Name == "__runOriginal")) throw new Exception($"Missing action guard on {hook}");
            foreach (bool result in new[] { false, true })
            {
                object[] values = parameters.Select(p => p.Name switch
                {
                    "__runOriginal" => (object)false, "__result" or "__state" => result, _ => null
                }).ToArray();
                if (method.Invoke(null, values) is true || parameters.Any(p =>
                    p.Name == "__state" && (bool)values[p.Position] ||
                    p.Name == "__result" && (bool)values[p.Position] != result))
                    throw new Exception($"Already handled action overwritten by {hook}");
            }
        }
    }

    static void CheckBaseHooks(Assembly plugin)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        MethodInfo Method(string type, string name) => plugin.GetType("AllInOne." + type, true).GetMethod(name, flags);
        var serverPatch = Method("AllInOnePlugin", "ServerPatch");
        foreach (var (type, expected) in new[] { ("RescueEnemies", true), ("TeamRevival", false), ("InstantLoot", true) })
            if (!expected.Equals(serverPatch.Invoke(null, [plugin.GetType("AllInOne." + type, true)])))
                throw new Exception("Incorrect dedicated patch scope for " + type);
        var request = (ZPackage)Method("NetworkProtocol", "CreatePacket").Invoke(null, null);
        var actor = new ZDOID(123, 5u);
        request.Write(actor);
        request.Write((byte)1);
        request.Write(0L);
        request.Write(1L);
        request.SetPos(0);
        if (request.Size() != 33 || Method("NetworkProtocol", "TryReadHeader").Invoke(null, [request]) is not true ||
            request.ReadLong() != actor.UserID || request.ReadUInt() != actor.ID)
            throw new Exception("Rescue request does not match the installed ZPackage encoding.");
        var owns = Method("CommunityPatch.StreamingDiagnostics", "Owns");
        foreach (var (type, debugOnly) in new[] {
            ("WorldFrameTimings", true), ("SceneAwakeTimings", true), ("Client.CloneCallbacks", true),
            ("SpawnZoneBudget", false), ("SceneCreation", false), ("PartyLookup", false) })
            if ((bool)owns.Invoke(null, new object[] { plugin.GetType("AllInOne.CommunityPatch." + type, true) }) != debugOnly)
                throw new Exception("Incorrect registration scope for " + type);
        var taming = plugin.GetType("AllInOne.Domestication.TameManager", true);
        var drops = plugin.GetType("AllInOne.Logistics.LogisticsLocks", true);
        if (Method("TamingDomain", "IsServerPatch").Invoke(null, [taming]) is not true ||
            Method("StorageDomain", "IsServerPatch").Invoke(null, [drops]) is not true ||
            !Method("Logistics.LogisticsLocks", "PlayerDrop").IsDefined(typeof(HarmonyPostfix)) ||
            new[] { "AllInOne_CheckHunger", "AllInOne_CanConsume", "AllInOne_CanTame" }.Any(name =>
                !taming.GetMethod(name, flags).IsDefined(typeof(HarmonyPrefix))))
            throw new Exception("Wild feeding and player-drop tracking must run on dedicated servers.");
        var stock = plugin.GetType("AllInOne.Logistics.StockEvents", true);
        if (Method("StorageDomain", "IsServerPatch").Invoke(null, [stock]) is not true ||
            !Method("Logistics.StockEvents", "AllInOne_Removing").IsDefined(typeof(HarmonyPrefix)) ||
            new[] { "AllInOne_LocalWrite", "AllInOne_Replicated", "AllInOne_Owner" }.Any(name =>
                !Method("Logistics.StockEvents", name).IsDefined(typeof(HarmonyPostfix))))
            throw new Exception("Dedicated stock event hooks are not registered");
        var wear = Method("CommunityPatch.Client.BuildingBatch", "AllInOne_Health");
        var rescue = Method("Terrain.Caves.Patches.Character_UnderWorldCheck_Patch", "AllInOne_CheckTerrain");
        var ray = Method("Terrain.Caves.Patches.Player_PieceRayTest_Patch", "AllInOne_PieceRayTest");
        if (!wear.GetCustomAttribute<HarmonyAfter>().info.after.Contains("shudnal.Seasons") ||
            !rescue.GetCustomAttribute<HarmonyAfter>().info.after.Contains("server_devcommands") ||
            !ray.GetCustomAttribute<HarmonyBefore>().info.before.Contains("Raelaziel.OdinArchitect") ||
            ray.GetCustomAttribute<HarmonyPriority>().info.priority != Priority.High ||
            !new[] { rescue, ray }.All(m => m.GetParameters().Any(p => p.Name == "__runOriginal")))
            throw new Exception("Base compatibility ordering or cancellation guard missing");
        if (rescue.Invoke(null, [null, false]) is not false)
            throw new Exception("Cancelled terrain check should stay cancelled");
        var targets = Method("CommunityPatch.BaseLoopTimings", "AllInOne_Batches");
        var methods = ((IEnumerable<MethodBase>)targets.Invoke(null, null)).ToArray();
        if (!targets.IsDefined(typeof(HarmonyTargetMethods)) || methods.Length != 3 ||
            methods.Any(m => m.DeclaringType != typeof(MonoUpdatersExtra) || m.GetParameters()[2].ParameterType != typeof(string)))
            throw new Exception("Batch timing scope binding changed");
    }

    static void CheckPickupReach(Assembly plugin)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
        var type = plugin.GetType("AllInOne.LootTweaksPickup", true);
        var capture = type.GetMethod("AllInOne_CaptureReach", flags);
        var restore = type.GetMethod("AllInOne_RestoreReach", flags);
        string[] owners = ["Raelaziel.OdinHorse", "randyknapp.mods.epicloot"];
        if (!owners.All(capture.GetCustomAttribute<HarmonyBefore>().info.before.Contains) ||
            !owners.All(restore.GetCustomAttribute<HarmonyAfter>().info.after.Contains))
            throw new Exception("Pickup reach must wrap both temporary modifiers");
        var player = (Player)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(Player));
        player.m_autoPickupRange = 4f;
        for (int i = 0; i < 10; i++)
        {
            object[] args = [player, null];
            capture.Invoke(null, args);
            float horse = player.m_autoPickupRange;
            player.m_autoPickupRange += 1.5f;
            float loot = player.m_autoPickupRange;
            player.m_autoPickupRange *= 1.5f;
            if (player.m_autoPickupRange != 8.25f) throw new Exception("Mounted pickup range drifted");
            player.m_autoPickupRange = horse;
            player.m_autoPickupRange = loot;
            restore.Invoke(null, args);
            if (player.m_autoPickupRange != 4f) throw new Exception("Mounted pickup radius leaked");
        }
    }

    static void CheckUpgrade(Assembly plugin)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
        var upgrade = plugin.GetType("AllInOne.InventoryFeatures.UpgradeEquipment", true);
        using var game = ModuleDefinition.ReadModule(typeof(InventoryGui).Assembly.Location);
        var craft = game.GetType("InventoryGui").Methods.Single(m => m.Name == "DoCrafting");
        var calls = craft.Body.Instructions.Select(i => i.Operand).OfType<MethodReference>().Select(m => m.Name).ToList();
        int unequip = calls.IndexOf("UnequipItem");
        if (!upgrade.GetMethod("AllInOne_CaptureUpgrade", hidden).IsDefined(typeof(HarmonyPrefix)) ||
            !upgrade.GetMethod("AllInOne_RestoreUpgrade", hidden).IsDefined(typeof(HarmonyFinalizer)) ||
            unequip < 0 || calls.IndexOf("RemoveItem", unequip) < 0 || calls.IndexOf("AddItem", unequip) < 0)
            throw new Exception("Recheck the equipment replacement path in InventoryGui.DoCrafting.");
    }

    static void CheckStations(Assembly plugin)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
        var recovery = plugin.GetType("AllInOne.Flora.CropRecovery", true);
        var farming = plugin.GetType("AllInOne.FarmingModule", true).GetMethod("ServerPatch", hidden);
        if (farming.Invoke(null, [recovery]) is not true ||
            !recovery.GetMethod("AllInOne_QueueCrop", hidden).IsDefined(typeof(HarmonyPostfix)) ||
            typeof(ZNetScene).GetMethod("CreateObject", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance,
                null, [typeof(ZDO)], null)?.ReturnType != typeof(UnityEngine.GameObject))
            throw new Exception("Loaded crops must be checked on clients and dedicated servers.");
        var ore = plugin.GetType("AllInOne.Stations.ManualOre", true);
        var feed = plugin.GetType("AllInOne.CraftFromContainers+Smelter_OnAddOre_Patch", true);
        var server = plugin.GetType("AllInOne.Production", true).GetMethod("IsServerPatch", hidden);
        if (server.Invoke(null, [ore]) is not true || server.Invoke(null, [feed]) is not false ||
            ore.GetField("Peers", hidden)?.FieldType.GetGenericTypeDefinition().FullName != "AllInOne.PeerChannel`1" ||
            !ore.GetMethod("AllInOne_ValidateOre", hidden).IsDefined(typeof(HarmonyPrefix)) ||
            !feed.GetMethod("AllInOne_AddOre").IsDefined(typeof(HarmonyPrefix)))
            throw new Exception("Furnace input dispatch must run on the owner and keep manual input client-side.");
        var rename = plugin.GetType("AllInOne.StationRename", true).GetMethod("AllInOne_RenameStation", hidden);
        var harvest = plugin.GetType("AllInOne.Planting.AreaHarvest", true).GetMethod("AllInOne_AreaHarvest", hidden);
        if (!rename.IsDefined(typeof(HarmonyPrefix)) || !harvest.IsDefined(typeof(HarmonyPrefix)) ||
            rename.GetCustomAttribute<HarmonyPriority>()?.info.priority != Priority.First ||
            rename.Invoke(null, [null, null, false, false, true]) is not true ||
            rename.Invoke(null, [null, null, false, true, false]) is not false)
            throw new Exception("Station rename lost priority or intercepted ordinary use.");
        // HarmonyX still dispatches the area harvest prefix after a handled alternate use.
        foreach (bool held in new[] { false, true }) harvest.Invoke(null, [null, null, held, true, false]);
        // Selecting a prefab, clearing the filter and toggling automation have
        // distinct wire shapes. A legacy cycle request must never clear a filter.
        var toggle = plugin.GetType("AllInOne.StationToggle", true);
        var write = toggle.GetMethod("WriteAction", hidden);
        var read = toggle.GetMethod("ReadAction", hidden);
        foreach (var input in new string[] { null, "", "CopperOre", "SilverOre" })
        {
            var packet = new ZPackage();
            write.Invoke(null, [packet, input, null]);
            packet.SetPos(0);
            object[] values = [packet, null, null];
            if (read.Invoke(null, values) is not true || (string)values[1] != input || values[2] != null)
                throw new Exception("Station input request changed in transit.");
        }
        var legacy = new ZPackage();
        legacy.Write(true);
        legacy.SetPos(0);
        if (read.Invoke(null, [legacy, null, null]) is not false)
            throw new Exception("Legacy station recipe request accepted without a prefab.");
        var insert = toggle.GetMethod("AfterUse", hidden)
            .CreateDelegate<Func<string, string, string, string>>();
        using var game = ModuleDefinition.ReadModule(typeof(Smelter).Assembly.Location);
        const string use = "[<color=yellow><b>$KEY_Use</b></color>]";
        int count = 0;
        foreach (string type in new[] { "Smelter", "CookingStation", "Fireplace", "Fermenter", "Beehive", "SapCollector" })
        {
            var templates = game.GetType(type).Methods.Where(m => m.HasBody && m.Name.Contains("Hover"))
                .SelectMany(m => m.Body.Instructions).Select(i => i.Operand).OfType<string>()
                .Where(text => text.Contains(use)).ToList();
            if (templates.Count == 0) throw new Exception("Missing vanilla use prompt on " + type);
            foreach (string raw in templates)
            {
                string key = use.Replace("$KEY_Use", "R");
                string text = raw.Replace(use, key) + "\n[1-8]";
                int end = text.IndexOf('\n', text.IndexOf(key, StringComparison.Ordinal));
                if (insert(text, key, "[U]") != text.Insert(end, "\n[U]") ||
                    insert(text[..end], key, "[U]") != text[..end] + "\n[U]")
                    throw new Exception("Station hint displaced the original controls on " + type);
                count++;
            }
        }

        // Exercise the original world and replication formats, using independent IDs.
        var state = plugin.GetType("AllInOne.StationState", true);
        int field = (int)state.GetField("Key", hidden).GetValue(null);
        var keys = plugin.GetType("AllInOne.SaveKeys", true);
        int Key(string name) => ((string)keys.GetField(name, hidden).GetRawConstantValue()).GetStableHashCode();
        int output = Key("StationOutput"), label = Key("StationName"), target = Key("StationTarget");
        var revision = state.GetMethod("Revision", hidden).CreateDelegate<Func<ZDO, int>>();
        var load = typeof(ZDO).GetMethod("Load");
        var world = Enum.GetValues(load.GetParameters()[1].ParameterType).Cast<object>().MaxBy(Convert.ToInt32);
        foreach (int value in new[] { 0, 1, 2 })
        {
            var source = new ZDO { m_uid = new ZDOID(4321, (uint)(value + 10)) };
            if (value > 0) ZDOExtraData.Set(source.m_uid, field, value);
            var goods = value == 0 ? Array.Empty<byte>() : new byte[] { 1, 4, 67, 111, 97, 108, 3, 0, 0, 0, 1, 1, 65 };
            ZDOExtraData.Set(source.m_uid, output, goods);
            ZDOExtraData.Set(source.m_uid, label, "炭窑");
            ZDOExtraData.Set(source.m_uid, target, "A");
            var disk = new ZPackage();
            ZDOExtraData.PrepareSave();
            try { source.Save(disk); }
            finally { ZDOExtraData.ClearSave(); }
            var restored = new ZDO();
            disk.SetPos(0);
            load.Invoke(restored, [disk, world]);
            var wire = new ZPackage();
            restored.Serialize(wire);
            wire.SetPos(0);
            var replica = new ZDO { m_uid = new ZDOID(4321, (uint)(value + 20)) };
            replica.Deserialize(wire);
            foreach (var record in new[] { restored, replica })
                if (record.GetString(label) != "炭窑" || record.GetString(target) != "A" ||
                    !(record.GetByteArray(output) ?? []).SequenceEqual(goods))
                    throw new Exception("Station name, target or pending items changed after replication.");
            if (revision(restored) != value || revision(replica) != value || disk.GetPos() != disk.Size() || wire.GetPos() != wire.Size())
                throw new Exception("Station state changed after world save or ZDO replication.");
        }
        // Simulate a handoff on the game record. Owner revision, lease marker
        // and settings revision must all agree, including at UInt16 wrap.
        var leaseType = plugin.GetType("AllInOne.LineDispatch+Lease", true);
        var recordA = new ZDO { m_uid = new ZDOID(4321, 101), OwnerRevision = ushort.MaxValue };
        typeof(ZDO).GetProperty("Valid", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recordA, true);
        var lease = Activator.CreateInstance(leaseType, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
            null, [recordA], null);
        bool Current(long stamp) => (bool)leaseType.GetMethod("Current", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(lease, [stamp]);
        if (!Current(42)) throw new Exception("Rejected an unchanged station.");
        recordA.OwnerRevision = 0;
        typeof(ZDO).GetProperty("Owner", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).SetValue(recordA, true);
        if (Current(42)) throw new Exception("Unrelated ownership change accepted.");
        ZDOExtraData.Set(recordA.m_uid, Key("StationLease"), 42L);
        if (!Current(42) || Current(41)) throw new Exception("Owner epoch wrap or stale lease check failed.");
        ZDOExtraData.Set(recordA.m_uid, field, 2);
        if (Current(42)) throw new Exception("Renamed station retained an in-flight lease.");
        System.Console.WriteLine($"Compatibility: {count} station use prompts, world save/load and ZDO serialization passed.");
    }

    static void CheckChestItems(Assembly plugin)
    {
        const BindingFlags hidden = BindingFlags.NonPublic | BindingFlags.Static;
        var order = plugin.GetType("AllInOne.MultiUser.ChestOrder", true);
        var read = order.GetMethod("ReadPayload", hidden);
        var reading = order.GetMethod("ReadingTransfer", hidden);
        foreach (bool marked in new[] { false, true })
        {
            var item = new ItemDrop.ItemData { m_stack = 11, m_cheated = marked, m_pickedUp = true, m_gridPos = new Vector2i(4, 2) };
            item.m_customData.Add("test", "warehouse");
            var packet = new ZPackage();
            item.Save(packet);
            packet.SetPos(0);
            var (_, restored) = ((int, ItemDrop.ItemData))read.Invoke(null, [packet]);
            if (restored.m_cheated != marked || !restored.m_pickedUp || restored.m_stack != 11 || restored.m_gridPos != item.m_gridPos ||
                restored.m_customData["test"] != "warehouse" || packet.GetPos() != packet.Size() ||
                (bool)reading.Invoke(null, [packet]))
                throw new Exception("Chest transfer did not preserve the installed game's item format.");
        }
        System.Console.WriteLine("Compatibility: chest payloads preserved both flags with the installed game serializer.");
    }

    static void CheckRewrites(Assembly plugin)
    {
        using var game = ModuleDefinition.ReadModule(typeof(WearNTear).Assembly.Location);
        const BindingFlags declared = BindingFlags.DeclaredOnly | BindingFlags.NonPublic | BindingFlags.Public;
        int count = 0;
        void Verify(Type target, string name, string patch, string rewrite, params string[] expected)
        {
            var method = target == typeof(BaseAI) && name == "CanSenseTarget"
                ? target.GetMethod(name, declared | BindingFlags.Static)
                : target.GetMethod(name, declared | BindingFlags.Instance | BindingFlags.Static);
            var (il, code) = Bindings.ReadBody(game, method, new DynamicMethod(name, typeof(void), Type.EmptyTypes));
            var type = plugin.GetType("AllInOne." + patch) ?? plugin.GetType(patch, true);
            var apply = type.GetMethod(rewrite, declared | BindingFlags.Static);
            if (rewrite.StartsWith("AllInOne_") && !apply.IsDefined(typeof(HarmonyTranspiler)))
                throw new Exception("Missing HarmonyTranspiler on " + apply);
            var args = apply.GetParameters().Select(p => p.ParameterType == typeof(ILGenerator) ? (object)il :
                p.ParameterType == typeof(MethodBase) ? (object)method : code).ToArray();
            var result = ((IEnumerable<CodeInstruction>)apply.Invoke(null, args)).ToList();
            if (rewrite == "AllInOne_Items")
            {
                int i = result.FindIndex(op => op.operand is MethodInfo { Name: "Instantiate" } m &&
                    m.DeclaringType?.FullName == "SoftReferenceableAssets.SoftReferenceUtility");
                if (i < 2 || i + 7 >= result.Count || method.GetParameters()[0].ParameterType != typeof(ZoneSystem.ZoneLocation) ||
                    result[i - 2].operand is not MethodInfo { Name: "BeginClone" } || result[i - 1].opcode != OpCodes.Stloc ||
                    result[i + 1].opcode != OpCodes.Ldloc || !Equals(result[i - 1].operand, result[i + 1].operand) ||
                    result[i + 2].opcode != OpCodes.Ldarg_1 || result[i + 3].operand is not MethodInfo { Name: "EndClone" } ||
                    result[i + 6].opcode != OpCodes.Ldc_I4_1 || result[i + 7].operand is not MethodInfo { Name: "ActivateProxy" } ||
                    result.Count(op => op.operand is MethodInfo { Name: "SetActive" }) != 3)
                    throw new Exception("Proxy timers must preserve the clone and all three template toggles.");
            }
            if (rewrite is "AllInOne_Near" or "AllInOne_Distant")
            {
                int i = result.FindIndex(op => op.operand is MethodInfo { Name: "CreateObject" });
                if (i < 5 || result[i - 3].opcode != OpCodes.Brtrue ||
                    result[i - 3].operand is not Label exit ||
                    !result.Any(op => op.labels.Contains(exit) && (op.opcode == OpCodes.Leave || op.opcode == OpCodes.Leave_S)) ||
                    result[i - 5].opcode != result[i - 1].opcode || !Equals(result[i - 5].operand, result[i - 1].operand) ||
                    result.Count(op => op.operand is MethodInfo { Name: "CreateObject" }) != 1)
                    throw new Exception("Prefab pacing must exit the loop without fabricating a failed creation.");
            }
            if (rewrite == "AllInOne_Near")
            {
                int divisor = result.FindIndex(op => op.operand is MethodInfo { Name: "Divisor" });
                if (divisor < 2 || result[divisor - 2].operand is not MethodInfo { Name: "get_Count" } ||
                    result[divisor - 1].opcode != OpCodes.Dup || result[divisor + 1].opcode != OpCodes.Div)
                    throw new Exception("Near count not preserved for the game's burst calculation.");
            }
            if (rewrite == "AllInOne_ResetBeforeSnap")
            {
                int i = result.FindIndex(op => op.operand is MethodInfo { Name: "ResetManualSnapPointToAuto" });
                if (i < 0 || i + 3 >= result.Count || result[i + 1].opcode != OpCodes.Ldarg_0 ||
                    result[i + 2].operand is not FieldInfo { Name: "m_tempSnapPoints1" } ||
                    result[i + 3].operand is not MethodInfo { Name: "Clear" } || result[i + 1].labels.Count != 0)
                    throw new Exception("Vanilla cycle-key branches must not bypass the conditional snap reset.");
            }
            var callOwner = type.Name switch
            {
                "Player_AutoPickup_PreventAutoPickupInExtraSlots" => plugin.GetType("AllInOne.InventoryFeatures.AutomaticPickup", true),
                "Patch_Player_UpdatePlacementGhost_Tilt" => plugin.GetType("AllInOne.BuildTilt", true),
                "Humanoid_Pickup" => plugin.GetType("AllInOne.InventoryFeatures.ManualPickup", true),
                _ => type
            };
            foreach (var call in expected.GroupBy(name => name))
                if (result.Count(op => op.operand is MethodInfo m && m.DeclaringType == callOwner && m.Name == call.Key) != call.Count())
                    throw new Exception($"Missing or repeated {type}.{call.Key} in {method}");
            if (type.Name == "SpawnTimings" && rewrite == "Logging")
            {
                int index = result.FindIndex(op => op.operand is MethodInfo m && m.DeclaringType == typeof(ZLog) && m.Name == "Log");
                if (result.Count(op => op.operand is MethodInfo m && m.DeclaringType == typeof(ZLog) && m.Name == "Log") != 1 ||
                    index < 2 || index + 2 >= result.Count ||
                    result[index - 2].operand is not MethodInfo { Name: "LogStart" } ||
                    result[index - 1].opcode != OpCodes.Stloc || result[index + 1].opcode != OpCodes.Ldloc ||
                    !Equals(result[index - 1].operand, result[index + 1].operand) ||
                    result[index + 2].operand is not MethodInfo { Name: "LogEnd" })
                    throw new Exception("Spawn log must execute once between the paired timers.");
            }
            foreach (var branch in result.Where(op => op.operand is Label))
                if (result.Count(op => op.labels.Contains((Label)branch.operand)) != 1)
                    throw new Exception("Dangling branch in " + method);
            count++;
        }
        Verify(typeof(InventoryGui), "DoCrafting", "CraftFromContainers+PrepareCraft", "AllInOne_CraftDebit", "ConsumeAlternative");
        Verify(typeof(ZDOMan), "LoadChunks", "CommunityPatch.WorldLoading", "AllInOne_ChunkCode", "Open", "Index", "Register");
        Verify(typeof(InventoryGui), "UpdateContainer", "Display.ChestHoverText+ChestTitle", "AllInOne_ChestTitle", "Title");
        Verify(typeof(Pickable), "RPC_Pick", "Planting.HarvestDelivery", "AllInOne_PickEffect", "EffectActor");
        Verify(typeof(Player), "UpdatePlacementGhost", "Patch_Player_UpdatePlacementGhost_Tilt", "AllInOne_TiltRotation", "Euler");
        Verify(typeof(Player), "UpdatePlacementGhost", "ExtraSnapsMadeEasy.Patches.DisableVanillaManualSnapPatches",
            "AllInOne_ResetBeforeSnap", "ResetManualSnapPointToAuto");
        Verify(typeof(Player), "UpdateWearNTearHover", "StationFloorHighlight", "AllInOne_FloorHover", "HighlightFloor");
        Verify(typeof(InventoryGrid), "UpdateGui", "InventoryFeatures.EquipmentPanel+InventoryGrid_UpdateGui_UpdateSlotsOnDirty", "Transpiler", "SizeGrid");
        Verify(typeof(Player), "AutoPickup", "Storage.TrashModule+TrashItemPlayerPatches", "AutoPickupTranspiler", "ShouldAutoPickup");
        Verify(typeof(Player), "AutoPickup", "InventoryFeatures.InventoryInteraction+Player_AutoPickup_PreventAutoPickupInExtraSlots", "Transpiler", "CanAdd", "Weight");
        Verify(typeof(Humanoid), "Pickup", "InventoryFeatures.InventoryInteraction+Humanoid_Pickup", "AllInOne_Pickup", "AddItem");
        Verify(typeof(Fireplace), "UpdateState", "Stations.TorchFlameSync", "AllInOne_TorchDisplay", "ShowFlame");
        Verify(typeof(WearNTear), "UpdateSupport", "CommunityPatch.SupportPairs", "Transpiler", "Evaluate");
        Verify(typeof(ItemDrop), "AutoStackItems", "Logistics.LogisticsLocks", "AllInOne_StackCandidates", "StackCandidate");
        Verify(typeof(MonsterAI), "FindClosestConsumableItem", "Domestication.TameManager", "AllInOne_GroundFood", "FoodCandidate");
        Verify(typeof(WearNTear), "Start", "CommunityPatch.SupportGroups", "Attach", "Add");
        Verify(typeof(WearNTear), "OnDestroy", "CommunityPatch.SupportGroups", "Detach", "Remove");
        Verify(typeof(Fermenter), "DelayedTap", "Stations.FermenterPatch", "DelayedTapTranspiler", "DepositToContainers");
        Verify(typeof(SpawnSystem), "Spawn", "CommunityPatch.SpawnTimings", "Creation", "Create");
        Verify(typeof(SpawnSystem), "UpdateSpawnList", "CommunityPatch.SpawnTimings", "Logging", "LogStart", "LogEnd");
        Verify(typeof(SpawnSystem), "UpdateSpawnList", "CommunityPatch.SpawnQueries", "Rewrite", "Find", "Count", "IntervalKey");
        Verify(typeof(BaseAI), "CanSenseTarget", "CommunityPatch.AiPerception", "AllInOne_SenseTranspiler", "Skip");
        Verify(typeof(Pathfinding), "GetPath", "CommunityPatch.PathTiles", "Transpiler", "Touch");
        Verify(typeof(ZNetScene), "CreateDestroyObjects", "CommunityPatch.SceneQueries", "Transpiler", "Find");
        Verify(typeof(ZNetScene), "Update", "CommunityPatch.SceneCreation", "AllInOne_SceneInterval", "Interval");
        Verify(typeof(ZNetScene), "CreateObject", "CommunityPatch.WorldFrameTimings", "AllInOne_ObjectCalls", "Lookup", "Clone");
        var awake = plugin.GetType("AllInOne.CommunityPatch.SceneAwakeTimings", true)
            .GetMethod("AllInOne_Components", declared | BindingFlags.Static);
        var callbacks = ((IEnumerable<MethodBase>)awake.Invoke(null, null)).ToArray();
        if (!awake.IsDefined(typeof(HarmonyTargetMethods)) || callbacks.Length != 5 ||
            callbacks.Any(m => m.IsStatic || m.GetParameters().Length != 0 || m.Name != "Awake"))
            throw new Exception("Expected five instance Awake targets for creation timing.");
        Verify(typeof(ZNetScene), "CreateObjectsSorted", "CommunityPatch.SceneCreation", "AllInOne_Near", "Limit", "Divisor", "NearCreated", "DelayNear");
        Verify(typeof(ZNetScene), "CreateDistantObjects", "CommunityPatch.SceneCreation", "AllInOne_Distant", "LimitDistant", "LimitDistant", "DelayDistant");
        Verify(typeof(ZoneSystem), "SpawnLocation", "CommunityPatch.WorldFrameTimings", "AllInOne_Items",
            "Instantiate", "BeginClone", "EndClone", "ActivateProxy");
        Verify(typeof(ZoneSystem), "PlaceVegetation", "CommunityPatch.VegetationSamples", "Transpiler", "Maximum", "Average", "Blocked");
        Verify(typeof(HeightmapBuilder), "Build", "CommunityPatch.TerrainJobs", "Transpiler", "Fill");
        Verify(typeof(Heightmap), "RebuildCollisionMesh", "CommunityPatch.TerrainMeshJobs", "AllInOne_Collision", "Assign", "AllInOne_TryIndices");
        var meshJobs = plugin.GetType("AllInOne.CommunityPatch.TerrainMeshJobs", true);
        if (meshJobs.GetMethod("Prepare", declared | BindingFlags.Static | BindingFlags.Instance) != null)
            throw new Exception("HarmonyX would call Prepare before installing either mesh transpiler.");
        Verify(typeof(Heightmap), "RebuildRenderMesh", "CommunityPatch.TerrainMeshJobs", "AllInOne_Render", "AllInOne_TryFillVertices");
        System.Console.WriteLine($"Compatibility: {count} compiled transpilers checked against {game.Mvid}.");
    }
}
