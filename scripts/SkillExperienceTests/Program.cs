using System;
using System.Collections.Generic;
using System.Reflection;
using AllInOne;
using AllInOne.SkillFeatures;
using BepInEx.Configuration;

static void Equal(float actual, float expected, string name)
{
	if (actual != expected) throw new InvalidOperationException($"{name}: {actual}, expected {expected}");
}

var player = new Player();
var skills = player.GetSkills();
var run = Skills.SkillType.Run;
ExperienceRates.SetupSkillRateConfigs();
ExperienceRates.RegisterIntegratedSkills();
Settings.Ready = true;
Equal(DisabledSkills.IsHidden((Skills.SkillType)15006) ? 0 : 1, 1, "shared skill hidden by a disabled effect");
skills.RaiseSkill(run, 2);
Equal(skills.Last, 60, "base × effect × global × per-skill");
SkillXpRouter.Raise(player, run, 2);
Equal(skills.Last, 60, "internal call applied a multiplier twice");
foreach (var id in new[] { 15006, 15007, 15008 })
{
	var type = (Skills.SkillType)id;
	skills.RaiseSkill(type, 2);
	Equal(skills.Last, 60, $"shared id {id}");
	SkillXpRouter.Raise(player, type, 2);
	Equal(skills.Last, 60, $"internal shared id {id}");
}
SkillRegistry.Enabled = false;
SkillXpRouter.Raise(player, (Skills.SkillType)15006, 2);
skills.RaiseSkill((Skills.SkillType)15006, 2);
Equal(skills.Last, 0, "disabled integration");
SkillRegistry.Enabled = true;
SkillRegistry.Collision = true;
skills.RaiseSkill((Skills.SkillType)15006, 2);
Equal(skills.Last, 2, "foreign skill collision");
SkillRegistry.Collision = false;
SkillsReworkedCompat.Managed = true;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 10, "external owner already applies its own growth factors");
SkillsReworkedCompat.Managed = false;
Settings.Ready = false;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 2, "local multipliers leaked before full server configuration");
skills.RaiseSkill((Skills.SkillType)15007, 2);
Equal(skills.Last, 0, "custom XP accepted before synchronization");
Settings.Ready = true;
foreach (var value in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity, float.MaxValue })
{
	skills.RaiseSkill(run, value);
	Equal(skills.Last, 0, "non-finite or overflowing XP");
}
SkillServices.Settings.GlobalXpMultiplier.Value = float.NaN;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 0, "non-finite multiplier");
SkillServices.Settings.GlobalXpMultiplier.Value = float.PositiveInfinity;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 0, "infinite global multiplier silently clamped");
SkillServices.Settings.GlobalXpMultiplier.Value = 20;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 300, "global cap");
SkillServices.Settings.GlobalXpMultiplier.Value = 0;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 0, "disabled XP");
SkillServices.Settings.GlobalXpMultiplier.Value = 2;
skills.RaiseSkill(run, 2);
Equal(skills.Last, 60, "hot reload");
SkillGain.Enforce();
Equal(Game.m_skillGainRate, 6f, "world rate");
SkillGain.Enforce();
Equal(Game.m_skillGainRate, 6f, "world rate compounded");
AllInOnePlugin.SkillGainRate.Value = float.NaN;
SkillGain.Enforce();
Equal(Game.m_skillGainRate, 6f, "bad reload corrupted game global");
SkillGain.Reset();
Equal(Game.m_skillGainRate, 3f, "session cleanup");
Player.m_localPlayer = player;
skills.m_player = player;
skills.Highest = 100;
var share = typeof(SharedKnowledge.PatchSkillIncreaseHigherGainsForLowerSkills)
	.GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
float Share()
{
	var args = new object[] { skills, run, 1f };
	share.Invoke(null, args);
	return (float)args[2];
}
Settings.Ready = false;
Equal(Share(), 1, "Knowledge before ready");
Settings.Ready = true;
PerkConfig.SharedKnowledgeIgnoreList.Value = "Run";
Equal(Share(), 1, "Ignore list applied after first bonus");
PerkConfig.SharedKnowledgeIgnoreList.Value = "";
SharedKnowledge.UnallowedSharedXPSkillTypesChanged(null, null);
Equal(Share(), 2, "Knowledge after live reload");
skills.Highest = 0;
SharedKnowledge.UnallowedSharedXPSkillTypesChanged(null, null);
Equal(Share(), 1, "Stale knowledge cache survived a config reload");
Console.WriteLine("Skill XP routing, shared IDs, authority, finite values and reset passed.");

// Invoke the production prefix at the point where Harmony normally intercepts
// the game call. Verify both internally raised and native gains use that path.
class Skills
{
	public enum SkillType { None, Run, All }
	public class Skill { public float m_level, m_accumulator; public Skill m_info => this; public SkillType m_skill => SkillType.Run; }
	public static SkillType[] s_allSkills = new[] { SkillType.Run };
	public Dictionary<SkillType, Skill> m_skillData = new();
	public float Highest;
	public Player m_player;
	public List<Skill> GetSkillList() => new() { new() { m_level = Highest } };
	public float Last;
	public void RaiseSkill(SkillType skill, float value)
	{
		Last = 0;
		var args = new object[] { skill, value };
		foreach (var owner in new[] { typeof(ExperienceRates), typeof(SkillXpRouter) })
		foreach (var patch in owner.GetNestedTypes(BindingFlags.NonPublic | BindingFlags.Public))
		{
			var prefix = patch.GetMethod("Prefix", BindingFlags.Static | BindingFlags.NonPublic);
			if (prefix?.Invoke(null, args) is false) return;
		}
		Last = (float)args[1];
	}
}
class SkillsDialog {}
class Player { public static Player m_localPlayer;
	public float GetSkillFactor(Skills.SkillType skill) => 1;
	public float GetSkillLevel(Skills.SkillType skill) => 0;
	private readonly Skills skills = new(); internal Skills GetSkills() => skills; }
static class Game { public static float m_skillGainRate = 3; }
static class Hashes { public static int GetStableHashCode(this string value) => value.GetHashCode(); }
namespace AllInOne
{
	static class Settings { public static bool Ready; }
	static class AllInOnePlugin { public static ConfigEntry<float> SkillGainRate = new(2); }
}
namespace AllInOne.SkillFeatures
{
	static class SkillRegistry
	{
		internal static readonly Dictionary<Skills.SkillType, Definition> Registered = new()
		{
			[(Skills.SkillType)15006] = new("haulingskill"),
			[(Skills.SkillType)15007] = new("sailingskill"),
			[(Skills.SkillType)15008] = new("tamingskill")
		};
		internal record Definition(string InternalKey);
		public static bool Enabled = true, Collision;
		internal static bool TryResolveSkillIdentifier(string raw, out Skills.SkillType type) =>
			Enum.TryParse(raw, true, out type);
		internal static bool IsCustomSkill(Skills.SkillType type) => Registered.ContainsKey(type);
		internal static bool IsSkillEnabled(Skills.SkillType type) => Enabled;
		internal static bool IsCollisionDisabled(Skills.SkillType type) => Collision;
	}
	static class Hauling { public const Skills.SkillType HaulingSkill = (Skills.SkillType)15006; }
	static class Voyaging { public const Skills.SkillType VoyagingSkill = (Skills.SkillType)15007; }
	static class AnimalWhisper { public const Skills.SkillType AnimalHandling = (Skills.SkillType)15008; }
	static class Forging { public const Skills.SkillType ForgingSkill = (Skills.SkillType)123456; }
	static class SkillRuntime
	{
		internal static bool IsLocal(Player player) => player != null;
		internal static void InvalidateLevelCache(Skills.SkillType type) {}
	}
	static class TotalLevelService { internal static void Invalidate() {} }
	static class ResourceCapacityBonus { internal static void Invalidate() {} }
	static class SkillsReworkedCompat
	{
		internal static bool Managed;
		public static bool OwnsProgression(Skills.SkillType skill) => Managed;
		public static bool IsManaged(Skills.SkillType skill) => Managed;
	}
	class ExtraSkillsConfig
	{
		internal ConfigEntry<float> GlobalXpMultiplier = new(2);
		internal float GetXpMultiplier(Skills.SkillType type) => 3;
		internal ConfigEntry<bool> LogSkillXpEvents = new(false);
	}
	static class SkillServices { internal static ExtraSkillsConfig Settings = new(); internal static LogSink Log = new(); }
	class LogSink { internal void LogInfo(string text) {} }
	static class Logger { internal static void LogDebug(string text) {} internal static void LogInfo(string text) {} internal static void LogWarning(string text) {} }
	static class PerkConfig
	{
		internal static ConfigEntry<bool> EnableAnimalWhisper = new(false), EnableVoyager = new(false),
			EnableHauling = new(false), EnableForging = new(true), EnableKnowledgeSharing = new(true);
		internal static ConfigEntry<float> SharedKnowledgeSkillBonusRate = new(1), SharedKnowledgeCap = new(0);
		internal static ConfigEntry<string> SharedKnowledgeIgnoreList = new("");
		internal static ConfigEntry<float> BindServerConfig(string section, string key, float initial, string text,
			bool advanced, float min, float max) => new(5);
	}
}
namespace BepInEx.Configuration { public class ConfigEntry<T>(T initial) { public T Value = initial; } }
namespace UnityEngine
{
	static class Time { internal const float deltaTime = .01f, unscaledTime = 10f; }
	static class Mathf
	{
		internal static float Lerp(float x, float y, float t) => x + t * (y - x);
		internal static float Max(float x, float y) => Math.Max(x, y);
		internal static float Clamp(float x, float min, float max) => Math.Clamp(x, min, max);
		internal static bool Approximately(float x, float y) => x == y;
	}
}
namespace HarmonyLib
{
	class HarmonyPatch : Attribute { public HarmonyPatch(Type type, string name) {} }
	class HarmonyPrefix : Attribute {}
	class HarmonyPostfix : Attribute {}
	class HarmonyPriority : Attribute { public HarmonyPriority(int n) {} }
}
