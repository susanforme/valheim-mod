using System;
using System.Globalization;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace BalrondExtraSkills;

public sealed class ExplorationSkill : BaseSkill
{
	internal static class ExplorationPatches
	{
		[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
		{
			typeof(Vector3),
			typeof(float)
		})]
		private static class Minimap_Explore_VectorRadius_Patch
		{
			[HarmonyPrefix]
			private static void Prefix(Minimap __instance, Vector3 p, ref float radius, out bool __state)
			{
				__state = false;
				Player localPlayer = Player.m_localPlayer;
				if (IsUsableLocalPlayer(localPlayer) && !((p - localPlayer.transform.position).sqrMagnitude > 4f))
				{
					__state = true;
					if (s_trackingDepth == 0)
					{
						s_newPixelsThisPass = 0;
					}
					s_trackingDepth++;
					radius = GetExploreRadiusFor(localPlayer, __instance, radius);
				}
			}

			[HarmonyPostfix]
			private static void Postfix(bool __state)
			{
				if (__state)
				{
					EndTrackedPass(Player.m_localPlayer, award: true);
				}
			}

			[HarmonyFinalizer]
			private static Exception Finalizer(bool __state, Exception __exception)
			{
				if (__state && __exception != null)
				{
					EndTrackedPass(Player.m_localPlayer, award: false);
				}
				return __exception;
			}
		}

		[HarmonyPatch(typeof(Minimap), "Explore", new Type[]
		{
			typeof(int),
			typeof(int)
		})]
		private static class Minimap_Explore_Pixel_Patch
		{
			[HarmonyPostfix]
			private static void Postfix(bool __result)
			{
				if (s_trackingDepth > 0 && __result)
				{
					s_newPixelsThisPass++;
				}
			}
		}

		[HarmonyPatch(typeof(Player), "AddKnownBiome")]
		private static class Player_AddKnownBiome_Patch
		{
			[HarmonyPrefix]
			private static void Prefix(Player __instance, out int __state)
			{
				__state = (IsUsableLocalPlayer(__instance) ? GetKnownBiomeCount(__instance) : (-1));
			}

			[HarmonyPostfix]
			private static void Postfix(Player __instance, int __state)
			{
				if (__state >= 0 && IsUsableLocalPlayer(__instance) && GetKnownBiomeCount(__instance) > __state)
				{
					float b = BesRuntime.Settings?.ExplorationBiomeDiscoveryXp.Value ?? 1.5f;
					Award(__instance, Mathf.Max(0f, b));
				}
			}
		}

		[HarmonyPatch(typeof(Player), "AddKnownLocationName")]
		private static class Player_AddKnownLocationName_Patch
		{
			[HarmonyPostfix]
			private static void Postfix(Player __instance, object[] __args)
			{
				if (IsUsableLocalPlayer(__instance))
				{
					string stableKey = BuildLocationKey(__args);
					if (MarkLocationSeenByThisMod(__instance, stableKey))
					{
						float b = BesRuntime.Settings?.ExplorationLocationDiscoveryXp.Value ?? 0.75f;
						Award(__instance, Mathf.Max(0f, b));
					}
				}
			}
		}
	}

	private static ExplorationSkill _instance;

	private const string KnownLocationsCustomDataKey = AllInOne.SaveKeys.Locations;

	private static int s_trackingDepth;

	private static int s_newPixelsThisPass;

	public static ExplorationSkill Instance => _instance ?? (_instance = new ExplorationSkill());

	internal static void ResetRuntimeState()
	{
		s_trackingDepth = 0;
		s_newPixelsThisPass = 0;
	}

	private ExplorationSkill()
		: base(15004, "explorationskill", "exploration")
	{
	}

	private static bool IsUsableLocalPlayer(Player player)
	{
		return player != null && player == Player.m_localPlayer && !player.IsDead() && !player.InCutscene() && !player.InIntro() && BalrondSkillSystem.IsSkillEnabled(Instance.SkillType);
	}

	private static float GetPixelSize(Minimap minimap)
	{
		if (minimap == null)
		{
			return 64f;
		}
		float pixelSize = minimap.m_pixelSize;
		return (pixelSize > 0f && !float.IsNaN(pixelSize) && !float.IsInfinity(pixelSize)) ? pixelSize : 64f;
	}

	private static float GetExploreRadiusFor(Player player, Minimap minimap, float callerRadius)
	{
		ExtraSkillsConfig settings = BesRuntime.Settings;
		float b = Mathf.Max(0f, settings?.ExplorationBaseRadius.Value ?? 100f);
		float num = Mathf.Max(Mathf.Max(0f, callerRadius), b);
		if (player == null)
		{
			return num;
		}
		if (player.GetSkills() == null)
		{
			return num;
		}
		float level = SkillRuntime.GetLevel(player, Instance.SkillType);
		float num2 = Mathf.Max(0f, settings?.ExplorationBonusPixelRingsAt100.Value ?? 5f);
		float skillEffectMultiplier = BalrondSkillSystem.GetSkillEffectMultiplier(Instance.SkillType);
		float num3 = level / 100f * num2 * skillEffectMultiplier;
		int num4 = ((num3 >= 0f) ? Mathf.FloorToInt(num3 + 0.5f) : Mathf.CeilToInt(num3 - 0.5f));
		float b2 = num + (float)num4 * GetPixelSize(minimap);
		float value = settings?.ExplorationMinimumRadiusMultiplier.Value ?? 0.5f;
		return Mathf.Max(num * Mathf.Clamp(value, 0.1f, 1f), b2);
	}

	private static void Award(Player player, float rawXp)
	{
		if (IsUsableLocalPlayer(player) && !(rawXp <= 0f) && !float.IsNaN(rawXp) && !float.IsInfinity(rawXp))
		{
			SkillXpRouter.Raise(player, Instance.SkillType, rawXp, "Exploration");
		}
	}

	private static void AwardPixels(Player player, int newPixels)
	{
		if (IsUsableLocalPlayer(player) && newPixels > 0)
		{
			ExtraSkillsConfig settings = BesRuntime.Settings;
			float num = Mathf.Max(0f, settings?.ExplorationXpPerNewPixel.Value ?? 0.06f);
			float b = Mathf.Max(0f, settings?.ExplorationMaxPixelXpPerPass.Value ?? 1f);
			float rawXp = Mathf.Min((float)newPixels * num, b);
			Award(player, rawXp);
		}
	}

	private static int GetKnownBiomeCount(Player player)
	{
		if (player == null || player.m_knownBiome == null)
		{
			return 0;
		}
		return player.m_knownBiome.Count;
	}

	private static string BuildLocationKey(object[] args)
	{
		if (args == null || args.Length == 0)
		{
			return null;
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < args.Length; i++)
		{
			if (args[i] is string value && !string.IsNullOrEmpty(value))
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append('|');
				}
				stringBuilder.Append(value);
			}
		}
		if (stringBuilder.Length > 0)
		{
			return stringBuilder.ToString();
		}
		StringBuilder stringBuilder2 = new StringBuilder();
		foreach (object obj in args)
		{
			if (obj != null)
			{
				if (stringBuilder2.Length > 0)
				{
					stringBuilder2.Append('|');
				}
				if (obj is IFormattable formattable)
				{
					stringBuilder2.Append(formattable.ToString(null, CultureInfo.InvariantCulture));
				}
				else
				{
					stringBuilder2.Append(obj.ToString());
				}
			}
		}
		return (stringBuilder2.Length > 0) ? stringBuilder2.ToString() : null;
	}

	private static bool MarkLocationSeenByThisMod(Player player, string stableKey)
	{
		if (player == null || string.IsNullOrEmpty(stableKey) || player.m_customData == null)
		{
			return false;
		}
		string text = BalrondHashCompat.StableHash(stableKey).ToString("X8", CultureInfo.InvariantCulture);
		player.m_customData.TryGetValue(KnownLocationsCustomDataKey, out var value);
		string text2 = "|" + (value ?? string.Empty) + "|";
		string value2 = "|" + text + "|";
		if (text2.IndexOf(value2, StringComparison.Ordinal) >= 0)
		{
			return false;
		}
		player.m_customData[KnownLocationsCustomDataKey] = (string.IsNullOrEmpty(value) ? text : (value + "|" + text));
		return true;
	}

	private static void EndTrackedPass(Player player, bool award)
	{
		if (s_trackingDepth <= 0)
		{
			return;
		}
		s_trackingDepth--;
		if (s_trackingDepth == 0)
		{
			int newPixels = s_newPixelsThisPass;
			s_newPixelsThisPass = 0;
			if (award)
			{
				AwardPixels(player, newPixels);
			}
		}
	}
}
