using System;
using System.Collections.Generic;
using HypnoCode.Dungeons;
using ImmersiveTrader.Weapons;
using UnityEngine;

namespace ImmersiveTrader;

internal sealed class ScrollEffects : MonoBehaviour
{
	private static readonly (string Status, string Effect)[] Map = new (string, string)[23]
	{
		("embers", "embers"),
		("frost", "frost"),
		("storm", "storm"),
		("venom", "venom"),
		("spirit", "spirit"),
		("lumberjack", "lumberjack"),
		("miner", "miner"),
		("burden", "burden"),
		("vitality", "vitality"),
		("endurance", "endurance"),
		("focus", "focus"),
		("wanderer", "wanderer"),
		("pathfinder", "pathfinder"),
		("hunter", "hunter"),
		("ward_slash", "slashward"),
		("ward_pierce", "pierceward"),
		("ward_blunt", "bluntward"),
		("ward_fire", "fireward"),
		("ward_frost", "frostward"),
		("ward_lightning", "lightningward"),
		("ward_poison", "poisonward"),
		("ward_spirit", "spiritward"),
		("ward_fall", "fallward")
	};

	private static readonly int RestedHash = "Rested".GetStableHashCode();

	private readonly HashSet<string> wanted = new HashSet<string>();

	private float nextCheck;

	private bool wasOn;

	internal static void Start(Plugin plugin)
	{
		plugin.gameObject.AddComponent<ScrollEffects>();
	}

	private void Update()
	{
		if (Time.unscaledTime < nextCheck)
		{
			return;
		}
		nextCheck = Time.unscaledTime + 0.4f;
		try
		{
			Player localPlayer = Player.m_localPlayer;
			if (localPlayer == null || !Plugin.ScrollEffectsEnabled.Value)
			{
				if (wasOn)
				{
					ScrollFx.Sync(null);
					wasOn = false;
				}
				return;
			}
			wanted.Clear();
			(string, string)[] map = Map;
			for (int i = 0; i < map.Length; i++)
			{
				var (id, item) = map[i];
				if (EnhancementStatusRegistry.Has(localPlayer, id))
				{
					wanted.Add(item);
				}
			}
			if (EnhancementStatusRegistry.RestedGrantedByEnhancement && localPlayer.GetSEMan().HaveStatusEffect(RestedHash))
			{
				wanted.Add("rested");
			}
			if (WinterClaws.IsHeld(localPlayer))
			{
				wanted.Add("winterpaws");
				ScrollFx.PlateCount = WinterClaws.Count;
			}
			else
			{
				ScrollFx.PlateCount = null;
			}
			ScrollFx.Sync(wanted);
			wasOn = true;
		}
		catch (Exception ex)
		{
			Plugin.Log.LogWarning("Scroll effects: " + ex.Message);
			nextCheck = Time.unscaledTime + 5f;
		}
	}
}
