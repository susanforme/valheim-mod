global using Transform = UnityEngine.Object;
using UnityEngine;

// Only substitute engine state and the results of the scene's physics queries.
#pragma warning disable CS0649
namespace UnityEngine
{
    class MonoBehaviour : Object {}
    struct Matrix
    {
        public static Matrix operator *(Matrix a, Matrix b) => default;
        public Vector3 MultiplyPoint3x4(Vector3 p) => p;
    }
    struct Bounds(Vector3 origin, Vector3 size)
    {
        public Vector3 min = origin - size * .5f, max = origin + size * .5f;
        public Vector3 center => (min + max) * .5f;
        public Vector3 extents => (max - min) * .5f;
        public void Encapsulate(Vector3 point)
        {
            min = new(Math.Min(min.x,point.x),Math.Min(min.y,point.y),Math.Min(min.z,point.z));
            max = new(Math.Max(max.x,point.x),Math.Max(max.y,point.y),Math.Max(max.z,point.z));
        }
    }
    record struct Quaternion(int Turns)
    {
        public static Quaternion identity => default;
        public static float Dot(Quaternion a, Quaternion b) => 1;
        public Vector3 eulerAngles => new(0,Turns*90,0);
        public static Quaternion Inverse(Quaternion q) => new(-q.Turns);
        public static Quaternion operator *(Quaternion a, Quaternion b) => new(a.Turns + b.Turns);
        public static Vector3 operator *(Quaternion q, Vector3 v) => (q.Turns & 3) switch
        {
            1 => new(v.z,v.y,-v.x), 2 => new(-v.x,v.y,-v.z),
            3 => new(-v.z,v.y,v.x), _ => v
        };
    }
    class Collider : Object
    {
        public bool enabled=true, isTrigger, attachedRigidbody;
        public GameObject gameObject => part ??= new();
        private GameObject part;
        public bool Terrain;
        public T GetComponent<T>() where T:class => Terrain || Physics.Floor == null ? new Heightmap() as T : null;
        public Bounds bounds;
        public T GetComponentInParent<T>() where T:class
        {
            Physics.SurfaceReads++;
            return Terrain ? null : Physics.Floor as T ?? Physics.Floor?.m_piece as T;
        }
    }
    class MeshCollider : Collider { public MeshCollider sharedMesh; }
    class SphereCollider : Collider { public Vector3 center; public float radius; }
    class CapsuleCollider : Collider { public Vector3 center; public float radius, height; public int direction; }
    record struct RaycastHit(Collider collider, float distance, Vector3 normal, bool rigidbody);
    static partial class Physics
    {
        private static readonly BoxCollider tile = new(), terrain = new() { Terrain = true };
        public static Collider Tile => tile;
        public static int SurfaceReads, Rays, Overlaps;
        public static float FloorY, Ridge;
        public static bool Seam, Upward;
        public static Func<Vector3,bool> Hole;
        public static float Depth = .05f;
        public static Vector3 LastBox;
        public static Collider Neighbor;
        public static int RaycastNonAlloc(Vector3 pos, Vector3 down, RaycastHit[] hits, float range, int mask, QueryTriggerInteraction mode)
        {
            Samples.Add(pos);
            Rays++;
            int count = 0;
            float distance = pos.y - FloorY;
            if (distance >= 0 && distance <= range && Hole?.Invoke(pos) != true && Missing >= 0 && Samples.Count != Missing &&
                (Seam || Missing == 0 || Samples.Count != Missing + 1))
                hits[count++] = new(tile, distance, new(0,Slope,0), Moving);
            if (Ridge > 0 && distance >= Ridge && distance - Ridge <= range)
                hits[count++] = new(terrain, distance - Ridge, new(0,.6f,0), false);
            return count;
        }
        public static int OverlapBoxNonAlloc(Vector3 center, Vector3 extents, Collider[] result, Quaternion rot, int mask, QueryTriggerInteraction mode)
        {
            Overlaps++;
            LastBox = center;
            result[0] = Neighbor ?? new BoxCollider();
            return Clipped ? 1 : 0;
        }
        public static bool ComputePenetration(Collider a,Vector3 x,Quaternion r,Collider b,Vector3 y,Quaternion s,out Vector3 dir,out float depth)
        { dir=Upward ? Vector3.up : default; depth=Depth; return b != tile || x.y < FloorY; }
    }
}
interface Interactable {}
class Ship : MonoBehaviour {}
class Vagon : MonoBehaviour {}
class Smelter : MonoBehaviour {}
class CraftingStation : MonoBehaviour {}
class CookingStation : MonoBehaviour {}
class StationExtension : MonoBehaviour {}
class Fermenter : MonoBehaviour {}
class Beehive : MonoBehaviour {}
class SapCollector : MonoBehaviour {}
class Incinerator : MonoBehaviour {}
class Windmill : MonoBehaviour {}
class WispSpawner : MonoBehaviour {}
class Fireplace : MonoBehaviour {}
namespace EpicLoot_UnityLib { class EnchantingTable : MonoBehaviour {} }
namespace BalrondShipyard { class ShipyardStation : MonoBehaviour {} }
namespace PlanBuild.Plans
{
    class PlanPiece : MonoBehaviour {}
    class PlanDB
    {
        internal static PlanDB Instance = new();
        internal Dictionary<string,Piece> Plans = new();
        internal bool FindOriginalByPrefabName(string name, out Piece p) => Plans.TryGetValue(name,out p);
    }
}
namespace ServerSync { static class ConfigSync { public static bool ProcessingServerUpdate; } }
static class Utils { public static string GetPrefabName(GameObject o) => o.name; }
namespace AllInOne
{
    static class Settings { public static bool Dedicated; public static bool Ready = true; }
    static class FeaturePolicy { public static HashSet<string> ReadSet(string raw) => new(raw.Split(',')); }
    static class AllInOnePlugin
    {
        public static class Log { public static void LogDebug(string text) => throw new Exception(text); }
        public class Entry<T>(T value) { public T Value = value; }
        public static Entry<bool> ProductionGroundOnly = new(false);
        public static Entry<string> ProductionGroundPrefabs = new("");
    }
    static class WorksAutomation { public static Func<Piece,Vector2> Footprint; }
}

class Heightmap : MonoBehaviour {}
class Container : MonoBehaviour
{
    public ZNetView m_nview = new();
    public GameObject m_open;
    public bool Busy;
    public bool IsInUse() => Busy;
}
namespace AllInOne.Furniture
{
    static class MoveModule
    {
        internal static GameObject MovingInstance;
        internal static bool Active => StationGround.Ready;
        internal const float Grip = 5, Carry = 35;
        internal static bool Allowed(GameObject obj,ZDO record,long user,int tool) => obj && user == 42 && tool == 42;
        internal static void Reply(int token,ZDOID id,bool accepted,bool placed) => Accepted = accepted;
        internal static bool Accepted;
        internal static GameObject Preview => MovingInstance;
        internal static string PreviewName;
    }
}
