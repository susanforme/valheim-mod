// The real Poll methods run against lightweight offline stand-ins.
using System.Reflection;
using UnityEngine;

namespace UnityEngine
{
    class MonoBehaviour
    {
        public MonoBehaviour transform => this;
        public Vector3 position => default;
    }
    readonly record struct Vector3(float X)
    {
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.X - b.X);
        public float sqrMagnitude => X * X;
        public static Vector3 down => default;
    }
    static class Time { public static float time; }
    class Collider
    {
        public Collider bounds => this;
        public Vector3 center => default;
    }
}
namespace HarmonyLib
{
    class HarmonyPatch(Type target, string name) : Attribute
    {
        public override string ToString() => target.Name + name;
    }
    static class AccessTools
    {
        public delegate V FieldRef<T,V>(T instance);
        public static FieldRef<T,V> FieldRefAccess<T,V>(string name) => x => (V)typeof(T).GetField(name).GetValue(x);
        public static FieldInfo Field(Type t, string name) => t.GetField(name);
        public static Type Inner(Type t, string name) => t.GetNestedType(name);
    }
}
class Heightmap { public enum Biome { Meadows, All } }
class Switch { public bool Value = true; }
static class Settings { public static bool Ready = true; }
static class AllInOnePlugin
{
    public static class Log { public static void LogWarning(string message) => throw new Exception(message); }
    public static readonly Switch CropsAnyBiome = new(), TreeFellLogs = new(), VeinMineOre = new(), VeinMineStone = new();
}
class ZNetView
{
    public int Sent;
    public Action OnSend;
    public bool IsValid() => true;
    public ZNetView GetZDO() => this;
    public float GetFloat(string key, float fallback) => fallback;
    public void InvokeRPC(string name, HitData hit, int index) { Sent++; OnSend?.Invoke(); }
}
static class ZDOVars { public const string s_health = "health"; }
class Player
{
    public static Player m_localPlayer = new();
    public bool Dead;
    public bool IsDead() => Dead;
}
static class Skills { public enum SkillType { None } }
class HitData
{
    public struct DamageTypes { public float m_chop, m_pickaxe; public void Modify(float amount) {} }
    public struct DamageModifiers {}
    public DamageTypes m_damage = new() { m_chop=1, m_pickaxe=1 };
    public Vector3 m_point, m_dir;
    public float m_pushForce, m_radius;
    public int m_statusEffectHash;
    public Collider m_hitCollider;
    public Skills.SkillType m_skill;
    public Player GetAttacker() => Player.m_localPlayer;
    public HitData Clone() => (HitData)MemberwiseClone();
    public bool CheckToolTier(int tier) => true;
    public void ApplyResistance(DamageModifiers modifiers, out int result) => result = 0;
    public float GetTotalDamage() => 1f;
}
class TreeBase : MonoBehaviour {}
class TreeLog : MonoBehaviour
{
    public ZNetView m_nview = new();
    public float m_health = 10f;
    public int Splits;
    public void Damage(HitData hit) => Splits++;
}
class DropTable(string name)
{
    public List<DropData> m_drops = [new(name)];
    public class DropData(string item) { public DropData m_item => this; public string name => item; }
}
class MineRock : MonoBehaviour
{
    public ZNetView m_nview = new();
    public DropTable m_dropItems = new("Stone");
    public int m_minToolTier = 1;
    public Collider[] m_hitAreas = Enumerable.Range(0, 8).Select(_ => new Collider()).ToArray();
    public HitData.DamageModifiers m_damageModifiers = new();
    public float GetHealth() => 1;
}
class MineRock5 : MonoBehaviour
{
    public ZNetView m_nview = new();
    public DropTable m_dropItems = new("CopperOre");
    public int m_minToolTier = 1;
    public List<HitArea> m_hitAreas = Enumerable.Range(0, 8).Select(_ => new HitArea()).ToList();
    public HitData.DamageModifiers m_damageModifiers = new();
    public class HitArea { public Collider m_collider = new(); public float m_health = 1; }
}
