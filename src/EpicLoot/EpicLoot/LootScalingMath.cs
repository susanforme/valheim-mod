using System;
using System.Collections.Generic;

namespace EpicLoot;

public static class LootScalingMath
{
	public struct ScalingParams
	{
		public float DropChance;

		public float BonusDrops;

		public float RarityShift;

		public float RarityFalloff;

		public ItemRarity MaxRarity;

		public int MaxDrops;

		public bool IsNone
		{
			get
			{
				if (DropChance == 0f && BonusDrops == 0f)
				{
					return RarityShift == 0f;
				}
				return false;
			}
		}
	}

	private const float LevelEpsilon = 0.0001f;

	public static readonly LootScaling CodeDefaultStarScaling = new LootScaling
	{
		DropChance = 0.149f,
		BonusDrops = 0.016f,
		RarityShift = 0.28f,
		RarityFalloff = 1f
	};

	public static ScalingParams MergeScaling(params LootScaling[] layers)
	{
		float? num = null;
		float? num2 = null;
		float? num3 = null;
		float? num4 = null;
		ItemRarity? itemRarity = null;
		int? num5 = null;
		foreach (LootScaling lootScaling in layers)
		{
			if (lootScaling != null)
			{
				float? num6 = num;
				if (!num6.HasValue)
				{
					num = lootScaling.DropChance;
				}
				num6 = num2;
				if (!num6.HasValue)
				{
					num2 = lootScaling.BonusDrops;
				}
				num6 = num3;
				if (!num6.HasValue)
				{
					num3 = lootScaling.RarityShift;
				}
				num6 = num4;
				if (!num6.HasValue)
				{
					num4 = lootScaling.RarityFalloff;
				}
				ItemRarity? itemRarity2 = itemRarity;
				if (!itemRarity2.HasValue)
				{
					itemRarity = lootScaling.MaxRarity;
				}
				int? num7 = num5;
				if (!num7.HasValue)
				{
					num5 = lootScaling.MaxDrops;
				}
			}
		}
		return new ScalingParams
		{
			DropChance = num.GetValueOrDefault(),
			BonusDrops = num2.GetValueOrDefault(),
			RarityShift = Math.Max(0f, num3.GetValueOrDefault()),
			RarityFalloff = Math.Max(0f, num4 ?? 1f),
			MaxRarity = (itemRarity ?? Rarities.Highest),
			MaxDrops = Math.Max(0, num5.GetValueOrDefault())
		};
	}

	public static float EffectiveLevel(int level, float multiplier)
	{
		if (level <= 1)
		{
			return level;
		}
		return 1f + (float)(level - 1) * Math.Max(0f, multiplier);
	}

	public static LeveledLootDef FindAnchor(List<LeveledLootDef> levels, float effectiveLevel, Func<LeveledLootDef, bool> has)
	{
		if (levels == null)
		{
			return null;
		}
		int num = (int)Math.Floor(effectiveLevel + 0.0001f);
		LeveledLootDef leveledLootDef = null;
		foreach (LeveledLootDef level in levels)
		{
			if (level != null && level.Level <= num && has(level) && (leveledLootDef == null || level.Level > leveledLootDef.Level))
			{
				leveledLootDef = level;
			}
		}
		return leveledLootDef;
	}

	public static float Steps(float effectiveLevel, int anchorLevel)
	{
		float num = effectiveLevel - (float)anchorLevel;
		if (!(num < 0.0001f))
		{
			return num;
		}
		return 0f;
	}

	public static List<KeyValuePair<int, float>> ScaleDropChance(List<KeyValuePair<int, float>> drops, float dropChanceAdd)
	{
		if (drops == null || Math.Abs(dropChanceAdd) < 1E-06f)
		{
			return drops;
		}
		float num = 0f;
		float num2 = 0f;
		foreach (KeyValuePair<int, float> drop in drops)
		{
			float num3 = Math.Max(0f, drop.Value);
			num += num3;
			if (drop.Key > 0)
			{
				num2 += num3;
			}
		}
		float num4 = Clamp01(((num > 0f) ? (num2 / num) : 0f) + dropChanceAdd);
		List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>
		{
			new KeyValuePair<int, float>(0, 1f - num4)
		};
		if (num2 > 0f)
		{
			foreach (KeyValuePair<int, float> drop2 in drops)
			{
				if (drop2.Key > 0 && drop2.Value > 0f)
				{
					list.Add(new KeyValuePair<int, float>(drop2.Key, num4 * drop2.Value / num2));
				}
			}
		}
		else
		{
			list.Add(new KeyValuePair<int, float>(1, num4));
		}
		return list;
	}

	public static List<KeyValuePair<int, float>> ApplyDropRate(List<KeyValuePair<int, float>> drops, float rate)
	{
		if (drops == null || Math.Abs(rate - 1f) < 1E-06f)
		{
			return drops;
		}
		if (rate <= 0f)
		{
			return new List<KeyValuePair<int, float>>
			{
				new KeyValuePair<int, float>(0, 1f)
			};
		}
		List<KeyValuePair<int, float>> list = new List<KeyValuePair<int, float>>(drops.Count);
		foreach (KeyValuePair<int, float> drop in drops)
		{
			list.Add(new KeyValuePair<int, float>(drop.Key, (drop.Key == 0) ? (drop.Value / rate) : (drop.Value * rate)));
		}
		return list;
	}

	public static int AddBonusDrops(int count, float bonus, float roll01, int maxDrops)
	{
		if (count <= 0)
		{
			return count;
		}
		if (Math.Abs(bonus) > 1E-06f)
		{
			float num = (float)count + bonus;
			if (num <= 0f)
			{
				return 0;
			}
			int num2 = (int)Math.Floor(num);
			count = num2 + ((roll01 < num - (float)num2) ? 1 : 0);
		}
		if (maxDrops <= 0)
		{
			return count;
		}
		return Math.Min(count, maxDrops);
	}

	public static float ScaledWeight(LootDrop drop, float steps)
	{
		if (drop == null)
		{
			return 0f;
		}
		if (steps <= 0f || !drop.WeightPerStar.HasValue)
		{
			return drop.Weight;
		}
		return Math.Max(0f, drop.Weight + drop.WeightPerStar.Value * steps);
	}

	public static float[] PromoteRarity(float[] rarity, float rate, float falloff, float steps, float extraRate, ItemRarity maxRarity)
	{
		if (rarity == null || rarity.Length == 0)
		{
			return rarity;
		}
		bool flag = rate > 0f && steps > 0f;
		bool flag2 = extraRate > 0f;
		if (!flag && !flag2)
		{
			return rarity;
		}
		float[] array = new float[Math.Max(Rarities.Count, rarity.Length)];
		Array.Copy(rarity, array, rarity.Length);
		int num = -1;
		for (int i = 0; i < array.Length; i++)
		{
			if (array[i] > 0f)
			{
				num = i;
				break;
			}
		}
		if (num < 0)
		{
			return rarity;
		}
		int cap = Math.Min((int)maxRarity, array.Length - 1);
		if (flag)
		{
			int num2 = (int)Math.Floor(steps);
			for (int j = 0; j < num2; j++)
			{
				PromoteOnce(array, rate, falloff, num, cap, 1f);
			}
			float num3 = steps - (float)num2;
			if (num3 > 0.0001f)
			{
				PromoteOnce(array, rate, falloff, num, cap, num3);
			}
		}
		if (flag2)
		{
			PromoteOnce(array, extraRate, falloff, num, cap, 1f);
		}
		return array;
	}

	private static void PromoteOnce(float[] weights, float rate, float falloff, int lowest, int cap, float share)
	{
		for (int num = cap - 1; num >= lowest; num--)
		{
			float num2 = Clamp01(rate * (float)Math.Pow(falloff, num - lowest)) * share;
			float num3 = weights[num] * num2;
			weights[num] -= num3;
			weights[num + 1] += num3;
		}
	}

	private static float Clamp01(float value)
	{
		if (!(value < 0f))
		{
			if (!(value > 1f))
			{
				return value;
			}
			return 1f;
		}
		return 0f;
	}
}
