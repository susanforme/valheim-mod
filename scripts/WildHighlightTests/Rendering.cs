// Record the actual draw requests without a graphics device or a loaded Valheim world.
using UnityEngine;
using UnityEngine.Rendering;

namespace AllInOne.InventoryFeatures
{
    static class EpicLootCompat
    {
        public static bool isEnabled, SocketsOpen;
        public static readonly System.Reflection.Assembly assembly = typeof(EpicLoot.API).Assembly;
    }
}
namespace EpicLoot.LootBeams { class LootBeam : UnityEngine.Object {} }
namespace EpicLoot
{
    static class API
    {
        public static bool TryGetRarity(ItemDrop.ItemData item, ref int rarity) => (rarity = item.Rarity) >= 0;
        public static string GetRarityColorByIndex(int rarity) => rarity == 2 ? "#CC66E6" : null;
    }
}
static class Utils { public static Camera GetMainCamera() => Camera.Main; }
static class AllInOnePlugin { public static class Log { public static void LogWarning(string text) => throw new Exception(text); } }
namespace UnityEngine.Rendering
{
    enum ShadowCastingMode { Off }
    enum LightProbeUsage { Off }
    enum ReflectionProbeUsage { Off }
    enum CullMode { Front = 1 }
    enum CompareFunction { LessEqual = 4 }
    enum BlendMode { SrcAlpha = 5, OneMinusSrcAlpha = 10 }
}
namespace UnityEngine
{
    enum HideFlags { HideAndDontSave }
    enum MeshTopology { Triangles }
    class GameObject : Object
    {
        public bool activeInHierarchy => true;
        public int layer => 0;
        public Component transform => child ??= new Component();
        Component child;
    }
    record struct Color(float R, float G, float B, float a = 1);
    static class ColorUtility
    {
        public static bool TryParseHtmlString(string html, out Color color)
        {
            color = new(.8f, .4f, .9f);
            return html == "#CC66E6";
        }
    }
    readonly record struct Vector3(float x, float y = 0, float z = 0)
    {
        public float X => x;
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new(a.x*b.x,a.y*b.y,a.z*b.z);
        public float sqrMagnitude => x*x+y*y+z*z;
    }
    struct Matrix4x4
    {
        public float m03, m13, m23, m11;
        public Vector3 lossyScale => new(1,1,1);
        public static Matrix4x4 Scale(Vector3 s) => new() { m11 = s.y };
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => b;
        public Vector3 MultiplyPoint3x4(Vector3 point) => point;
    }
    struct Bounds { public Vector3 extents => new(.25f,.25f,.25f); public Vector3 center => new(0,0,-10); }
    static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Sin(float x) => MathF.Sin(x);
        public static float Abs(float x) => MathF.Abs(x);
        public static float Max(float a,float b) => MathF.Max(a,b);
        public static float Min(float a,float b) => MathF.Min(a,b);
        public static int Min(int a,int b) => Math.Min(a,b);
    }
    struct Plane {}
    static class GeometryUtility
    {
        public static bool TestPlanesAABB(Plane[] planes, Bounds b) => true;
        public static void CalculateFrustumPlanes(Camera camera, Plane[] planes) {}
    }
    class Camera : Object
    {
        public static readonly Camera Main = new();
        public int pixelHeight => 1080;
        public float nearClipPlane => .1f;
        public bool orthographic => false;
        public Matrix4x4 worldToCameraMatrix => default;
        public Matrix4x4 projectionMatrix => new() { m11 = 1.6f };
    }
    class Shader : Object { public bool isSupported => true; public static Shader Find(string name) => new(); }
    class Material(Shader shader) : Object
    {
        public HideFlags hideFlags;
        public int renderQueue;
        public Dictionary<string, int> Values = new();
        public void SetInt(string key,int value) { if (shader) Values[key] = value; }
    }
    class MaterialPropertyBlock
    {
        public Color Color;
        public void SetColor(int key, Color color) => Color = color;
    }
    class Mesh : Object
    {
        public HideFlags hideFlags;
        public int subMeshCount => 1;
        public uint Indices = 12;
        public uint GetIndexCount(int i) => Indices;
        public MeshTopology GetTopology(int i) => MeshTopology.Triangles;
        public Bounds bounds => default;
    }
    class MeshFilter { public readonly Mesh sharedMesh = new(); }
    class Renderer : Object
    {
        public readonly GameObject gameObject = new();
        public bool enabled => true;
        public bool isVisible = true;
        public bool forceRenderingOff => false;
        public bool isPartOfStaticBatch => false;
        public Matrix4x4 localToWorldMatrix => default;
        public Bounds bounds => default;
        public readonly MeshFilter Filter = new();
        public readonly Material Shared = new(new Shader());
        public bool TryGetComponent<T>(out T result) where T : class => (result = Filter as T) != null;
        public void GetSharedMaterials(List<Material> list) { list.Clear(); list.Add(Shared); }
    }
    class MeshRenderer : Renderer {}
    class SkinnedMeshRenderer : Renderer { public Mesh sharedMesh => Filter.sharedMesh; public void BakeMesh(Mesh mesh) {} }
    struct RenderParams(Material material)
    {
        public Material Material = material;
        public Camera camera;
        public MaterialPropertyBlock matProps;
        public ShadowCastingMode shadowCastingMode;
        public bool receiveShadows;
        public LightProbeUsage lightProbeUsage;
        public ReflectionProbeUsage reflectionProbeUsage;
        public int layer;
        public Bounds worldBounds;
    }
    static class Graphics
    {
        public static readonly List<(Mesh Mesh, Material Material, Color Color, float Width)> Calls = new();
        public static void RenderMesh(RenderParams p, Mesh mesh, int submesh, Matrix4x4 transform)
        {
            if (p.camera != Camera.Main || p.receiveShadows || p.Material.Values["_ZTest"] != 4 ||
                p.Material.Values["_Cull"] != 1 || p.Material.Values["_ZWrite"] != 0)
                throw new Exception("Expected a depth-tested backface pass without depth writes");
            Calls.Add((mesh, p.Material, p.matProps.Color, transform.m11));
        }
    }
}
