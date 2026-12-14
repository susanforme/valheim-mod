using System.Collections.Generic;
using System.Runtime.CompilerServices;
using HarmonyLib;
using UnityEngine;

namespace AllInOne.CommunityPatch;

// Cache parsed pairs per actual source asset and language. Replay AddWord in original
// order so ValheimCN and other mods observing that method still see each definition.
[HarmonyPatch(typeof(Localization), "LoadCSV", typeof(TextAsset), typeof(string))]
internal static class TranslationCache
{
	private sealed class Parsed
	{
		internal Parsed Parent;
		internal string Language;
		internal readonly List<(string Key, string Value)> Words = new();
	}

	private static readonly ConditionalWeakTable<TextAsset, Parsed> Cache = new();
	[System.ThreadStatic] private static Parsed collecting;

	[HarmonyPriority(Priority.Last)]
	private static bool Prefix(Localization __instance, TextAsset file, string language, bool __runOriginal, ref bool __result, out Parsed __state)
	{
		__state = null;
		if (!__runOriginal) return true;
		if (!file || language == null || !Performance.Translations.Value)
		{
			if (collecting != null) __state = collecting = new Parsed { Parent = collecting };
			return true;
		}
		if (Cache.TryGetValue(file, out var parsed) && parsed.Language == language)
		{
			foreach (var pair in parsed.Words) __instance.AddWord(pair.Key, pair.Value);
			__result = true;
			return false;
		}
		__state = collecting = new Parsed { Language = language, Parent = collecting };
		return true;
	}

	private static void Word(Localization instance, string key, string value)
	{
		collecting?.Words.Add((key, value));
		instance.AddWord(key, value);
	}

	private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions) =>
		instructions.MethodReplacer(AccessTools.Method(typeof(Localization), "AddWord", new[] { typeof(string), typeof(string) }),
			AccessTools.Method(typeof(TranslationCache), nameof(Word)));

	private static void Finalizer(TextAsset file, bool __result, Parsed __state, System.Exception __exception)
	{
		if (__state == null) return;
		collecting = __state.Parent;
		__state.Parent = null;
		if (__state.Language == null || __exception != null || !__result || __state.Words.Count == 0) return;
		Cache.Remove(file);
		Cache.Add(file, __state);
	}
}
