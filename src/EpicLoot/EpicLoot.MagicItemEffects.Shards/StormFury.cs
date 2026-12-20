using System;
using System.Collections.Generic;
using EpicLoot.src.Magic.MagicItemEffects.Helpers;
using HarmonyLib;
using JetBrains.Annotations;
using UnityEngine;

namespace EpicLoot.MagicItemEffects.Shards;

public static class StormFury
{
	[HarmonyPatch(typeof(Player), "UpdateStats", new Type[] { typeof(float) })]
	private static class UpdateStats_Patch
	{
		[UsedImplicitly]
		private static void Prefix(Player __instance)
		{
			if (!(__instance != Player.m_localPlayer) && StormRider.IsStorm() && __instance.HasActiveMagicEffect(MagicEffectType.StormFury) && __instance.m_adrenalineDegenTimer < 1f)
			{
				__instance.m_adrenalineDegenTimer = 1f;
			}
		}
	}

	public const float DefaultTickInterval = 10f;

	private const string TickIntervalKey = "TickInterval";

	public static readonly Dictionary<string, float> DefaultConfig = new Dictionary<string, float> { { "TickInterval", 10f } };

	private const float DegenPin = 1f;

	internal static float GetTickInterval()
	{
		return Mathf.Max(0.5f, EffectConfig.Get(MagicEffectType.StormFury, "TickInterval", 10f));
	}

	public static void RegisterDisplayValues()
	{
		MagicItem.RegisterDisplayValues(MagicEffectType.StormFury, (float value) => new object[2]
		{
			value,
			GetTickInterval()
		});
	}

	internal static void Pulse(Player player, float value)
	{
		if (!player.IsDead() && !(player.GetMaxAdrenaline() <= 0f))
		{
			player.AddAdrenaline(value);
		}
	}
}
