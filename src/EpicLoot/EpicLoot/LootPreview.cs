using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using EpicLoot.Config;
using UnityEngine;

namespace EpicLoot;

internal static class LootPreview
{
	private static readonly string[] RarityLabels = new string[6] { "Mag", "Rar", "Epi", "Leg", "Myt", "Anc" };

	internal static List<string> Describe(string objectName, int maxLevel)
	{
		List<string> list = new List<string>();
		List<LootTable> lootTable = LootRoller.GetLootTable(objectName);
		if (lootTable.Count == 0)
		{
			list.Add("No loot table for '" + objectName + "'.");
			return list;
		}
		LootTable creatureOverride = LootRoller.GetCreatureOverride(objectName);
		if (creatureOverride != null)
		{
			list.Add(objectName + ": StarMultiplier " + Fmt(creatureOverride.StarMultiplier ?? 1f) + ((creatureOverride.Modifiers != null) ? (", Modifiers DropRate " + Fmt(creatureOverride.Modifiers.DropRate ?? 1f) + " BonusDrops " + Fmt(creatureOverride.Modifiers.BonusDrops.GetValueOrDefault()) + " RarityShift " + Fmt(creatureOverride.Modifiers.RarityShift.GetValueOrDefault())) : "") + ((creatureOverride.StarScaling != null) ? ", own StarScaling" : ""));
		}
		for (int i = 0; i < lootTable.Count; i++)
		{
			LootTable lootTable2 = lootTable[i];
			LootScalingMath.ScalingParams scaling = LootRoller.PlanRollAt(lootTable2, 1f, (creatureOverride == lootTable2) ? null : creatureOverride, 0f).Scaling.Scaling;
			list.Add($"Table {i + 1}/{lootTable.Count} ({lootTable2.Object}): levels " + "[" + string.Join(", ", from d in lootTable2.LeveledLoot
				where d != null
				select d.Level) + "], StarScaling DropChance " + Fmt(scaling.DropChance) + " BonusDrops " + Fmt(scaling.BonusDrops) + " RarityShift " + Fmt(scaling.RarityShift) + " Falloff " + Fmt(scaling.RarityFalloff) + " " + string.Format("Max {0}{1}", scaling.MaxRarity, (scaling.MaxDrops > 0) ? $" MaxDrops {scaling.MaxDrops}" : ""));
			for (int num = 1; num <= maxLevel; num++)
			{
				list.AddRange(DescribeLevel(lootTable2, num, objectName));
			}
		}
		return list;
	}

	private static IEnumerable<string> DescribeLevel(LootTable table, int level, string objectName)
	{
		LootRollPlan plan = LootRoller.PlanRoll(table, level, objectName);
		LootScalingContext context = plan.Scaling;
		string text = ((level > 1) ? new string('*', level - 1) : "-");
		if (plan.DropsAnchor == null)
		{
			yield return $"  L{level} {text}: no Drops at or below effective level {Fmt(context.EffectiveLevel)}";
			yield break;
		}
		List<KeyValuePair<int, float>> drops = LootScalingMath.ScaleDropChance(plan.DropsAnchor.Drops.Select((float[] x) => new KeyValuePair<int, float>((int)x[0], x[1])).ToList(), plan.DropChanceAdd);
		drops = LootScalingMath.ApplyDropRate(drops, Mathf.Clamp(ELConfig.GlobalDropRateModifier.Value, 0f, 4f) * plan.DropRate);
		float num = drops.Sum((KeyValuePair<int, float> x) => Math.Max(0f, x.Value));
		float num2 = drops.Where((KeyValuePair<int, float> x) => x.Key > 0).Sum((KeyValuePair<int, float> x) => Math.Max(0f, x.Value));
		float num3 = ((num > 0f) ? (num2 / num) : 0f);
		float num4 = ((num2 > 0f) ? (drops.Where((KeyValuePair<int, float> x) => x.Key > 0).Sum((KeyValuePair<int, float> x) => Math.Max(0f, x.Value) * ExpectedCount(x.Key, plan.BonusDrops, context.Scaling.MaxDrops)) / num2) : 0f);
		LootDrop[] obj = plan.LootAnchor?.Loot ?? Array.Empty<LootDrop>();
		float num5 = obj.Sum((LootDrop x) => LootScalingMath.ScaledWeight(x, context.LootSteps));
		float[] array = new float[Rarities.Count];
		float unknownShare = 0f;
		StringBuilder mix = new StringBuilder();
		LootDrop[] array2 = obj;
		foreach (LootDrop lootDrop in array2)
		{
			float num7 = ((num5 > 0f) ? (LootScalingMath.ScaledWeight(lootDrop, context.LootSteps) / num5) : 0f);
			if (num7 <= 0f)
			{
				continue;
			}
			mix.Append($" {lootDrop.Item} {num7 * 100f:0.#}%");
			float[] array3 = RarityOf(lootDrop, context, 0);
			if (array3 == null)
			{
				unknownShare += num7;
				continue;
			}
			for (int num8 = 0; num8 < array.Length; num8++)
			{
				array[num8] += num7 * array3[num8];
			}
		}
		float known = 1f - unknownShare;
		string raritySplit = ((known > 0f) ? string.Join(" ", array.Select((float w, int i) => $"{RarityLabels[Math.Min(i, RarityLabels.Length - 1)]} {w / known * 100f:0.#}")) : "none");
		float num9 = ((known > 0f) ? (array.Skip(2).Sum() / known) : 0f);
		yield return $"  L{level} {text} (eff {Fmt(context.EffectiveLevel)}; drops@{plan.DropsAnchor.Level}" + string.Format(" loot@{0}): P(any) {1:0.#}%, ", plan.LootAnchor?.Level.ToString() ?? "-", num3 * 100f) + $"items|drop {num4:0.##}, Epic+/kill {num3 * num4 * num9:0.###}";
		yield return "      rarity " + raritySplit + ((unknownShare > 0.001f) ? $" ({unknownShare * 100f:0.#}% plain/unknown)" : "");
		yield return $"      mix{mix}";
	}

	private static float ExpectedCount(int count, float bonus, int maxDrops)
	{
		float num = (float)count + bonus;
		if (num <= 0f)
		{
			return 0f;
		}
		int num2 = (int)Math.Floor(num);
		float num3 = num - (float)num2;
		if (!(Math.Abs(bonus) < 1E-06f))
		{
			return Capped(num2) * (1f - num3) + Capped(num2 + 1) * num3;
		}
		return Capped(count);
		float Capped(int n)
		{
			return (maxDrops > 0) ? Math.Min(n, maxDrops) : n;
		}
	}

	private static float[] RarityOf(LootDrop entry, LootScalingContext context, int depth)
	{
		if (entry == null || depth > 8)
		{
			return null;
		}
		if (entry.Rarity != null && entry.Rarity.Length != 0)
		{
			return Normalize(context.Promote(entry.Rarity));
		}
		if (LootRoller.ItemSets.TryGetValue(entry.Item ?? "", out var value))
		{
			return Average(value.Loot, (LootDrop member) => member.Weight, (LootDrop member) => RarityOf(member, context, depth + 1));
		}
		if (LootRoller.TryResolveTableReference(entry.Item ?? "", context, out var lootList, out var reference))
		{
			return Average(lootList, (LootDrop member) => LootScalingMath.ScaledWeight(member, reference.LootSteps), (LootDrop member) => RarityOf(member, reference, depth + 1));
		}
		return null;
	}

	private static float[] Average(IEnumerable<LootDrop> entries, Func<LootDrop, float> weight, Func<LootDrop, float[]> rarityOf)
	{
		float[] array = new float[Rarities.Count];
		float weightSum = 0f;
		foreach (LootDrop item in entries ?? Enumerable.Empty<LootDrop>())
		{
			float num = weight(item);
			float[] array2 = ((num > 0f) ? rarityOf(item) : null);
			if (array2 != null)
			{
				weightSum += num;
				for (int i = 0; i < array.Length; i++)
				{
					array[i] += num * array2[i];
				}
			}
		}
		if (!(weightSum > 0f))
		{
			return null;
		}
		return array.Select((float x) => x / weightSum).ToArray();
	}

	private static float[] Normalize(float[] weights)
	{
		float[] array = new float[Rarities.Count];
		float total = 0f;
		for (int i = 0; i < array.Length && i < weights.Length; i++)
		{
			array[i] = Math.Max(0f, weights[i]);
			total += array[i];
		}
		if (!(total > 0f))
		{
			return null;
		}
		return array.Select((float x) => x / total).ToArray();
	}

	private static string Fmt(float value)
	{
		return value.ToString("0.###", CultureInfo.InvariantCulture);
	}
}
