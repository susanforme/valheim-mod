using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;
using SpawnTimer = AllInOne.FrameTrace.SpawnTimer;

namespace AllInOne.CommunityPatch;

[HarmonyPatch]
internal static class SpawnTimings
{
	private static bool instantiate, message, effects, level, postfix;
	private sealed class Origin { internal int Frame; }
	private static ConditionalWeakTable<Humanoid, Origin> waiting = new();
	private static Humanoid starting;

	internal static void Reset()
	{
		waiting = new();
		starting = null;
	}

	internal static void Report()
	{
		if (AllInOnePlugin.Log.DebugEnabled)
			AllInOnePlugin.Log.LogDebug(string.Format("Spawn timing hooks  instantiate={0} game spawn log={1} CLLC character initialization={2} CLLC level={3} CLLC post-spawn={4}", instantiate, message, effects, level, postfix));
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	private static void ListStart(out SpawnTimer __state) => __state = new SpawnTimer(Phase.UpdateSpawnList);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	private static void ListEnd(SpawnTimer __state, string groupSalt)
	{
		if (__state.Finish(out _)) FrameTrace.Peak(Phase.UpdateSpawnList, groupSalt);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "GetPlayersInZone")]
	private static void Players(out SpawnTimer __state) => __state = new SpawnTimer(Phase.GetPlayersInZone);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "GetPlayersInZone")]
	private static void PlayersEnd(SpawnTimer __state) => __state.Dispose();

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "FindBaseSpawnPoint")]
	private static void Point(out SpawnTimer __state) => __state = new SpawnTimer(Phase.FindBaseSpawnPoint);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "FindBaseSpawnPoint")]
	private static void PointEnd(SpawnTimer __state, SpawnSystem.SpawnData __0)
	{
		if (__state.Finish(out _) && __0 != null && __0.m_prefab)
			FrameTrace.Peak(Phase.FindBaseSpawnPoint, __0.m_prefab.name);
	}

	[HarmonyPrefix, HarmonyPatch(typeof(SpawnSystem), "HaveInstanceInRange")]
	private static void Range(out SpawnTimer __state) => __state = new SpawnTimer(Phase.HaveInstanceInRange);

	[HarmonyFinalizer, HarmonyPatch(typeof(SpawnSystem), "HaveInstanceInRange")]
	private static void RangeEnd(SpawnTimer __state, GameObject __0)
	{
		if (__state.Finish(out _) && __0) FrameTrace.Peak(Phase.HaveInstanceInRange, __0.name);
	}

	// Only wrap the two calls in the spawn system. Preserve the original log
	// and do not patch UnityEngine.Object.Instantiate or ZLog globally.
	[HarmonyTranspiler, HarmonyAfter(ModHooks.Levels), HarmonyPatch(typeof(SpawnSystem), "Spawn")]
	private static IEnumerable<CodeInstruction> Creation(IEnumerable<CodeInstruction> instructions)
	{
		var code = new List<CodeInstruction>(instructions);
		System.Func<GameObject, Vector3, Quaternion, GameObject> create = Object.Instantiate<GameObject>;
		instantiate = QueryHooks.Replace(code, create.Method, typeof(SpawnTimings), nameof(Create));
		return code;
	}

	private static GameObject Create(GameObject prefab, Vector3 position, Quaternion rotation)
	{
		using var timer = new SpawnTimer(Phase.SpawnInstantiate);
		return Object.Instantiate(prefab, position, rotation);
	}

	[HarmonyTranspiler, HarmonyPatch(typeof(SpawnSystem), "UpdateSpawnList")]
	private static IEnumerable<CodeInstruction> Logging(IEnumerable<CodeInstruction> instructions, ILGenerator generator)
	{
		var code = new List<CodeInstruction>(instructions);
		message = false;
		var log = QueryHooks.Unique(typeof(ZLog), "Log");
		if (log == null || !log.IsStatic || log.ReturnType != typeof(void)) return code;
		int index = code.FindIndex(op => op.Calls(log));
		if (index < 0 || index != code.FindLastIndex(op => op.Calls(log)) ||
			code[index].labels.Count != 0 || code[index].blocks.Count != 0) return code;
		// Leave the original argument on the stack and the game's existing
		// call in place. Locals keep nested invocations independent.
		var timer = generator.DeclareLocal(typeof(SpawnTimer));
		code.Insert(index, new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SpawnTimings), nameof(LogStart))));
		code.Insert(index + 1, new CodeInstruction(OpCodes.Stloc, timer));
		code.Insert(index + 3, new CodeInstruction(OpCodes.Ldloc, timer));
		code.Insert(index + 4, new CodeInstruction(OpCodes.Call, QueryHooks.Unique(typeof(SpawnTimings), nameof(LogEnd))));
		message = true;
		return code;
	}

	private static SpawnTimer LogStart() => new SpawnTimer(Phase.SpawnLog);
	private static void LogEnd(SpawnTimer timer) => timer.Dispose();

	// Only charge synchronous callbacks nested in Spawn, not ordinary player
	// equipment changes or scene objects being restored outside that scope.
	private static SpawnTimer During(Phase phase) => FrameTrace.InSpawn ? new SpawnTimer(phase) : default;

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Character), "Awake")]
	private static void CharacterStart(out SpawnTimer __state) => __state = During(Phase.SpawnCharacterAwake);

	[HarmonyFinalizer, HarmonyPatch(typeof(Character), "Awake")]
	private static void CharacterEnd(SpawnTimer __state) => __state.Dispose();

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Humanoid), "Awake")]
	private static void HumanoidStart(out SpawnTimer __state) => __state = During(Phase.SpawnHumanoidAwake);

	[HarmonyFinalizer, HarmonyPatch(typeof(Humanoid), "Awake")]
	private static void HumanoidEnd(Humanoid __instance, SpawnTimer __state)
	{
		__state.Dispose();
		if (__state.Start > 0 && PerformanceMetrics.Enabled && __instance) waiting.GetOrCreateValue(__instance).Frame = Time.frameCount;
	}

	// GiveDefaultItems runs from Start, which can follow Spawn on a later
	// frame. Match the same component, never all equipment in that frame.
	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Humanoid), "Start")]
	private static void StartItems(Humanoid __instance, out (SpawnTimer Timer, Humanoid Previous, int Frame) __state)
	{
		__state = default;
		if (!PerformanceMetrics.Enabled || !waiting.TryGetValue(__instance, out var origin)) return;
		waiting.Remove(__instance);
		__state = (new SpawnTimer(Phase.SpawnHumanoidStart), starting, origin.Frame);
		starting = __instance;
	}

	[HarmonyFinalizer, HarmonyPatch(typeof(Humanoid), "Start")]
	private static void EndItems(Humanoid __instance, (SpawnTimer Timer, Humanoid Previous, int Frame) __state)
	{
		if (__state.Timer.Start <= 0) return;
		starting = __state.Previous;
		if (__state.Timer.Finish(out _) && __instance)
			FrameTrace.Peak(Phase.SpawnHumanoidStart, __instance.name, origin: __state.Frame);
	}

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(BaseAI), "Awake")]
	private static void AiStart(out SpawnTimer __state) => __state = During(Phase.SpawnBaseAIAwake);

	[HarmonyFinalizer, HarmonyPatch(typeof(BaseAI), "Awake")]
	private static void AiEnd(SpawnTimer __state) => __state.Dispose();

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Humanoid), "EquipItem")]
	private static void EquipStart(Humanoid __instance, out SpawnTimer __state) =>
		__state = ReferenceEquals(starting, __instance) ? new SpawnTimer(Phase.SpawnStartEquip) : During(Phase.SpawnEquipItem);

	[HarmonyFinalizer, HarmonyPatch(typeof(Humanoid), "EquipItem")]
	private static void EquipEnd(SpawnTimer __state) => __state.Dispose();

	[HarmonyPrefix, HarmonyPriority(Priority.First), HarmonyPatch(typeof(Character), "SetLevel")]
	private static void LevelStart(out SpawnTimer __state) => __state = During(Phase.SpawnSetLevel);

	[HarmonyFinalizer, HarmonyPatch(typeof(Character), "SetLevel")]
	private static void LevelEnd(SpawnTimer __state) => __state.Dispose();

	// Measure the actual CLLC callbacks, never infer their cost from the time
	// left over after Instantiate. Only hook the verified plugin and signatures.
	internal static void Attach(Harmony harmony, Assembly assembly)
	{
		if (!ModHooks.Matches(ModHooks.Levels, "5.0.7", assembly)) return;
		const string root = "CreatureLevelControl.CreatureLevelControl";
		bool Hook(string type, string name, System.Type result, string before, params System.Type[] args)
		{
			var owner = assembly.GetType(type);
			if (owner == null) return false;
			var method = AccessTools.DeclaredMethod(owner, name, args);
			if (method == null || !method.IsStatic || method.ReturnType != result) return false;
			harmony.Patch(method, prefix: new HarmonyMethod(typeof(SpawnTimings), before),
				finalizer: new HarmonyMethod(typeof(SpawnTimings), nameof(CllcEnd)));
			return true;
		}

		effects = Hook(root + "+AttachLevelBehaviorToCharacters", "Postfix", typeof(void), nameof(Effects), typeof(Character));
		level = Hook(root, "UpdateLevel", typeof(bool), nameof(Level), typeof(Character), typeof(int));
		postfix = Hook(root + "+PatchSpawnLevelSpawnSystem", "Postfix", typeof(void), nameof(Post));
	}

	private static void Effects(out SpawnTimer __state) => __state = During(Phase.CllcAwake);
	private static void Level(out SpawnTimer __state) => __state = During(Phase.CllcLevel);
	private static void Post(out SpawnTimer __state) => __state = During(Phase.CllcPostfix);
	private static void CllcEnd(SpawnTimer __state) => __state.Dispose();
}
