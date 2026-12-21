// World-scoped runtime for the LetMeTameYou 0.1.1 prefab and breeding rules.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using AllInOne.Logistics;
using HarmonyLib;
using UnityEngine;
using Object = UnityEngine.Object;

namespace AllInOne.Domestication;

[HarmonyPatch]
internal static partial class TameManager
{
	internal static ZNetScene zns;
	internal static GameObject Root;
	private static GameObject DrakeEggPrefab, ChickenEggPrefab, AsksvinEggPrefab;
	internal static readonly Dictionary<string,GameObject> TamedAttackVariants = new();
	private static readonly Stack<Action> undo = new();
	internal static void OnExit(Action action) => undo.Push(action);

	// Restore shared Unity prefabs before switching worlds. Only the fields edited by this
	// module are captured, except when a component itself has to be removed and recreated.
	private static T Edit<T>(GameObject prefab, params string[] fields) where T : Component
	{
		if (!prefab.TryGetComponent<T>(out var component))
		{
			component = prefab.AddComponent<T>();
			undo.Push(() => { if (component) Object.DestroyImmediate(component); });
		}
		else
		{
			if (typeof(T) == typeof(Growup) && fields.Length == 0) fields = new[]{nameof(Growup.m_growTime), nameof(Growup.m_grownPrefab)};
			var data = fields.Select(key => AccessTools.Field(typeof(T),key)).ToDictionary(f => f, f => f.GetValue(component));
			undo.Push(() =>
			{
				if (component) foreach (var pair in data) pair.Key.SetValue(component, pair.Value);
			});
		}
		return component;
	}

	private static void Remove(Component component)
	{
		if (!component) return;
		var go = component.gameObject;
		var type = component.GetType();
		var fields = Fields(type).ToDictionary(f => f, f => f.GetValue(component));
		Object.DestroyImmediate(component);
		undo.Push(() =>
		{
			if (!go) return;
			var replacement = go.AddComponent(type);
			foreach (var field in fields) field.Key.SetValue(replacement, field.Value);
		});
	}

	private static IEnumerable<FieldInfo> Fields(Type type) => type.GetFields(BindingFlags.Instance | BindingFlags.Public)
		.Where(f => !f.IsInitOnly && !f.IsLiteral);

	internal static void Reset()
	{
		while (undo.Count != 0)
		{
			try { undo.Pop()(); }
			catch (Exception e) { DBG.blogWarning("Could not restore prefab: " + e.Message); }
		}
		TamedAttackVariants.Clear();
		if (Root) Object.Destroy(Root);
		Root = DrakeEggPrefab = ChickenEggPrefab = AsksvinEggPrefab = null;
		zns = null;
	}

	internal static void Install(ZNetScene scene)
	{
		zns = scene;
		Root = new GameObject("AllInOne.Domestication");
		Root.SetActive(false);
		ChickenEggPrefab = scene.GetPrefab("ChickenEgg");
		AsksvinEggPrefab = scene.GetPrefab("AsksvinEgg");
		DrakeEggPrefab = scene.GetPrefab("DragonEgg");
		foreach (var egg in new[]{ChickenEggPrefab,AsksvinEggPrefab,DrakeEggPrefab})
		{
			if (!egg || !egg.TryGetComponent<ItemDrop>(out var drop)) continue;
			var shared = drop.m_itemData.m_shared;
			var original = (drop.m_autoPickup,shared.m_maxQuality,shared.m_maxStackSize);
			undo.Push(() => { if (drop) (drop.m_autoPickup,shared.m_maxQuality,shared.m_maxStackSize) = original; });
			drop.m_autoPickup = false;
			shared.m_maxQuality = 50;
			shared.m_maxStackSize = 20;
		}
		if (!TameModule.Hatch)
			DrakeEggPrefab = Object.Instantiate(DrakeEggPrefab, Root.transform);
		cloneChickenEgg(DrakeEggPrefab, scene.GetPrefab("Hatchling"), TameModule.HatchTime);
		var wolf = scene.GetPrefab("Wolf").GetComponent<Tameable>();
		var effects = (wolf.m_petEffect, wolf.m_sootheEffect, wolf.m_tamedEffect);
		foreach (var rule in TameModule.Rules.Values)
		{
			var prefab = scene.GetPrefab(rule.PrefabName);
			if (!prefab || !prefab.TryGetComponent<Character>(out var character) || character is Player)
			{
				DBG.blogWarning("Creature not found " + rule.PrefabName);
				continue;
			}
			if (rule.removeTameable)
			{
				Remove(prefab.GetComponent<Procreation>());
				Remove(prefab.GetComponent<Tameable>());
				continue;
			}
			if (!prefab.TryGetComponent<MonsterAI>(out var ai))
			{
				if (!prefab.TryGetComponent<AnimalAI>(out var animal)) continue;
				ai = ConvertAnimal(prefab, animal, character);
			}
			if (prefab.TryGetComponent<Humanoid>(out var humanoid))
			{
				var group = humanoid.m_group;
				undo.Push(() => { if (humanoid) humanoid.m_group = group; });
				humanoid.m_group = rule.specialGroup.Length != 0 ? rule.specialGroup : rule.hostileToSelf ? "" : prefab.name;
				SpawnedHostilePatches.findTamedAttackVariants(humanoid);
			}
			var tame = Edit<Tameable>(prefab,"m_petEffect","m_sootheEffect","m_tamedEffect","m_commandable","m_tamingTime","m_fedDuration");
			if (tame.m_petEffect?.m_effectPrefabs?.Length is null or 0) tame.m_petEffect = effects.m_petEffect;
			tame.m_sootheEffect = effects.m_sootheEffect;
			tame.m_tamedEffect = effects.m_tamedEffect;
			tame.m_commandable = rule.commandable;
			tame.m_tamingTime = rule.tamingTime;
			tame.m_fedDuration = rule.fedDuration;
			Edit<MonsterAI>(prefab,"m_consumeRange","m_consumeSearchInterval","m_consumeSearchRange","m_enableHuntPlayer","m_wakeupRange","m_consumeItems");
			ai.m_consumeRange = rule.consumeRange;
			ai.m_consumeSearchInterval = rule.consumeSearchInterval;
			ai.m_consumeSearchRange = rule.consumeSearchRange;
			if (ai.m_enableHuntPlayer) { ai.m_enableHuntPlayer = false; ai.m_wakeupRange = 150; }
			ai.m_consumeItems = new List<ItemDrop>();
			foreach (string id in rule.Foods.Distinct())
			{
				var item = ObjectDB.instance.GetItemPrefab(id);
				if (item && item.TryGetComponent<ItemDrop>(out var food)) ai.m_consumeItems.Add(food);
				else DBG.blogWarning(prefab.name + " No valid food found " + id);
			}
			SetBreeding(prefab, rule);
		}
	}

	private static MonsterAI ConvertAnimal(GameObject prefab, AnimalAI animal, Character character)
	{
		if (character is not Humanoid)
		{
			var humanoid = Edit<Humanoid>(prefab);
			foreach (var field in Fields(typeof(Character))) field.SetValue(humanoid,field.GetValue(character));
			Remove(character);
		}
		var ai = Edit<LMTY_AnimalAI>(prefab);
		var boar = zns.GetPrefab("Boar").GetComponent<MonsterAI>();
		foreach (var field in Fields(typeof(MonsterAI))) field.SetValue(ai,field.GetValue(boar));
		foreach (var field in Fields(typeof(BaseAI))) field.SetValue(ai,field.GetValue(animal));
		ai.m_randomMoveInterval = Mathf.Min(30f, ai.m_randomMoveInterval);
		Remove(animal);
		return ai;
	}

	private static void SetBreeding(GameObject prefab, TameRules rule)
	{
		if (!rule.procreation) { Remove(prefab.GetComponent<Procreation>()); return; }
		var proc = Edit<Procreation>(prefab, "m_maxCreatures","m_pregnancyChance","m_pregnancyDuration",
			"m_updateInterval","m_partnerCheckRange","m_totalCheckRange","m_offspring");
		proc.m_maxCreatures = rule.maxCreatures;
		proc.m_pregnancyChance = rule.pregnancyChance > 1 ? rule.pregnancyChance / 100 : rule.pregnancyChance;
		proc.m_pregnancyDuration = rule.pregnancyDuration;
		proc.m_updateInterval = Mathf.Max(20f, proc.m_updateInterval);
		proc.m_partnerCheckRange = 4 * rule.size;
		proc.m_totalCheckRange = 10 * rule.size;
		if (rule.egg.Length != 0) SetNewEgg(prefab,proc,rule);
		else if (proc.m_offspring && !rule.offspringOverwrite)
		{
			var baby = proc.m_offspring;
			if (baby.TryGetComponent<EggGrow>(out var egg)) baby = egg.m_grownPrefab;
			if (baby && baby.GetComponent<Growup>()) Edit<Growup>(baby).m_growTime = rule.growTime;
		}
		else if (prefab.name == "Hatchling" && TameModule.Hatch)
		{
			proc.m_offspring = DrakeEggPrefab;
			DrakeEggPrefab.GetComponent<EggGrow>().m_grownPrefab = SpawnMini(prefab,rule.growTime);
		}
		else proc.m_offspring = SpawnMini(prefab,rule.growTime);
	}

	private static void cloneChickenEgg(GameObject target, GameObject grown, float duration)
	{
		var egg = Edit<EggGrow>(target, "m_growTime","m_tamed","m_grownPrefab");
		egg.m_growTime = duration;
		egg.m_tamed = true;
		egg.m_grownPrefab = grown;
	}

	// DragonEgg can be a persistent game asset. Give each live egg its own
	// indicator before the game first updates its effects.
	[HarmonyPrefix, HarmonyPatch(typeof(EggGrow), nameof(EggGrow.Start))]
	private static void InitializeEggIndicator(EggGrow __instance)
	{
		if (Settings.Dedicated || __instance.m_notGrowingObject || !ChickenEggPrefab) return;
		var name = Utils.GetPrefabName(__instance.name);
		if (!(TameModule.Hatch && name == "DragonEgg") && !name.EndsWith("Egg_LMTY", StringComparison.Ordinal)) return;
		var source = ChickenEggPrefab.GetComponent<EggGrow>();
		if (source && source.m_notGrowingObject)
			__instance.m_notGrowingObject = Object.Instantiate(source.m_notGrowingObject, __instance.transform, false);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Tameable),"IsHungry"), HarmonyPriority(Priority.First)]
	private static bool AllInOne_CheckHunger(Tameable __instance, ref bool __result)
	{
		if (!TameModule.Active || !__instance.m_nview || !__instance.m_nview.IsValid()) return true;
		bool tamed = __instance.IsTamed();
		if (TameModule.Rules.TryGetValue(Utils.GetPrefabName(__instance.name), out var rule))
			__instance.m_fedDuration = rule.fedDuration * (tamed ? TameModule.TamedFedMultiplier.Value : 1f);
		if (tamed || !__instance.m_character) return true;
		// Vanilla treats a missing timestamp as a meal at world time zero.
		// Keep IsHungry's postfix running so the pantry can still offer a first meal.
		long last = __instance.m_nview.GetZDO().GetLong(ZDOVars.s_tameLastFeeding);
		if (FeedingSchedule<ZDOID>.HasMeal(ZNet.instance.GetTime().Ticks, last)) return true;
		__result = true;
		return false;
	}

	// Filter each candidate before distance ranking. Otherwise a nearby kill
	// hides a player's offering farther away in the same search.
	[HarmonyTranspiler, HarmonyPatch(typeof(MonsterAI), "FindClosestConsumableItem")]
	private static IEnumerable<CodeInstruction> AllInOne_GroundFood(IEnumerable<CodeInstruction> instructions)
	{
		foreach (var op in instructions)
		{
			yield return op;
			if (op.operand is MethodInfo { Name: "GetComponent" } method && method.ReturnType == typeof(ItemDrop))
			{
				yield return new CodeInstruction(OpCodes.Ldarg_0);
				yield return new CodeInstruction(OpCodes.Call, new Func<ItemDrop, MonsterAI, ItemDrop>(FoodCandidate).Method);
			}
		}
	}

	private static ItemDrop FoodCandidate(ItemDrop drop, MonsterAI ai) =>
		!drop || !ai.m_tamable || ai.m_tamable.IsTamed() || GroundStorage.IsPlayerDrop(drop) ? drop : null;

	[HarmonyPrefix, HarmonyPatch(typeof(MonsterAI),"UpdateConsumeItem")]
	private static bool AllInOne_CanConsume(MonsterAI __instance)
	{
		var tame = __instance.m_tamable;
		if (!tame) return true;
		if (!tame.m_nview || !tame.m_nview.IsValid() || !TameModule.CanEat(tame.m_nview.GetZDO())) return false;
		if (__instance.m_consumeTarget && !FoodCandidate(__instance.m_consumeTarget, __instance))
			__instance.m_consumeTarget = null;
		return true;
	}

	[HarmonyPrefix, HarmonyPatch(typeof(Tameable),"TamingUpdate")]
	private static bool AllInOne_CanTame(Tameable __instance) =>
		__instance.m_nview && __instance.m_nview.IsValid() &&
		TameModule.CanEat(__instance.m_nview.GetZDO());

	[HarmonyPostfix, HarmonyPatch(typeof(Character),"SetTamed")]
	private static void Tamed(Character __instance, bool tamed)
	{
		if (tamed) Calm(__instance.m_baseAI);
	}

	[HarmonyPostfix, HarmonyPatch(typeof(BaseAI),"Awake")]
	private static void CalmAtSpawn(BaseAI __instance) => Calm(__instance);

	private static void Calm(BaseAI ai)
	{
		if (!TameModule.Active || !ai || !ai.m_character || !ai.m_character.IsTamed() ||
			!TameModule.Rules.ContainsKey(Utils.GetPrefabName(ai.name))) return;
		ai.m_aggravatable = false;
		if (!ai.m_character.m_boss) return;
		if (ai.m_nview && ai.m_nview.IsValid() && ai.m_nview.IsOwner()) ai.SetAlerted(false);
		ai.m_character.m_dontHideBossHud = false;
		ai.m_character.m_boss = false;
	}
}
