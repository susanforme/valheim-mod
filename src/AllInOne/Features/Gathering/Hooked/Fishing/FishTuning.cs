using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Hooked.Fishing;

public static class FishTuning
{
	private readonly struct Override(float difficulty, FishMotion? motion)
	{
		public readonly float Difficulty = difficulty;

		public readonly FishMotion? Motion = motion;
	}

	private const float EasiestEscapeStamina = 10f;

	private const float HardestEscapeStamina = 50f;

	private const float EasiestDifficulty = 32f;

	private const float DifficultyCurve = 1.35f;

	private static readonly Dictionary<string, Override> Overrides = new Dictionary<string, Override>(StringComparer.OrdinalIgnoreCase);

	public static FishProfile For(Fish fish)
	{
		string prefabName = Utils.GetPrefabName(fish.gameObject);
		if (!Overrides.TryGetValue(prefabName, out var value))
		{
			return new FishProfile(Difficulty(fish), Motion(fish));
		}
		return new FishProfile(value.Difficulty, value.Motion ?? Motion(fish));
	}

	private static float Difficulty(Fish fish)
	{
		ItemDrop component = fish.GetComponent<ItemDrop>();
		int num = (((object)component == null) ? 1 : Mathf.Max(1, component.m_itemData.m_quality));
		float value = ((fish.m_escapeStaminaUse > 0f) ? fish.m_escapeStaminaUse : (fish.m_staminaUse * 2.5f));
		float f = Mathf.InverseLerp(10f, 50f, value);
		return Mathf.Clamp((Mathf.Lerp(32f, 100f, Mathf.Pow(f, 1.35f)) + (float)(num - 1) * 5f) * HookedPlugin.difficultyScale.Value, 15f, 100f);
	}

	private static FishMotion Motion(Fish fish)
	{
		if (fish.m_minDepth >= 4f)
		{
			return FishMotion.Sinker;
		}
		if (fish.m_maxDepth <= 2f)
		{
			return FishMotion.Floater;
		}
		if (fish.m_speed >= 8f)
		{
			return FishMotion.Dart;
		}
		if (!(fish.m_speed <= 2.5f))
		{
			return FishMotion.Mixed;
		}
		return FishMotion.Smooth;
	}

	public static void ParseOverrides(string config)
	{
		Overrides.Clear();
		string[] array = config.Split(new char[1] { ',' });
		for (int i = 0; i < array.Length; i++)
		{
			string text = array[i].Trim();
			if (text.Length == 0)
			{
				continue;
			}
			string[] array2 = text.Split(new char[1] { '=' });
			if (array2.Length != 2 || array2[0].Trim().Length == 0)
			{
				HookedPlugin.HookedLogger.LogWarning("Ignoring fish override '" + text + "': expected 'PrefabName=difficulty' or 'PrefabName=difficulty:pattern'.");
				continue;
			}
			string[] array3 = array2[1].Split(new char[1] { ':' });
			if (!float.TryParse(array3[0].Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
			{
				HookedPlugin.HookedLogger.LogWarning("Ignoring fish override '" + text + "': '" + array3[0].Trim() + "' is not a number.");
				continue;
			}
			FishMotion? motion = null;
			if (array3.Length > 1)
			{
				if (!Enum.TryParse<FishMotion>(array3[1].Trim(), ignoreCase: true, out var result2))
				{
					HookedPlugin.HookedLogger.LogWarning("Ignoring fish override '" + text + "': '" + array3[1].Trim() + "' is not a swim pattern.");
					continue;
				}
				motion = result2;
			}
			Overrides[array2[0].Trim()] = new Override(Mathf.Clamp(result, 15f, 100f), motion);
		}
	}
}
