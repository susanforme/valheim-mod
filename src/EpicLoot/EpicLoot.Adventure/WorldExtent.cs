using System;
using System.Reflection;
using BepInEx.Bootstrap;
using HarmonyLib;
using UnityEngine;

namespace EpicLoot.Adventure;

internal static class WorldExtent
{
	internal const float VanillaPlayableRadius = 10000f;

	internal const float VanillaTotalRadius = 10500f;

	private const float AssumedEdgeSize = 500f;

	private const float VanillaSnapTolerance = 50f;

	private const float ProbeIntervalSeconds = 30f;

	private static bool _probed;

	private static float _probedAt;

	private static bool _probeSucceeded;

	private static float _probedTotalRadius;

	private static bool _resolvedEws;

	private static MethodInfo _ewsWorldRadius;

	private static MethodInfo _ewsTotalRadius;

	private static MethodInfo _ewsStretch;

	internal static float PlayableRadius { get; private set; } = 10000f;

	internal static float TotalRadius { get; private set; } = 10500f;

	internal static float Stretch { get; private set; } = 1f;

	internal static string Source { get; private set; } = "vanilla";

	internal static float RadiusScale => PlayableRadius / 10000f;

	internal static void Refresh()
	{
		float playable = 10000f;
		float total = 10500f;
		float stretch = 1f;
		string text = "vanilla";
		float totalRadius;
		if (TryReadExpandWorldSize(ref playable, ref total, ref stretch))
		{
			text = "expand_world_size";
		}
		else if (TryProbeWorldEdgeThrottled(out totalRadius))
		{
			if (Mathf.Abs(totalRadius - 10500f) <= 50f)
			{
				total = 10500f;
				playable = 10000f;
			}
			else
			{
				total = totalRadius;
				playable = Mathf.Max(1f, totalRadius - 500f);
				text = "probe";
			}
		}
		if (!(playable > 0f) || !(total >= playable) || !(stretch > 0f))
		{
			EpicLoot.LogWarningForce("Ignoring implausible world extent from " + text + ": " + $"playable={playable}, total={total}, stretch={stretch}. " + $"Keeping playable={PlayableRadius}, total={TotalRadius}, stretch={Stretch}.");
		}
		else if (!Mathf.Approximately(playable, PlayableRadius) || !Mathf.Approximately(total, TotalRadius) || !Mathf.Approximately(stretch, Stretch) || !(text == Source))
		{
			PlayableRadius = playable;
			TotalRadius = total;
			Stretch = stretch;
			Source = text;
			EpicLoot.LogForce("Adventure world extent: " + Describe());
		}
	}

	internal static void InvalidateProbe()
	{
		_probed = false;
		_probeSucceeded = false;
		_probedTotalRadius = 10500f;
	}

	internal static string Describe()
	{
		return $"playable={PlayableRadius:0.#}m total={TotalRadius:0.#}m " + $"stretch={Stretch:0.###} scale={RadiusScale:0.###} (source: {Source})";
	}

	private static bool TryReadExpandWorldSize(ref float playable, ref float total, ref float stretch)
	{
		try
		{
			if (!_resolvedEws)
			{
				_resolvedEws = true;
				if (Chainloader.PluginInfos.TryGetValue("expand_world_size", out var value) && value?.Instance != null)
				{
					Type type = value.Instance.GetType().Assembly.GetType("ExpandWorldSize.Configuration");
					if (type != null)
					{
						_ewsWorldRadius = AccessTools.PropertyGetter(type, "WorldRadius");
						_ewsTotalRadius = AccessTools.PropertyGetter(type, "WorldTotalRadius");
						_ewsStretch = AccessTools.PropertyGetter(type, "WorldStretch");
					}
				}
			}
			if (_ewsWorldRadius == null || _ewsTotalRadius == null || _ewsStretch == null)
			{
				return false;
			}
			playable = (float)_ewsWorldRadius.Invoke(null, null);
			total = (float)_ewsTotalRadius.Invoke(null, null);
			stretch = (float)_ewsStretch.Invoke(null, null);
			return true;
		}
		catch (Exception ex)
		{
			EpicLoot.LogWarning("Could not read Expand World Size configuration (" + ex.Message + "); falling back to probing the world edge.");
			_ewsWorldRadius = null;
			_ewsTotalRadius = null;
			_ewsStretch = null;
			return false;
		}
	}

	private static bool TryProbeWorldEdgeThrottled(out float totalRadius)
	{
		if (_probed && Time.unscaledTime - _probedAt < 30f)
		{
			totalRadius = _probedTotalRadius;
			return _probeSucceeded;
		}
		_probed = true;
		_probedAt = Time.unscaledTime;
		_probeSucceeded = TryProbeWorldEdge(out _probedTotalRadius);
		totalRadius = _probedTotalRadius;
		return _probeSucceeded;
	}

	private static bool TryProbeWorldEdge(out float totalRadius)
	{
		totalRadius = 10500f;
		WorldGenerator instance = WorldGenerator.instance;
		if (instance == null)
		{
			return false;
		}
		float outsideHeight = -2f * WorldGenerator.GetHeightMultiplier();
		float num = 0f;
		float num2 = 10500f;
		while (!IsOutside(instance, num2, outsideHeight))
		{
			num = num2;
			num2 *= 2f;
			if (num2 > 1000000f)
			{
				return false;
			}
		}
		if (IsOutside(instance, num, outsideHeight))
		{
			num = 0f;
		}
		for (int i = 0; i < 40; i++)
		{
			if (!(num2 - num > 1f))
			{
				break;
			}
			float num3 = (num + num2) * 0.5f;
			if (IsOutside(instance, num3, outsideHeight))
			{
				num2 = num3;
			}
			else
			{
				num = num3;
			}
		}
		totalRadius = num;
		return totalRadius > 0f;
	}

	private static bool IsOutside(WorldGenerator worldGenerator, float radius, float outsideHeight)
	{
		if (Mathf.Approximately(worldGenerator.GetHeight(radius, 0f), outsideHeight))
		{
			return Mathf.Approximately(worldGenerator.GetHeight(0f, radius), outsideHeight);
		}
		return false;
	}
}
