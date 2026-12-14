using System;
namespace HarmonyLib
{
    class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string method) {} }
    class HarmonyPriority : Attribute { public HarmonyPriority(int value) {} }
    class HarmonyPrefix : Attribute {}
}
namespace UnityEngine
{
    static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a, b);
        public static float Clamp(float n, float lo, float hi) => Math.Clamp(n,lo,hi);
        public static float Clamp01(float n) => Clamp(n,0,1);
        public static bool Approximately(float a,float b) => Math.Abs(a-b) < .00001f;
    }
}
enum DestructibleType { Tree, Default }
class Destructible { public Destructible gameObject => this; public string name = ""; public DestructibleType m_destructibleType = DestructibleType.Tree; }
class TreeBase {}
class TreeLog {}
class MineRock {}
class MineRock5 {}
class Skills { public enum SkillType { WoodCutting, Pickaxes } }
class Player(float level) { public float GetSkillFactor(Skills.SkillType skill) => level/100; }
class HitData
{
    public object GetAttacker() => new Player(m_skillLevel);
    public Skills.SkillType m_skill;
    public float m_skillLevel;
    public class Damage { public float m_chop=100, m_pickaxe=100, m_damage=0, m_blunt=0, m_slash=0, m_pierce=0; }
    public Damage m_damage = new();
}
namespace AllInOne
{
    static class Settings { public static bool Ready; }
    namespace SkillFeatures
    {
        record Cfg<T>(T Value);
        static class PerkConfig
        {
            public static Cfg<bool> EnableMining = new(true), EnableWoodcutting = new(true), MiningBonusesPastLevel100 = new(false), WoodcuttingBonusesPastLevel100 = new(false);
            public static Cfg<float> MiningDmgMod = new(.4f), WoodCuttingDmgMod = new(.4f);
        }
        class ExtraSkillsConfig
        {
            public Cfg<bool> WoodcuttingBonusEnabled = new(true), MiningBonusEnabled = new(true), WoodcuttingVirtualChopEnabled = new(false), WoodcuttingVirtualChopOnlyIfNoChopDamage = new(true);
            public Cfg<float> WoodcuttingBonusMultiplier = new(1), MiningBonusMultiplier = new(1), WoodcuttingChopBonusAt100 = new(.25f),
                MiningPickaxeBonusAt100 = new(.25f), WoodcuttingMinChopToConsider = new(.001f),
                WoodcuttingVirtualChopMaxConvertAt100 = new(.12f), WoodcuttingVirtualChopMultiplier = new(1);
        }
        static class SkillServices { public static ExtraSkillsConfig Settings = new(); }
        static class SkillHitUtil
        {
            public static float Level = 100;
            public static float GetPlayerSkillLevel(HitData hit, Skills.SkillType expected) => Level;
        }
    }
}
