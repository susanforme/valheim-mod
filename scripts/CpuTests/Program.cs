using System.Runtime.Loader;
using Mono.Cecil;
using Mono.Cecil.Cil;

using var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(AppContext.BaseDirectory);
resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));

// HarmonyX looks up Prepare and Cleanup by name at registration time, before
// any gameplay arguments exist. Directly invoking transpilers misses this step.
var source = Path.GetFullPath("../../../../../src", AppContext.BaseDirectory);
if (Directory.Exists(source))
foreach (var project in Directory.EnumerateDirectories(source))
{
    var release = Path.Combine(project, "bin", "Release");
    if (!Directory.Exists(release)) continue;
    foreach (var target in Directory.EnumerateDirectories(release))
    {
        var path = Path.Combine(target, Path.GetFileName(project) + ".dll");
        if (!File.Exists(path)) continue;
        using var assembly = ModuleDefinition.ReadModule(path);
        foreach (var type in assembly.GetTypes().Where(t => t.CustomAttributes.Any(a => a.AttributeType.FullName == "HarmonyLib.HarmonyPatch")))
        foreach (var method in type.Methods.Where(m => m.Name is "Prepare" or "Cleanup"))
        {
            if (method.Name == "Prepare" && method.ReturnType.FullName == "System.Boolean" &&
                method.Parameters.All(p => p.ParameterType.FullName == "System.Reflection.MethodBase")) continue;
            if (!method.CustomAttributes.Any(a => a.AttributeType.FullName == "HarmonyLib.Harmony" + method.Name))
                throw new Exception($"Unexpected HarmonyX registration method in {assembly.Name}: {method.FullName}");
        }
    }
}

// The private game binaries are optional and never replace the normal references.
var localGame = args is ["--game", var directory] ? Path.GetFullPath(directory) :
    Path.GetFullPath("../../../../../_game", AppContext.BaseDirectory);
var managed = Path.Combine(localGame, "valheim_Data", "Managed");
if (args is ["--game", _])
{
    if (!File.Exists(Path.Combine(managed, "assembly_valheim.dll")) || !File.Exists(Path.Combine(managed, "assembly_utils.dll")))
        throw new DirectoryNotFoundException("Missing Valheim assemblies in " + managed);
    System.Console.WriteLine("Installed Valheim assemblies: " + managed);
}
if (File.Exists(Path.Combine(managed, "assembly_valheim.dll"))) localGame = managed;
var localUtils = Path.Combine(localGame, "assembly_utils.dll");
var localValheim = Path.Combine(localGame, "assembly_valheim.dll");
if (File.Exists(localUtils) && File.Exists(localValheim))
{
    var runtime = new FixtureContext(localGame);
    // ZDO initializes its identity rotation via a native Unity call. In this
    // isolated context all rotations are identity. Leave game serializers intact.
    using var unity = ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "UnityEngine.CoreModule.dll"),
        new ReaderParameters { AssemblyResolver = resolver });
    var angles = unity.GetType("UnityEngine.Quaternion").Methods.Single(m => m.Name == "get_eulerAngles");
    angles.Body = new MethodBody(angles);
    var rotation = angles.Body.GetILProcessor();
    rotation.Emit(OpCodes.Call, unity.GetType("UnityEngine.Vector3").Methods.Single(m => m.Name == "get_zero"));
    rotation.Emit(OpCodes.Ret);
    // Utils initializes a directory even when Save only writes to a ZPackage.
    var pathGetter = unity.GetType("UnityEngine.Application").Methods.Single(m => m.Name == "get_persistentDataPath");
    pathGetter.Body = new MethodBody(pathGetter);
    var pathCode = pathGetter.Body.GetILProcessor();
    pathCode.Emit(OpCodes.Ldstr, Path.GetTempPath());
    pathCode.Emit(OpCodes.Ret);
    using var engine = new MemoryStream();
    unity.Write(engine);
    engine.Position = 0;
    runtime.LoadFromStream(engine);
    // SpawnLocation uses SoftReferenceUtility from the installed version.
    var assets = Path.Combine(localGame, "SoftReferenceableAssets.dll");
    if (File.Exists(assets)) runtime.LoadFromAssemblyPath(assets);
    runtime.LoadFromAssemblyPath(localUtils);
    runtime.LoadFromAssemblyPath(localValheim);
    var fixture = runtime.LoadFromAssemblyPath(typeof(Noise).Assembly.Location);
    fixture.GetType("GameZdoChecks").GetMethod("Run").Invoke(null, null);
    var plugin = Path.GetFullPath("../../../../../src/AllInOne/bin/Release/net48/AllInOne.dll", AppContext.BaseDirectory);
    if (localGame == managed && File.Exists(plugin))
        fixture.GetType("GameCompatibility").GetMethod("Run").Invoke(null, [managed, plugin]);
    else if (args is ["--game", _]) throw new FileNotFoundException("Release plugin required", plugin);
    else System.Console.WriteLine("Compatibility: full Managed directory and Release plugin required for patch checks.");
}
else System.Console.WriteLine("ZDO: skipping optional _game assembly comparison (both DLLs required).");

// Only the test process sees this in-memory replacement. Unity's native
// PerlinNoise cannot be called from dotnet run. Feed both paths the same field.
using var core = ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "UnityEngine.CoreModule.dll"),
    new ReaderParameters { AssemblyResolver = resolver });
var noise = core.GetType("UnityEngine.Mathf").Methods.Single(m => m.Name == "PerlinNoise");
noise.ImplAttributes = MethodImplAttributes.IL | MethodImplAttributes.Managed;
noise.Body = new MethodBody(noise);
var il = noise.Body.GetILProcessor();
il.Emit(OpCodes.Ldarg_0);
il.Emit(OpCodes.Ldarg_1);
il.Emit(OpCodes.Call, core.ImportReference(typeof(Noise).GetMethod(nameof(Noise.Sample))));
il.Emit(OpCodes.Ret);
// Let the original PokeArea run at a fixed simulation time without an engine.
var clock = core.GetType("UnityEngine.Time").Methods.Single(m => m.Name == "get_time");
clock.ImplAttributes = MethodImplAttributes.IL | MethodImplAttributes.Managed;
clock.Body = new MethodBody(clock);
var ticks = clock.Body.GetILProcessor();
ticks.Emit(OpCodes.Ldc_R4, 42f);
ticks.Emit(OpCodes.Ret);
using var bytes = new MemoryStream();
core.Write(bytes);
bytes.Position = 0;
var tests = new FixtureContext();
tests.LoadFromStream(bytes);
var checks = tests.LoadFromAssemblyPath(typeof(Noise).Assembly.Location).GetType("Checks");
checks.GetMethod("Run").Invoke(null, null);

// Reproduce an engine update that keeps all Set wrappers but renames the
// dictionary method. Only the game knows the new name, not the compiled mod.
using var utils = ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "assembly_utils.dll"),
    new ReaderParameters { AssemblyResolver = resolver });
using var game = ModuleDefinition.ReadModule(Path.Combine(AppContext.BaseDirectory, "assembly_valheim.dll"),
    new ReaderParameters { AssemblyResolver = resolver });
var setter = utils.GetType("BinarySearchDictionary`2").Methods.Single(m => m.Name == "SetValue");
var helper = game.GetType("ZDOHelper").Methods.Single(m => m.Name == "InitAndSet");
var call = helper.Body.Instructions.Select(op => op.Operand).OfType<MethodReference>().Single(m => m.Name == setter.Name);
call.Name = setter.Name = "ChangedSetter";
setter.Parameters.Add(new ParameterDefinition(utils.TypeSystem.Boolean));
call.Parameters.Add(new ParameterDefinition(game.TypeSystem.Boolean));
var invoke = helper.Body.Instructions.Single(op => op.Operand == call);
helper.Body.GetILProcessor().InsertBefore(invoke, Instruction.Create(OpCodes.Ldc_I4_1));
foreach (bool supported in new[] { true, false })
{
    if (!supported) helper.Body.GetILProcessor().InsertBefore(invoke, Instruction.Create(OpCodes.Nop));
    var changed = new FixtureContext();
    foreach (var module in new[] { utils, game })
    {
        using var stream = new MemoryStream();
        module.Write(stream);
        stream.Position = 0;
        changed.LoadFromStream(stream);
    }
    changed.LoadFromAssemblyPath(typeof(Noise).Assembly.Location).GetType("WorldChecks")
        .GetMethod("ChangedSetter").Invoke(null, [supported]);
}

public static class Noise
{
    public static float Sample(float x, float y) => (float)(0.5 + 0.34 * Math.Sin(x + y * 1.7));
}

sealed class FixtureContext(string managed = null) : AssemblyLoadContext
{
    protected override System.Reflection.Assembly Load(System.Reflection.AssemblyName name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
        if (managed != null && (name.Name.StartsWith("Unity") || name.Name is "gui_framework" or "assembly_guiutils") && !File.Exists(path)) path = Path.Combine(managed, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
