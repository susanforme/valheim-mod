using System;
using System.Collections.Generic;
using AllInOne;
using BalrondExtraSkills;
using BepInEx.Configuration;

static void Equal(float actual, float expected)
{
    if (Math.Abs(actual - expected) > .0001f) throw new Exception($"Expected {expected}, got {actual}");
}

var inventory = new Inventory();
var locked = new ItemDrop.ItemData { Locked = true };
var spare = new ItemDrop.ItemData();
inventory.Items.AddRange([locked, spare]);
if (AutoEat.SelectFood(inventory, "food") != spare) throw new Exception("locked food consumed");
spare.Locked = true;
if (AutoEat.SelectFood(inventory, "food") != null) throw new Exception("all slots protected");
var p = Player.m_localPlayer;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 12);
Movement.ApplyLand();
Equal(p.m_crouchSpeed, 18);
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Movement.ApplyLand();
Equal(p.m_crouchSpeed, 18);
p.Crouching = false;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 15);
Movement.ApplySwim();
Movement.ApplyRegen();
SkillGain.Enforce();
Durability.Enforce();
UpgradeSafety.Enforce();
var item = ObjectDB.instance.m_items[0].Item.m_itemData.m_shared;
Equal(item.m_breakChance, 0);
Equal(item.m_upgradeChance, 1);
Equal(Game.m_skillGainRate, 6);
Equal(Game.m_durabilityRate, .25f);
Equal(p.m_staminaRegen, 6);
Equal(p.m_swimSpeed, 12);
for (int i = 0; i < 2; i++)
{
    Movement.Reset();
    SkillGain.Reset();
    Durability.Reset();
    UpgradeSafety.Reset();
    Equal(p.m_crouchSpeed, 10);
    Equal(p.m_swimStaminaDrainMinSkill, 8);
    Equal(p.m_swimStaminaDrainMaxSkill, 2);
    Equal(p.m_swimSpeed, 6);
    Equal(p.m_staminaRegen, 3);
    Equal(Game.m_skillGainRate, 3);
    Equal(Game.m_durabilityRate, .5f);
    Equal(item.m_breakChance, .4f);
    Equal(item.m_upgradeChance, .3f);
}
Game.m_skillGainRate = 4;
SkillGain.Enforce();
Equal(Game.m_skillGainRate, 8);
Game.m_skillGainRate = 7;
SkillGain.Reset();
Equal(Game.m_skillGainRate, 7);
Settings.Ready = false;
SkillGain.Enforce();
Durability.Enforce();
Equal(Game.m_skillGainRate, 7);
Equal(Game.m_durabilityRate, .5f);
Console.WriteLine("Player rate composition, world switch, reset and readiness passed.");

namespace BepInEx.Configuration { class ConfigEntry<T>(T value) { public T Value = value; } }
namespace HarmonyLib { class HarmonyPatch(Type t, string name) : Attribute { public string Id = t.Name + name; } }
namespace UnityEngine
{
    static class Mathf
    {
        public static float Abs(float x) => MathF.Abs(x);
        public static float Max(float x,float y) => MathF.Max(x,y);
        public static float Clamp(float x,float y,float z) => Math.Clamp(x,y,z);
        public static float Clamp01(float x) => Clamp(x,0,1);
        public static float Sqrt(float x) => MathF.Sqrt(x);
        public static bool Approximately(float x,float y) => Abs(x-y)<1e-5f;
    }
    static class Time { public static float time => 1; public static float unscaledTime => 1; }
    static class Random { public static float value => .5f; }
    class GameObject { public ItemDrop Item = new(); public T GetComponent<T>() where T:class => Item as T; }
}
static class Game { public static float m_skillGainRate=3, m_durabilityRate=.5f; }
namespace AllInOne { static class Settings { public static bool Ready=true; } }
class Player
{
    public static Player m_localPlayer = new();
    public float m_speed=1,m_walkSpeed=1,m_runSpeed=1,m_crouchSpeed=10,m_jumpForce=1,m_runStaminaDrain=1,
        m_sneakStaminaDrain=1,m_jumpStaminaUsage=1,m_swimSpeed=6,m_swimStaminaDrainMinSkill=8,
        m_swimStaminaDrainMaxSkill=2,m_staminaRegen=3,m_staminaRegenDelay=1;
    public bool Crouching=true;
    public bool IsEncumbered()=>false;
    public bool IsCrouching()=>Crouching;
    public bool IsDead()=>false;
    public bool InCutscene()=>false;
    public bool InIntro()=>false;
    public Inventory GetInventory()=>new();
}
class Inventory
{
    public List<ItemDrop.ItemData> Items = new();
    public List<ItemDrop.ItemData> GetAllItems()=>Items;
}
static class SlotLock { public static bool IsLocked(Inventory inv,ItemDrop.ItemData item)=>item.Locked; }
class ObjectDB { public static ObjectDB instance = new(); public List<UnityEngine.GameObject> m_items = [new()]; }
class ItemDrop
{
    public ItemData m_itemData = new();
    public class ItemData
    {
        public bool Locked; public float m_durability;
        public float GetMaxDurability()=>1;
        public SharedData m_shared=new();
        public class SharedData { public string m_name="food"; public bool m_useDurability=true; public float m_breakChance=.4f, m_upgradeChance=.3f; }
    }
}
class Skills { public enum SkillType { Sneak } }
static class SkillRuntime { public static float GetLevel(Player p, Skills.SkillType skill)=>100; }
static class BesRuntime { public static ExtraSkillsConfig Settings=new(); }
class ExtraSkillsConfig
{
    public ConfigEntry<bool> SneakSpeedBonusEnabled=new(true);
    public ConfigEntry<float> SneakSpeedBonusAt100=new(.2f);
}
namespace Diving { static class DiveSettings { public static ConfigEntry<float> _swimStaminaDrainMinSkill=new(7), _swimStaminaDrainMaxSkill=new(3); } }
static class AllInOnePlugin
{
    public static ConfigEntry<bool> InfiniteDurability=new(true), UpgradeNeverBreak=new(true), UpgradeAlwaysSucceed=new(true);
    public static ConfigEntry<float> DurabilityLossRate=new(50), SkillGainRate=new(2), StaminaRegenPercent=new(200),
        StaminaRegenDelayPercent=new(100), WalkSpeedPercent=new(100), RunSpeedPercent=new(100), SneakSpeedPercent=new(150),
        JumpHeightPercent=new(100), RunStaminaPercent=new(100), SneakStaminaPercent=new(100), JumpStaminaPercent=new(100),
        SwimSpeedPercent=new(200), SwimStaminaPercent=new(50);
}
