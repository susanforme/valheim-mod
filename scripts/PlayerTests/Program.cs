using System;
using System.Reflection;
using System.Collections.Generic;
using AllInOne;
using AllInOne.SkillFeatures;
using BepInEx.Configuration;

static void Equal(float actual, float expected)
{
    if (Math.Abs(actual - expected) > .0001f) throw new Exception($"Expected {expected}, got {actual}");
}

var sprint = new SprintRecovery();
if (!sprint.Ready(100, 100) || sprint.Ready(.5f, 100) || sprint.Ready(29, 100) ||
    !sprint.Ready(30, 100) || !sprint.Ready(20, 100) || sprint.Ready(0, 100) ||
    sprint.Ready(30, 200) || !sprint.Ready(60, 200)) throw new Exception("sprint recovery hysteresis");

var inventory = new Inventory();
var locked = new ItemDrop.ItemData { Locked = true };
var spare = new ItemDrop.ItemData();
inventory.Items.AddRange([locked, spare]);
if (AutoEat.SelectFood(inventory, "food") != spare) throw new Exception("locked food consumed");
spare.Kept = true;
if (AutoEat.SelectFood(inventory, "food") != null) throw new Exception("kept food consumed");
spare.Kept = false;
spare.Locked = true;
if (AutoEat.SelectFood(inventory, "food") != null) throw new Exception("all slots protected");
var p = Player.m_localPlayer;
void FoodStats(bool ready)
{
    Settings.Ready = ready;
    var patch = typeof(ResourceCapacityBonus).GetNestedType("Player_GetTotalFoodValue_Patch", BindingFlags.NonPublic);
    var args = new object[] { p, 10f, 20f, 0f };
    patch.GetMethod("Postfix", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, args);
    Equal((float)args[1], ready ? 15 : 10);
    Equal((float)args[2], ready ? 29 : 20);
    Equal((float)args[3], ready ? 5 : 0);
}
FoodStats(false);
FoodStats(true);
FoodStats(false);
Settings.Ready = true;
// The two sources grant the same movement effect. Compare their final
// speeds against a common baseline, including changes from Movement.
PerkConfig.EnableStealth.Value = true;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 13);
Movement.ApplyLand();
Equal(p.m_crouchSpeed, 18);
Settings.Ready = false;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 15);
Settings.Ready = true;
SkillServices.Settings.SneakSpeedBonusEnabled.Value = false;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 18);
p.Encumbered = true;
SneakSpeedBonus.OnPlayerStatsUpdate(p);
Equal(p.m_crouchSpeed, 15);
p.Encumbered = false;
Movement.Reset();
SneakSpeedBonus.ResetRuntimeState();
PerkConfig.EnableStealth.Value = false;
SkillServices.Settings.SneakSpeedBonusEnabled.Value = true;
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
SkillRates.Rates[Skills.SkillType.Sneak] = new(2);
Equal(Stamina.CostRate, .5f);
Equal(SkillRates.Rate(Skills.SkillType.Sneak), 2);
Equal(FoodTimer.Rate, .5f);
if (!FoodDecay.Enabled) throw new Exception("Food decay rule ignored");
Settings.Ready = false;
Equal(FoodTimer.Rate, 1);
if (FoodDecay.Enabled) throw new Exception("Local food decay active before sync");
Equal(Stamina.CostRate, 1);
Equal(SkillRates.Rate(Skills.SkillType.Sneak), 1);
SkillGain.Enforce();
Durability.Enforce();
Equal(Game.m_skillGainRate, 7);
Equal(Game.m_durabilityRate, .5f);
Settings.Ready = true;
SkillGain.Enforce();
Durability.Enforce();
void UpdateWorld(bool writeBase)
{
    const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
    typeof(Patch_Game_UpdateWorldRates).GetMethod("Prefix", flags)?.Invoke(null, null);
    if (writeBase)
    {
        Game.m_skillGainRate = 14;
        Game.m_durabilityRate = .25f;
    }
    typeof(Patch_Game_UpdateWorldRates).GetMethod("Postfix", flags).Invoke(null, null);
}
UpdateWorld(false);
Equal(Game.m_skillGainRate, 14);
Equal(Game.m_durabilityRate, .25f);
UpdateWorld(true);
Equal(Game.m_skillGainRate, 28);
Equal(Game.m_durabilityRate, .125f);
UpdateWorld(false);
Equal(Game.m_skillGainRate, 28);
Equal(Game.m_durabilityRate, .125f);
AllInOne.SkillFeatures.Grid.PlantingTests.Run();
Console.WriteLine("Player rate composition, world switch, reset and readiness passed.");

namespace BepInEx.Configuration { class ConfigEntry<T>(T value) { public T Value = value; } }
namespace HarmonyLib { class HarmonyPostfix : Attribute {} class HarmonyPriority(int n): Attribute { public int Value=n; } class HarmonyPatch(Type t, string name, params Type[] types) : Attribute { public string Id = t.Name + name + types.Length; } }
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
static class Game { public static float m_foodRate=1,m_skillGainRate=3, m_durabilityRate=.5f; }
namespace AllInOne { static class Settings { public static bool Ready=true; } }
class Attack {}
class Character {}
class Player : Character
{
    public static Player m_localPlayer = new();
    public class Food
    {
        public ItemDrop.ItemData m_item = new();
        public float m_time=1, m_health=10, m_stamina=10, m_eitr=0;
    }
    public List<Food> GetFoods() => [];
    public float m_speed=1,m_walkSpeed=1,m_runSpeed=1,m_crouchSpeed=10,m_jumpForce=1,m_runStaminaDrain=1,
        m_sneakStaminaDrain=1,m_jumpStaminaUsage=1,m_swimSpeed=6,m_swimStaminaDrainMinSkill=8,
        m_swimStaminaDrainMaxSkill=2,m_staminaRegen=3,m_staminaRegenDelay=1;
    public bool Crouching=true;
    public bool Encumbered;
    public bool IsEncumbered()=>Encumbered;
    public float GetBonusSkillFactor(Skills.SkillType skill, ConfigEntry<bool> uncapped) => 1;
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
namespace AllInOne.Storage { static class KeptItems { public static bool Protects(Inventory inventory, ItemDrop.ItemData item) => item.Kept; } }
static class SlotLock { public static bool IsLocked(Inventory inv,ItemDrop.ItemData item)=>item.Locked; }
class ObjectDB { public static ObjectDB instance = new(); public List<UnityEngine.GameObject> m_items = [new()]; }
class ItemDrop
{
    public ItemData m_itemData = new();
    public class ItemData
    {
        public bool Locked, Kept; public float m_durability;
        public float GetMaxDurability()=>1;
        public SharedData m_shared=new();
        public class SharedData { public string m_name="food"; public float m_food=10, m_foodStamina=10, m_foodEitr=0, m_foodBurnTime=60; public bool m_useDurability=true; public float m_breakChance=.4f, m_upgradeChance=.3f; }
    }
}
class Skills
{
    public enum SkillType { Sneak, Swords, Knives, Clubs, Polearms, Spears, Blocking, Axes, Bows, Crossbows,
        ElementalMagic, BloodMagic, Unarmed, Pickaxes, WoodCutting, Jump, Run, Swim, Fishing, Cooking,
        Farming, Crafting, Dodge, Ride }
    public class Skill { public Skill m_info => this; public SkillType m_skill => SkillType.Sneak; }
}
static class SkillRuntime { public static float GetLevel(Player p, Skills.SkillType skill)=>100; }
static class PerkConfig
{
    public static ConfigEntry<bool> EnableStealth=new(false), SneakBonusesPastLevel100=new(false);
    public static ConfigEntry<float> SneakSpeedFactor=new(.03f);
}
static class SkillServices { public static ExtraSkillsConfig Settings=new(); }
class ExtraSkillsConfig
{
    public ConfigEntry<bool> SneakSpeedBonusEnabled=new(true);
    public ConfigEntry<float> SneakSpeedBonusAt100=new(.2f);
}
namespace Diving { static class DiveSettings { public static ConfigEntry<float> _swimStaminaDrainMinSkill=new(7), _swimStaminaDrainMaxSkill=new(3); } }
static class AllInOnePlugin
{
    public static ConfigEntry<bool> NoFoodDecay=new(true), InfiniteDurability=new(true), UpgradeNeverBreak=new(true), UpgradeAlwaysSucceed=new(true);
    public static ConfigEntry<float> FoodTimerSpeed=new(50), FoodMinStrength=new(100), StaminaCost=new(50), EitrCost=new(50), BuildStaminaRate=new(50), DurabilityLossRate=new(50), SkillGainRate=new(2), StaminaRegenPercent=new(200),
        StaminaRegenDelayPercent=new(100), WalkSpeedPercent=new(100), RunSpeedPercent=new(100), SneakSpeedPercent=new(150),
        JumpHeightPercent=new(100), RunStaminaPercent=new(100), SneakStaminaPercent=new(100), JumpStaminaPercent=new(100),
        SwimSpeedPercent=new(200), SwimStaminaPercent=new(50);
}

namespace AllInOne
{
    static class CraftFromContainers
    {
        public static bool Paid;
        public static int Requests, Cancels;
        public static System.Collections.IEnumerator AuthorizePlanting(AllInOne.SkillFeatures.Grid.Player player,
            AllInOne.SkillFeatures.Grid.Piece piece, int count) { Requests += count; return null; }
        public static void CancelPlanting(AllInOne.SkillFeatures.Grid.Player player,
            AllInOne.SkillFeatures.Grid.Piece piece) => Cancels++;
        public static bool PlacementPaid(AllInOne.SkillFeatures.Grid.Piece.Requirement[] requirements) => Paid;
    }
    namespace Planting
    {
        class ModContext
        {
            public static ModContext config = new();
            public bool ModActive;
        }
    }
}

namespace UnityEngine { struct Vector3 {} struct Quaternion {} }

namespace HarmonyLib
{
    static class AccessTools
    {
        public delegate ref U FieldRef<T, U>(T value);
        public static FieldRef<T, U> FieldRefAccess<T, U>(string name) => throw new NotImplementedException();
    }
}

static class VitalitySkill { public static float GetBonusHp(Player p) => 5; }
static class EnduranceSkill { public static float GetBonusStamina(Player p) => 7; }
static class ArcanaSkill { public static float GetBonusEitr(Player p) => 4; }
static class StatGains
{
    public static void Apply(Player p, ref float stamina, ref float eitr) { stamina += 2; eitr += 1; }
}
