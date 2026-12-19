using System.Reflection;
using UnityEngine;
using ValheimWorks;

static class PlacementChecks
{
    public static void Run()
    {
        const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
        var preview = typeof(DevicePlacement).GetMethod("ValheimWorks_CheckFooting", flags);
        var verify = typeof(DevicePlacement).GetMethod("ValheimWorks_RecheckSupport", flags);
        var ghost = new GameObject();
        var wear = ghost.Wear;
        void Place(bool valid, Player.PlacementStatus initial = Player.PlacementStatus.Valid)
        {
            Physics.Samples.Clear();
            ghost.Piece.Red = false;
            object[] args = [ghost, initial];
            preview.Invoke(null, args);
            var expected = valid || initial != Player.PlacementStatus.Valid ? initial : Player.PlacementStatus.Invalid;
            if ((Player.PlacementStatus)args[1] != expected || ghost.Piece.Red != (expected == Player.PlacementStatus.Invalid)
                || valid && Physics.Samples.Count != 9) throw new Exception("Incorrect placement result.");
        }
        void CheckWear(float time, bool native, bool expected, WearNTear target = null)
        {
            Time.time = time;
            object[] args = [target ?? wear, native];
            verify.Invoke(null, args);
            if ((bool)args[1] != expected) throw new Exception($"Support mismatch at {time}.");
        }

        var floor = new WearNTear();
        foreach (var (layout,w,d) in new[]
        {
            (DeviceFootprint.Foundry,3,2), (DeviceFootprint.For(WorkKind.Kettle),3,2),
            (DeviceFootprint.For(WorkKind.Kneader),3,2), (DeviceFootprint.For(WorkKind.Prep),2,1),
            (DeviceFootprint.For(WorkKind.Fish),2,2)
        })
        {
            var feet = layout.Feet;
            var snaps = layout.Perimeter().ToArray();
            if (layout.Size(.24f) != new Vector3(w,.24f,d) || feet != new Vector2(w*.5f-.12f,d*.5f-.12f)
                || snaps.Distinct().Count() != 2*(w+d) || snaps.Length != 2*(w+d))
                throw new Exception("Inconsistent base dimensions.");
            for (int i=0; i<snaps.Length; i++)
            {
                var point = snaps[i];
                if (point.y != 0 || Math.Abs(point.x)>w*.5f || Math.Abs(point.z)>d*.5f ||
                    Math.Abs(point.x)!=w*.5f && Math.Abs(point.z)!=d*.5f ||
                    Vector3.Distance(point,snaps[(i+1)%snaps.Length])!=1)
                    throw new Exception("Snap outside the one-metre perimeter.");
            }
            wear.Device.Feet = feet;
            Physics.Floor = null; // terrain
            Place(true);
            Physics.Floor = floor;
            Place(true);
            if (!Physics.Samples.Contains(new(feet.x,.22f,feet.y))) throw new Exception("Wrong footprint.");
            for (int i = 1; i <= 9; i++) { Physics.Missing = i; Place(false); }
            Physics.Missing = 0;
        }
        Place(false, Player.PlacementStatus.PrivateZone);
        Plugin.Ready = false; Place(false); Plugin.Ready = true;
        Physics.Clipped = true; Place(false); Physics.Clipped = false;
        Physics.Slope = .7f; Place(false); Physics.Slope = 1;
        Physics.Moving = true; Place(false); Physics.Moving = false;
        Physics.Floor = wear; Place(false); Physics.Floor = floor;
        floor.m_supports = false; Place(false); floor.m_supports = true;
        floor.m_nview.Data.SetOwner(0); Place(false); floor.m_nview.Data.SetOwner(1);
        floor.m_nview.Data.Support = 10; Place(false); floor.m_nview.Data.Support = null;
        floor.Strength = 10; Place(false);
        floor.Strength = 12; floor.position = new(0,-1,0); Place(true); // vertical loss saves it
        floor.Strength = 100;

        CheckWear(0, false, false, floor); // no changes to vanilla
        CheckWear(0, false, true);
        CheckWear(0, false, true); // two calls per vanilla update
        CheckWear(4, false, true); // solid floor independently confirmed
        Physics.Missing = 1;
        Physics.Samples.Clear();
        CheckWear(5, false, true);
        CheckWear(6, true, true); // native recovery resets the timer
        CheckWear(10, false, true);
        wear.m_nview.Data.SetOwner(2);
        CheckWear(14, false, false);
        wear.m_nview.Data.SetOwner(1);
        CheckWear(15, false, true);
        wear.m_nview.Data.SetOwner(2);
        wear.m_nview.Data.SetOwner(1);
        CheckWear(19, false, true); // new owner revision
        CheckWear(21, false, true);
        CheckWear(22, false, false); // genuinely removed support
        if (floor.Cleared != 0 || wear.Cleared == 0) throw new Exception("Support cache scope.");
        Console.WriteLine("Placement, terrain, wooden floors, load limits, transient support, ownership and removal passed.");
    }
}

class Piece : MonoBehaviour
{
    public string m_name = "Station";
    public object m_icon = new();
    [Flags] public enum UsageTagFlags { Floor=1, Wall=2, Roof=4, Stairs=8, Doors=16, Lighting=32, Crafting=64 }
    public enum PieceCategory { Misc, Crafting, Furniture }
    public UsageTagFlags m_usage;
    public PieceCategory m_category;
    public bool m_groundOnly, m_notOnWood, m_groundPiece;
    public bool m_repairPiece=false, m_removePiece=false, m_waterPiece=false, m_inCeilingOnly=false, m_notOnFloor=false, m_isUpgrade=false, m_clipEverything=false, m_clipGround=false;
    public bool Placed = true;
    public bool IsPlacedByPlayer() => Placed;
    public GameObject gameObject;
    public MonoBehaviour[] Scripts = [];
    public bool TryGetComponent<T>(out T result) where T:class => (result=Scripts.OfType<T>().FirstOrDefault()) != null;
    public void GetComponentsInChildren(bool all,List<MonoBehaviour> list) { list.Clear(); list.AddRange(Scripts); }
    public Collider[] Body = [new BoxCollider { center = new(0,.5f,0) }];
    public T[] GetComponentsInChildren<T>(bool all) => Body.Cast<T>().ToArray();
    public bool Red;
    public void SetInvalidPlacementHeightlight(bool invalid) => Red = invalid;
}
class ZNetView : UnityEngine.Object
{
    public ZDO Data = new(7,1);
    public bool IsValid() => Data.IsValid();
    public bool IsOwner() => Data.IsOwner();
    public bool HasOwner() => Data.HasOwner();
    public ZDO GetZDO() => Data;
}
class WearNTear : UnityEngine.Object
{
    public WorkDevice Device;
    public Piece m_piece;
    public float m_createTime = -1;
    public bool m_noSupportWear = true, Stone;
    public ZNetView m_nview = new();
    public bool m_supports = true, m_forceCorrectCOMCalculation = false;
    public float Strength = 100;
    public int Cleared;
    public bool TryGetComponent<T>(out T result) where T:class => (result = Device as T) != null;
    public void ClearCachedSupport() => Cleared++;
    public float GetSupport() => Strength;
    public float GetMinSupport() => 10;
    public Vector3 GetCOM() => position;
    public static Vector3 FindSupportPoint(Vector3 center, WearNTear floor, BoxCollider box) => floor.position;
    public void GetMaterialProperties(out float max,out float min,out float horizontal,out float vertical)
    { max=Stone?1000:100; min=Stone?100:10; horizontal=Stone?1:.2f; vertical=.125f; }
}
namespace UnityEngine
{
    class GameObject : Object
    {
        public WearNTear Wear = new() { Device = new() };
        public Piece Piece = new();
        public Player Actor;
        public T[] GetComponentsInChildren<T>(bool all) => Piece.Scripts.OfType<T>().ToArray();
        public T GetComponentInChildren<T>(bool all) => Piece.Scripts.OfType<T>().FirstOrDefault();
        public void SetActive(bool active) => activeSelf = active;
        public int layer;
        public void GetComponentsInChildren(bool all, List<Collider> list)
        {
            list.Clear();
            list.AddRange(Piece.Body);
        }
        public string name = "Test";
        public bool activeSelf = true, activeInHierarchy = true;
        public GameObject() { Piece.gameObject = this; Wear.m_piece = Piece; }
        public T GetComponent<T>() where T:class => Wear as T ?? Piece as T;
        public bool TryGetComponent<T>(out T result) where T:class => (result = Piece as T ?? Actor as T ?? Wear as T) != null || Wear.TryGetComponent(out result);
    }
    class BoxCollider : Collider
    {
        public Vector3 center = default, size = Vector3.one;
    }
    record struct Vector2(float x,float y);
    static class LayerMask { public static int NameToLayer(string name) => 15; public static int GetMask(params string[] names) => 1; }
    enum QueryTriggerInteraction { Ignore }
    static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Abs(float n) => MathF.Abs(n);
        public static float Max(float a,float b) => MathF.Max(a,b);
        public static float Min(float a,float b) => MathF.Min(a,b);
        public static float Lerp(float a,float b,float t) => a+(b-a)*t;
        public static float Acos(float n) => MathF.Acos(n);
    }
    record struct Hit(BoxCollider collider,Vector3 normal,bool rigidbody);
    static partial class Physics
    {
        public static readonly HashSet<Vector3> Samples = new();
        public static int Missing;
        public static float Slope = 1;
        public static bool Clipped, Moving;
        public static WearNTear Floor;
        public static bool Raycast(Vector3 origin,Vector3 dir,out Hit hit,float length,int mask,QueryTriggerInteraction query)
        {
            Samples.Add(origin);
            hit = new(new(),new(0,Slope,0),Moving);
            return Samples.Count != Missing && dir == Vector3.down && length > origin.y && length - origin.y <= .15f;
        }
        public static bool CheckBox(Vector3 c,Vector3 e,Quaternion r,int mask,QueryTriggerInteraction query) => Clipped;
    }
}
