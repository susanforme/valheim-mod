// The production scheduler sees a deterministic clock. Every queued Destroy
// advances that clock by the configured cost, independently of the real CPU.
namespace AllInOne
{
    static class Stopwatch
    {
        internal const long Frequency = 1_000_000;
        internal static long Now = 1, Cost = 1000;
        internal static int Reads;
        internal static long GetTimestamp() { Reads++; return Now; }
    }
    static class PerformanceMetrics { internal static bool Enabled; }
    static class FrameTrace
    {
        internal static (int, int) Last;
        internal static void SceneRemovals(int queued, int pending) => Last = (queued, pending);
        internal static void Budget(double allowance, long ticks) => throw new Exception();
    }
    static class Settings { internal static bool Dedicated, Ready = true; }
}

namespace AllInOne.CommunityPatch
{
    static class Performance { internal static readonly Rules.BudgetBool Preserve = new(); }
    static class Rules
    {
        internal sealed class BudgetBool { internal bool Value = true; }
        internal static int Removal, UnloadLimit;
        internal static int Sweep = 100;
        internal static class Orphans { internal static bool Active() => true; }
    }
    static class WorldBudget { internal static bool Scan = true; internal static bool Sweep() => Scan; }
    static class SceneCreation { internal static void Reset() { } }
    static class SectorChanges { internal static int Version; internal static void Changed() => Version++; }
}

namespace HarmonyLib
{
    sealed class HarmonyPatch(Type target, string method) : Attribute
    {
        public override string ToString() => target.Name + method;
    }
    sealed class HarmonyPrefix : Attribute { }
    sealed class HarmonyPriority(int order) : Attribute
    {
        public override string ToString() => order.ToString();
    }
    static class Priority { internal const int Last = 0; }
}

namespace UnityEngine
{
    static class Time { internal static int frameCount; }
    static class Object
    {
        internal static void Destroy(ZNetView view)
        {
            if (view.Destroyed) throw new Exception("double destruction");
            view.Destroyed = true;
            AllInOne.Stopwatch.Now += AllInOne.Stopwatch.Cost;
        }
    }
}

class ZNet
{
    internal static readonly ZNet instance = new();
    internal int Reads;
    internal bool Server = true;
    internal bool IsServer() { ++Reads; return Server; }
    public static implicit operator bool(ZNet net) => net != null;
}
class ZNetScene
{
    internal static readonly ZNetScene instance = new();
    internal int Reads, Known = 1;
    internal bool GetPrefab(int key) { ++Reads; return key == Known; }
    internal readonly Dictionary<ZDO, ZNetView> m_instances = new();
}
class Player
{
    internal static Player m_localPlayer;
    internal bool Teleporting;
    internal bool IsTeleporting() => Teleporting;
    public static implicit operator bool(Player player) => player != null;
}
class ZNetView(ZDO obj)
{
    internal ZDO Link = obj;
    internal bool Destroyed;
    public static implicit operator bool(ZNetView view) => view != null && !view.Destroyed;
    internal ZDO GetZDO() => Link;
    internal ZNetView gameObject => this;
    internal void ResetZDO() { Link.Created = false; Link = null; }
}
readonly record struct ZDOID(int Id);
class ZDO(int id)
{
    internal int Prefab = 1;
    internal int GetPrefab() => Prefab;
    internal ZDOID m_uid = new(id);
    internal bool Persistent = true, Owned, Created = true;
    internal bool IsValid() => true;
    internal bool IsOwner() => Owned;
    internal byte m_tempRemoveEarmark;
    internal byte TempRemoveEarmark => m_tempRemoveEarmark;
}
class ZDOMan
{
    internal static readonly ZDOMan instance = new();
    internal readonly List<ZDO> Destroyed = new();
    internal void DestroyZDO(ZDO data) => Destroyed.Add(data);
}
