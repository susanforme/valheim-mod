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
    static class Quaternion { public const int identity = 0; }
    class Collider : Object
    {
        public bool enabled=true, isTrigger, attachedRigidbody;
        public GameObject gameObject => new();
        public Bounds bounds;
        public T GetComponentInParent<T>() where T:class => Physics.Floor as T ?? Physics.Floor?.m_piece as T;
    }
    class MeshCollider : Collider { public MeshCollider sharedMesh; }
    class SphereCollider : Collider { public Vector3 center; public float radius; }
    class CapsuleCollider : Collider { public Vector3 center; public float radius, height; public int direction; }
    record struct RaycastHit(Collider collider, float distance, Vector3 normal, bool rigidbody);
    static partial class Physics
    {
        public static bool Seam, Upward;
        public static int RaycastNonAlloc(Vector3 pos, Vector3 down, RaycastHit[] hits, float range, int mask, QueryTriggerInteraction mode)
        {
            Samples.Add(pos);
            hits[0] = new(new BoxCollider(), pos.y, new(0,Slope,0), Moving);
            return Missing < 0 || Samples.Count == Missing || !Seam && Samples.Count == Missing + 1 && Missing > 0 || pos.y > range ? 0 : 1;
        }
        public static int OverlapBoxNonAlloc(Vector3 center, Vector3 extents, Collider[] result, int rot, int mask, QueryTriggerInteraction mode)
        {
            result[0] = new BoxCollider();
            return Clipped ? 1 : 0;
        }
        public static bool ComputePenetration(Collider a,Vector3 x,int r,Collider b,Vector3 y,int s,out Vector3 dir,out float depth)
        { dir=Upward ? Vector3.up : default; depth=.05f; return true; }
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
namespace PlanBuild.Plans { class PlanPiece : MonoBehaviour {} }
namespace ServerSync { static class ConfigSync { public static bool ProcessingServerUpdate; } }
static class Utils { public static string GetPrefabName(GameObject o) => o.name; }
namespace AllInOne
{
    static class Settings { public static bool Ready = true; }
    static class FeaturePolicy { public static HashSet<string> ReadSet(string raw) => new(raw.Split(',')); }
    static class AllInOnePlugin
    {
        public class Entry<T>(T value) { public T Value = value; }
        public static Entry<bool> ProductionGroundOnly = new(false);
        public static Entry<string> ProductionGroundPrefabs = new("");
    }
    static class WorksAutomation { public static Func<Piece,Vector2> Footprint; }
}
