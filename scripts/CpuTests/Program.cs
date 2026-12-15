using System.Runtime.Loader;
using Mono.Cecil;
using Mono.Cecil.Cil;

// Only the test process sees this in-memory replacement. Unity's native
// PerlinNoise cannot be called from dotnet run. Feed both paths the same field.
using var resolver = new DefaultAssemblyResolver();
resolver.AddSearchDirectory(AppContext.BaseDirectory);
resolver.AddSearchDirectory(Path.GetDirectoryName(typeof(object).Assembly.Location));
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

public static class Noise
{
    public static float Sample(float x, float y) => (float)(0.5 + 0.34 * Math.Sin(x + y * 1.7));
}

sealed class FixtureContext : AssemblyLoadContext
{
    protected override System.Reflection.Assembly Load(System.Reflection.AssemblyName name)
    {
        var path = Path.Combine(AppContext.BaseDirectory, name.Name + ".dll");
        return File.Exists(path) ? LoadFromAssemblyPath(path) : null;
    }
}
