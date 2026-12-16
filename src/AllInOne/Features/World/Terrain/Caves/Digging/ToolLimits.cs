using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace AllInOne.Terrain.Caves.Digging;

internal static class ToolLimits
{
	private class TierList
	{
		private string? _parsed;

		private int[] _tiers = Array.Empty<int>();

		private float[] _meters = Array.Empty<float>();

		public float Get(string source, int tier, bool extend)
		{
			Parse(source);
			int num = _tiers.Length;
			if (num == 0)
			{
				return float.PositiveInfinity;
			}
			int num2 = Array.BinarySearch(_tiers, tier);
			if (num2 >= 0)
			{
				return _meters[num2];
			}
			if (!extend)
			{
				return float.PositiveInfinity;
			}
			if (num == 1)
			{
				return _meters[0];
			}
			int num3 = Mathf.Clamp(~num2, 1, num - 1);
			int num4 = num3 - 1;
			float num5 = (_meters[num3] - _meters[num4]) / (float)(_tiers[num3] - _tiers[num4]);
			return Mathf.Max(1f, _meters[num4] + num5 * (float)(tier - _tiers[num4]));
		}

		private void Parse(string source)
		{
			if ((object)source == _parsed)
			{
				return;
			}
			_parsed = source;
			SortedList<int, float> sortedList = new();
			string[] array = source.Split(new char[1] { ',' });
			foreach (string text in array)
			{
				int num = text.IndexOf(':');
				if (num > 0 && int.TryParse(text.Substring(0, num).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result) && float.TryParse(text.Substring(num + 1), NumberStyles.Float, CultureInfo.InvariantCulture, out var result2) && result2 > 0f)
				{
					sortedList[result] = result2;
				}
			}
			_tiers = new int[sortedList.Count];
			_meters = new float[sortedList.Count];
			sortedList.Keys.CopyTo(_tiers, 0);
			sortedList.Values.CopyTo(_meters, 0);
		}
	}

	private static readonly TierList Depths = new();

	private static readonly TierList Sizes = new();

	private static bool Extend => CaveSettings.ExtendToolTierLimits.IsOn();

	public static float Depth(ItemDrop.ItemData? weapon)
	{
		if (!CaveSettings.ToolDepthLimits.IsOn() || weapon?.m_shared == null)
		{
			return float.PositiveInfinity;
		}
		return Depths.Get(CaveSettings.ToolTierDepthList.Value, weapon.m_shared.m_toolTier, Extend);
	}

	public static float Radius(ItemDrop.ItemData? weapon)
	{
		if (weapon?.m_shared == null)
		{
			return float.PositiveInfinity;
		}
		string value = CaveSettings.ToolTierSizeList.Value;
		if (string.IsNullOrWhiteSpace(value))
		{
			return float.PositiveInfinity;
		}
		float num = Sizes.Get(value, weapon.m_shared.m_toolTier, Extend);
		if (!float.IsPositiveInfinity(num))
		{
			return Mathf.Max(1f, num * 0.5f);
		}
		return num;
	}

	public static DigProfile Clamp(DigProfile profile, float radiusCap)
	{
		if (!(profile.Radius <= radiusCap))
		{
			return new DigProfile(radiusCap, profile.Shape, profile.Mode);
		}
		return profile;
	}

	public static DigProfile Swing(ItemDrop.ItemData? weapon)
	{
		return Clamp(DigSettings.Current, Radius(weapon));
	}
}
