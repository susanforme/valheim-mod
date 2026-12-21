// The real Poll methods run against lightweight offline stand-ins.
using System.Reflection;
using AllInOne;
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
    class HarmonyPrefix : Attribute {}
    class HarmonyPostfix : Attribute {}
    class HarmonyPatch(Type target = null, string name = null) : Attribute
    {
        public override string ToString() => target?.Name + name;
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
    public static readonly Switch InstantLootDrop = new();
    public static class Log { public static void LogWarning(string message) => throw new Exception(message); }
    public static readonly Switch CropsAnyBiome = new(), TreeFellLogs = new(), VeinMineOre = new(), VeinMineStone = new();
}
class ZNetView
{
    public bool Owner = true;
    public bool IsOwner() => Owner;
    public static implicit operator bool(ZNetView view) => view != null;
    public ZDOID m_uid => default;
    readonly Dictionary<string, bool> flags = new();
    public bool GetBool(string key) => flags.GetValueOrDefault(key);
    public void Set(string key, bool value) => flags[key] = value;
    public bool IsCheated() => true;
    public int Sent;
    public Action OnSend;
    public bool IsValid() => true;
    public ZNetView GetZDO() => this;
    public float GetFloat(string key, float fallback) => fallback;
    public void InvokeRPC(string name, HitData hit, int index) { Sent++; OnSend?.Invoke(); }
}
record struct ZDOID;
class ZDOMan
{
    public static readonly ZDOMan instance = new();
    public void ForceSendZDO(ZDOID id) {}
}
class Character
{
    public static implicit operator bool(Character c) => c != null;
    public ZNetView m_nview = new();
    public Action m_onDeath;
    public bool Tamed;
    public bool IsPlayer() => false;
    public bool IsTamed() => Tamed;
    public bool IsDead() => true;
    public readonly CharacterDrop Drop;
    public Character() { Drop = new(this); m_onDeath += Drop.OnDeath; }
    public T GetComponent<T>() where T : class => Drop as T;
    public void OnDeathAnim() => InstantLoot.AllInOne_DropOnAnimation(this, true);
    public void OnDeath()
    {
        InstantLoot.AllInOne_SkipPaidDrop(this, true);
        m_onDeath?.Invoke();
    }
}
class CharacterDrop(Character character)
{
    public static implicit operator bool(CharacterDrop drop) => drop != null;
    public Character m_character = character;
    public bool m_dropsEnabled = true, m_cheated;
    public int Calls;
    public void OnDeath() => Calls++;
}
class Ragdoll
{
    public bool m_dropItems = true;
    public CharacterDrop Setup(Character c)
    {
        var drop = c.Drop;
        InstantLoot.AllInOne_KeepLootOffCorpse(this, ref drop, true);
        return drop;
    }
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
