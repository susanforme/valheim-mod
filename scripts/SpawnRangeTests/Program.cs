using AllInOne.CommunityPatch;
using UnityEngine;

SpawnQueries.Test();

namespace AllInOne.CommunityPatch
{
    internal static partial class SpawnQueries
    {
        static partial void CheckRange();
        private static bool Active;

        internal static void Test()
        {
            var prefab = new GameObject("Wolf", default);
            var near = new GameObject("Wolf(Clone)", new(3, 90, 4));
            var far = new GameObject("Wolf(Clone)", new(6, 0, 4));
            var other = new GameObject("Boar", new(0, 0, 0));
            bool Run(float radius)
            {
                bool found = false;
                if (FilterRange(prefab, default, radius, ref found)) throw new Exception("Unexpected fallback");
                if (Tagged.Count != 0 || scanning) throw new Exception("Retained range candidates");
                return found;
            }

            bool result = true;
            rangeCompatible = true;
            if (!FilterRange(prefab, default, 6, ref result) || !result) throw new Exception("Disabled override");
            Active = true;
            rangeCompatible = false;
            if (!FilterRange(prefab, default, 6, ref result) || !result) throw new Exception("Hook bypass");
            rangeCompatible = true;
            GameObject.Spawned.AddRange([far, other, near]);
            if (Run(5) || !Run(5.01f) || Run(float.NaN) || far.NameReads != 0)
                throw new Exception("Distance, prefix or allocation regression");
            GameObject.Spawned.Remove(near);
            if (Run(6) || GameObject.Queries != 4) throw new Exception("Stale tagged scan");
            prefab.AI = new BaseAI(prefab);
            BaseAI.BaseAIInstances.AddRange([new(far), new(other)]);
            if (Run(6)) throw new Exception("Unrelated AI counted");
            BaseAI.BaseAIInstances.Add(new(near));
            if (!Run(6) || GameObject.Queries != 4 || far.NameReads != 0)
                throw new Exception("Synchronous AI additions, tags or distant name reads");

            prefab.AI = null;
            GameObject.Spawned.Add(null);
            try { Run(6); throw new Exception("Missing fixture exception"); }
            catch (NullReferenceException) { }
            if (scanning || Tagged.Count != 0) throw new Exception("Range failure leaked scratch state");
            Console.WriteLine("Spawn AI/tagged range, strict XZ boundary, live lists, fallback and exception cleanup passed.");
        }
    }

    class SpawnSystem;
    static class QueryHooks
    {
        public static System.Reflection.MethodInfo Unique(Type type, string name) => null;
        public static bool Exclusive(System.Reflection.MethodInfo method) => false;
    }
    static class Utils
    {
        public static float DistanceXZ(Vector3 a, Vector3 b) =>
            MathF.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Z - b.Z) * (a.Z - b.Z));
        public static bool CustomStartsWith(this string name, string prefix) =>
            name.StartsWith(prefix, StringComparison.Ordinal);
    }
}

namespace UnityEngine
{
    record struct Vector3(float X, float Y, float Z);
    class BaseAI(GameObject go)
    {
        public static readonly List<BaseAI> BaseAIInstances = new();
        public GameObject gameObject => go;
        public GameObject transform => go;
    }
    class GameObject(string value, Vector3 location)
    {
        public static readonly List<GameObject> Spawned = new();
        public static int Queries;
        public int NameReads;
        public string name { get { NameReads++; return value; } }
        public BaseAI AI;
        public GameObject transform => this;
        public Vector3 position => location;
        public T GetComponent<T>() where T : class => AI as T;
        public static void FindGameObjectsWithTag(string tag, List<GameObject> output)
        {
            if (tag != "spawned" || output.Count != 0) throw new Exception("Invalid tag or uncleared buffer");
            Queries++;
            output.AddRange(Spawned);
        }
    }
}
namespace HarmonyLib
{
    class HarmonyPrefix : Attribute;
    class HarmonyPriority : Attribute { public HarmonyPriority(int n) { } }
    class HarmonyPatch : Attribute { public HarmonyPatch(Type t, string name) { } }
    static class Priority { public const int Last = 0; }
}
