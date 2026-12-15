using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using DreadRifts.Core;
using HarmonyLib;
using UnityEngine;

namespace DreadRifts.Runtime;

internal static class ArenaMusic
{
	[HarmonyPatch(typeof(MusicMan), "UpdateCurrentMusic")]
	private static class Choose
	{
		private static bool Prefix(MusicMan __instance)
		{
			RiftClient riftClient = Plugin.Instance?.Client;
			if (Time.unscaledTime < retryAt)
			{
				return NativeReady(riftClient);
			}
			try
			{
				return !Select(__instance) && NativeReady(riftClient);
			}
			catch (Exception error)
			{
				string text = riftClient?.Run?.Id + ":" + riftClient?.Run?.Stage;
				if (failedSelection != text)
				{
					failedSelection = text;
					Plugin.Instance?.Fail(error);
				}
				retryAt = Time.unscaledTime + 5f;
				owner = null;
				source = null;
				track = null;
				selection = "";
				return NativeReady(riftClient);
			}
		}

		private static bool NativeReady(RiftClient client)
		{
			if (client != null && client.InTrial && (bool)Player.m_localPlayer)
			{
				if ((bool)EnvMan.instance)
				{
					return Player.m_localPlayer.GetCurrentBiomeData() != null;
				}
				return false;
			}
			return true;
		}
	}

	[HarmonyPatch(typeof(MusicMan), "UpdateMusic")]
	private static class Loop
	{
		private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
		{
			FieldInfo field = AccessTools.Field(typeof(Settings), "ContinousMusic");
			foreach (CodeInstruction instruction in instructions)
			{
				if (instruction.opcode == OpCodes.Ldsfld && object.Equals(instruction.operand, field))
				{
					instruction.opcode = OpCodes.Call;
					instruction.operand = AccessTools.Method(typeof(ArenaMusic), "Continuous");
				}
				yield return instruction;
			}
		}
	}

	private static MusicMan owner;
	private static MusicMan.NamedMusic source;
	private static MusicMan.NamedMusic track;
	private static string selection = "";
	private static readonly FieldInfo Current = AccessTools.Field(typeof(MusicMan), "m_currentMusic");
	private static readonly FieldInfo Queued = AccessTools.Field(typeof(MusicMan), "m_queuedMusic");
	private static readonly MethodInfo Start = AccessTools.Method(typeof(MusicMan), "StartMusic", new Type[1] { typeof(MusicMan.NamedMusic) });
	private static readonly MethodInfo Stop = AccessTools.Method(typeof(MusicMan), "StopMusic");
	private static float retryAt;
	private static string failedSelection = "";
	private static readonly string[] BossNames = new string[8] { "boss_eikthyr", "boss_gdking", "boss_bonemass", "boss_moder", "boss_goblinking", "boss_seekerqueen", "boss_fader", "boss_frozenking" };
	private static string Normalize(string value)
	{
		return new string((value ?? "").Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
	}

	private static MusicMan.NamedMusic Match(List<MusicMan.NamedMusic> tracks, params string[] names)
	{
		foreach (string item in names.Where((string n) => !string.IsNullOrEmpty(n)))
		{
			string key = Normalize(item);
			MusicMan.NamedMusic namedMusic = tracks.FirstOrDefault((MusicMan.NamedMusic t) => Normalize(t.m_name) == key && t.m_clips != null && t.m_clips.Any((AudioClip c) => c));
			if (namedMusic != null)
			{
				return namedMusic;
			}
		}
		return null;
	}

	public static void Reset()
	{
		if ((bool)owner && track != null && (Current.GetValue(owner) == track || Queued.GetValue(owner) == track))
		{
			Stop.Invoke(owner, null);
		}
		owner = null;
		source = null;
		track = null;
		selection = "";
	}

	private static bool Select(MusicMan manager)
	{
		RiftClient riftClient = (Plugin.Instance ? Plugin.Instance.Client : null);
		if (riftClient == null || !riftClient.InTrial || !riftClient.ArenaReady || !Player.m_localPlayer || !EnvMan.instance || !Game.instance || Game.instance.IsShuttingDown())
		{
			Reset();
			return false;
		}
		RunState run = riftClient.Run;
		string text = run.Id + ":" + run.Stage + ":" + ((run.Phase != RunPhase.Combat) ? "rest" : ((run.Level == 10) ? "boss" : "wave"));
		if (owner != manager || selection != text || track == null)
		{
			if (!(AccessTools.Field(typeof(MusicMan), "m_music").GetValue(manager) is List<MusicMan.NamedMusic> tracks))
			{
				return false;
			}
			MusicMan.NamedMusic namedMusic = null;
			if (run.Phase == RunPhase.Combat)
			{
				if (run.Level == 10)
				{
					GameObject prefab = ZNetScene.instance.GetPrefab(StageCatalog.Stages[run.Stage].BossPrefab);
					Character character = (prefab ? prefab.GetComponent<Character>() : null);
					string text2 = (character ? (AccessTools.Field(typeof(Character), "m_bossMusic")?.GetValue(character) as string) : null);
					namedMusic = Match(tracks, text2, BossNames[run.Stage], "boss_" + StageCatalog.Stages[run.Stage].BossPrefab, (run.Stage == 3) ? "boss_dragon" : ((run.Stage == 5) ? "boss_queen" : null));
				}
				namedMusic = namedMusic ?? Match(tracks, "combat", "event_forest", "The Forest is moving");
				namedMusic = namedMusic ?? tracks.FirstOrDefault((MusicMan.NamedMusic t) => t.m_clips != null && t.m_clips.Any((AudioClip c) => (bool)c && Normalize(c.name).Contains("forestismoving")));
				namedMusic = namedMusic ?? Match(tracks, "boss_gdking", "boss_eikthyr");
			}
			else
			{
				namedMusic = Match(tracks, EnvMan.instance.GetAmbientMusic());
			}
			if (namedMusic?.m_clips == null || !namedMusic.m_clips.Any((AudioClip c) => c))
			{
				Reset();
				return false;
			}
			owner = manager;
			selection = text;
			if (source != namedMusic || track == null)
			{
				source = namedMusic;
				track = new MusicMan.NamedMusic
				{
					m_name = "dreadrifts_" + namedMusic.m_name,
					m_clips = namedMusic.m_clips.Where((AudioClip c) => c).ToArray(),
					m_volume = namedMusic.m_volume,
					m_fadeInTime = 2f,
					m_alwaysFadeout = true,
					m_loop = true,
					m_resume = false,
					m_enabled = true,
					m_ambientMusic = false
				};
			}
		}
		if (Current.GetValue(manager) != track && Queued.GetValue(manager) != track)
		{
			AccessTools.Field(typeof(MusicMan), "m_resetMusicTimer").SetValue(manager, 0f);
			Start.Invoke(manager, new object[1] { track });
		}
		return true;
	}

	private static bool Continuous()
	{
		if (!Settings.ContinousMusic)
		{
			if ((bool)owner && track != null)
			{
				return Current.GetValue(owner) == track;
			}
			return false;
		}
		return true;
	}
}
