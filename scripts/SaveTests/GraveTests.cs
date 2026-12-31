global using ExtraSlots;
global using AllInOne.InventoryFeatures;
using System.Reflection;
using HarmonyLib;

static class GraveTests
{
    internal static void Run()
    {
        foreach (string name in new[] { "Open", "TakeAll", "Stack" })
        {
            var method = typeof(DeferredTombstone.GraveAccess).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
            if (method.GetCustomAttribute<HarmonyPriority>().Order <= Priority.First)
                throw new Exception("Grave checks must run before chest requests");
            foreach (bool cancelled in new[] { true, false })
            foreach (bool allowed in new[] { true, false })
            foreach (bool owner in new[] { true, false })
            foreach (bool payload in new[] { false, true })
            foreach (bool actualSender in new[] { false, true })
            foreach (bool connected in new[] { false, true })
            foreach (bool playerLoaded in new[] { false, true })
            {
                AllInOne.WorldAccess.Connected = connected;
                Player.Loaded = playerLoaded;
                var box = new Container { Allowed = allowed };
                box.m_nview.Owner = owner;
                box.Grave.Payload = payload;
                var args = Array.ConvertAll(method.GetParameters(), p => p.Name switch
                {
                    "__instance" => (object)box, "uid" => actualSender ? 42L : 67L, "playerID" => 9L, "__runOriginal" => !cancelled,
                    _ => throw new Exception(p.Name)
                });
                bool run = (bool)method.Invoke(null, args);
                bool denied = !cancelled && owner && (!actualSender || !allowed || !connected);
                if (run != (!cancelled && !denied) || box.m_nview.Replies != (denied ? 1 : 0)
                    || box.Grave.Writes != (!cancelled && owner && connected && allowed && actualSender && payload && name != "Stack" ? 1 : 0)
                    || (denied && box.m_nview.Response != "RPC_" + name + "Response"))
                    throw new Exception($"Grave {name} cancelled={cancelled} allowed={allowed} owner={owner} connected={connected} loaded={playerLoaded}");
            }
        }
        Console.WriteLine("Grave access ordering, denial and cancellation passed.");
    }
}

namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch() {} public HarmonyPatch(Type t, string name) {} }
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
    class HarmonyPriority(int value) : Attribute { public int Order => value; }
    static class Priority { public const int First = 800; }
}
namespace AllInOne
{
    static class Settings { public static bool Ready => true; }
    static class WorldAccess
    {
        public static bool Connected = true;
        public static bool HostCharacter(long sender, long id, out float position) { position = 0; return false; }
        public static bool Within(float x, float y, float radius) => Math.Abs(x-y) <= radius;
        public static bool CanChange(float position, long id) => true;
        public static bool PlayerFor(long sender, out long actor, out float origin)
        {
            actor = 9; origin = 0;
            return sender == 42 && Connected;
        }
    }
    static class WardAccess { public static bool Allows(float position, long id) => true; }
}
namespace AllInOne.InventoryFeatures
{
    static partial class DeferredTombstone
    {
        static bool HasPayload(TombStone grave) => grave.Payload;
        static int MaterializeAvailable(TombStone grave) => ++grave.Writes;
    }
}
namespace ExtraSlots
{
    class Component
    {
        public static implicit operator bool(Component obj) => obj != null;
        public Component transform => this;
        public float position => 0;
    }
    class TombStone : Component { public bool Payload; public int Writes; }
    class Container : Component
    {
        public TombStone Grave = new();
        public T GetComponentInParent<T>() where T:class => Grave as T;
        public ZNetView m_nview = new();
        public bool Allowed;
        public bool CheckAccess(long id) => Allowed;
        public bool IsInUse() => false;
        public bool m_checkGuardStone => true;
        public float m_hoverOffset => 0;
        public void RPC_RequestOpen() {}
        public void RPC_RequestStack() {}
        public void RPC_StackResponse() {}
        public void RPC_RequestTakeAll() {}
        public void RPC_OpenResponse() {}
        public void RPC_TakeAllResponse() {}
    }
    partial class Player : Component
    {
        public static bool Loaded;
        public static Player GetPlayer(long id) => Loaded && id == 9 ? new() : null;
        public bool IsDead() => false;
        public ZNetView m_nview = new();
        public float m_maxInteractDistance => 5;
    }
    class ZNetView : Component
    {
        public int Replies;
        public string Response;
        public bool Owner;
        public bool IsValid() => true;
        public bool IsOwner() => Owner;
        public long GetOwner() => 42;
        public ZNetView GetZDO() => this;
        public int m_uid => 1;
        public void InvokeRPC(long sender, string response, bool allow) { Replies++; Response = response; }
    }
    class ZNet : Component
    {
        public static ZNet instance = new();
        public bool IsServer() => true;
        public static long GetUID() => 7;
    }
    class ZDOMan { public static ZDOMan instance = new(); public void ForceSendZDO(long sender, int id) {} }
}
