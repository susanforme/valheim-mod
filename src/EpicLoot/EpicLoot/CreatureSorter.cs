using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace EpicLoot;

public static class CreatureSorter
{
	public struct MergeResult
	{
		public LootTable[] Tables;

		public List<string> Added;

		public List<string> Updated;

		public List<string> Removed;

		public bool Changed => Added.Count + Updated.Count + Removed.Count > 0;
	}

	public static List<CreatureDecision> Classify(IList<CreatureFacts> creatures, CreatureSorterSettings settings, CreatureBiomeRegistry registry, IList<KeyValuePair<string, HashSet<string>>> biomeMaterials, Func<string, bool> hasOwnTable, Func<string, bool> templateExists, bool useFallbacks)
	{
		Dictionary<string, CreatureDecision> dictionary = new Dictionary<string, CreatureDecision>(StringComparer.OrdinalIgnoreCase);
		List<CreatureDecision> list = new List<CreatureDecision>();
		foreach (CreatureFacts creature in creatures)
		{
			if (creature == null || string.IsNullOrEmpty(creature.Name) || dictionary.ContainsKey(creature.Name))
			{
				continue;
			}
			CreatureDecision creatureDecision = new CreatureDecision
			{
				Name = creature.Name,
				Facts = creature
			};
			settings.Overrides.TryGetValue(creature.Name, out var value);
			if (hasOwnTable(creature.Name))
			{
				creatureDecision.Action = CreatureAction.OwnTable;
				creatureDecision.Reason = "has its own loot table";
			}
			else
			{
				string text = ExclusionReason(creature, settings, value);
				if (text != null)
				{
					creatureDecision.Action = CreatureAction.Excluded;
					creatureDecision.Reason = text;
				}
				else if (value != null && value.Skip == true)
				{
					creatureDecision.Action = CreatureAction.Skipped;
					creatureDecision.Reason = "skipped by Overrides";
				}
				else
				{
					creatureDecision.Action = CreatureAction.Unresolved;
				}
			}
			if (value != null && !string.IsNullOrEmpty(value.Biome))
			{
				creatureDecision.Biome = registry.Canonical(value.Biome) ?? value.Biome;
				creatureDecision.BiomeSource = "Overrides";
			}
			dictionary[creature.Name] = creatureDecision;
			list.Add(creatureDecision);
		}
		Pass(list, "spawn list", (CreatureDecision d) => registry.Earliest(d.Facts.SpawnBiomes));
		Pass(list, "alternate biome spawn", (CreatureDecision d) => registry.Earliest(d.Facts.AltSpawnBiomes));
		Pass(list, "raid", (CreatureDecision d) => registry.Earliest(d.Facts.RaidBiomes));
		Variants(list, dictionary, settings);
		Pass(list, "gated spawn", (CreatureDecision d) => registry.Earliest(d.Facts.GatedSpawnBiomes));
		Pass(list, "boss-gated raid", (CreatureDecision d) => registry.Earliest(d.Facts.GatedRaidBiomes));
		Variants(list, dictionary, settings);
		Pass(list, "location", (CreatureDecision d) => registry.Earliest(d.Facts.LocationBiomes));
		Variants(list, dictionary, settings);
		if (useFallbacks)
		{
			Pass(list, "drops", (CreatureDecision d) => DropBiome(d.Facts, biomeMaterials));
			Pass(list, "faction", (CreatureDecision d) => (d.Facts.Faction == null || !settings.FactionBiomes.TryGetValue(d.Facts.Faction, out var value5)) ? null : (registry.Canonical(value5) ?? value5));
			Variants(list, dictionary, settings);
		}
		Dictionary<string, float> referenceHealth = ReferenceHealth(list, settings);
		foreach (CreatureDecision item in list)
		{
			bool flag = item.Action == CreatureAction.OwnTable;
			if (item.Action != CreatureAction.Unresolved && !flag)
			{
				continue;
			}
			settings.Overrides.TryGetValue(item.Name, out var value2);
			if (item.Biome == null && string.IsNullOrEmpty(value2?.Template))
			{
				if (!flag)
				{
					item.Reason = "no biome evidence";
				}
				continue;
			}
			item.Class = ClassOf(item, referenceHealth, settings, out item.HealthRatio);
			if (value2 != null && !string.IsNullOrEmpty(value2.Class) && Enum.TryParse<CreatureClass>(value2.Class, ignoreCase: true, out var result))
			{
				item.Class = result;
			}
			string text2 = value2?.Template;
			if (string.IsNullOrEmpty(text2))
			{
				if (!settings.Ladders.TryGetValue(item.Biome, out var value3) || value3 == null)
				{
					if (!flag)
					{
						item.Action = CreatureAction.NoTemplate;
						item.Reason = "biome " + item.Biome + " has no Creatures ladder";
					}
					continue;
				}
				text2 = value3.TemplateFor(item.Class);
			}
			if (string.IsNullOrEmpty(text2) || !templateExists(text2))
			{
				if (!flag)
				{
					item.Action = CreatureAction.NoTemplate;
					item.Reason = "template '" + text2 + "' is not a loot table";
				}
				continue;
			}
			item.Template = text2;
			if (!flag)
			{
				item.Extras = (settings.ClassExtras.TryGetValue(item.Class, out var value4) ? value4 : null);
				item.Action = CreatureAction.Assign;
				item.Reason = null;
			}
		}
		return list;
	}

	public static int MarkDisagreements(IEnumerable<CreatureDecision> decisions, Func<string, string> refObjectOf)
	{
		int num = 0;
		foreach (CreatureDecision decision in decisions)
		{
			if (decision.Action == CreatureAction.OwnTable && decision.Template != null)
			{
				string text = refObjectOf(decision.Name);
				if (text != null && !(text == decision.Template))
				{
					decision.Disagrees = true;
					decision.Reason = "has its own entry (" + text + "); the rules would pick " + decision.Template;
					num++;
				}
			}
		}
		return num;
	}

	private static string ExclusionReason(CreatureFacts facts, CreatureSorterSettings settings, CreatureOverride pin)
	{
		if (!facts.HasCharacterDrop)
		{
			return "no CharacterDrop, so it never rolls loot";
		}
		if (pin != null && pin.Skip != true)
		{
			return null;
		}
		if (facts.AchievementExcluded)
		{
			return "excluded from kill achievements (test or summon)";
		}
		if (facts.StartsTamed)
		{
			return "starts tamed";
		}
		if (facts.IsOffspring)
		{
			return "offspring that grows up";
		}
		if (settings.SkipPassive && facts.IsPassive)
		{
			return "passive animal";
		}
		if (facts.Faction != null && settings.ExcludeFactions.Contains(facts.Faction))
		{
			return "faction " + facts.Faction;
		}
		string text = settings.ExcludeNames.FirstOrDefault((string p) => GlobMatch(facts.Name, p));
		if (text == null)
		{
			return null;
		}
		return "name matches " + text;
	}

	private static void Pass(List<CreatureDecision> decisions, string source, Func<CreatureDecision, string> biomeOf)
	{
		foreach (CreatureDecision decision in decisions)
		{
			if (decision.Biome == null)
			{
				string text = biomeOf(decision);
				if (!string.IsNullOrEmpty(text))
				{
					decision.Biome = text;
					decision.BiomeSource = source;
				}
			}
		}
	}

	private static void Variants(List<CreatureDecision> decisions, Dictionary<string, CreatureDecision> byName, CreatureSorterSettings settings)
	{
		bool flag = true;
		while (flag)
		{
			flag = false;
			foreach (CreatureDecision decision in decisions)
			{
				if (decision.Biome != null)
				{
					continue;
				}
				foreach (string variantSuffix in settings.VariantSuffixes)
				{
					if (!string.IsNullOrEmpty(variantSuffix))
					{
						CreatureDecision value = null;
						if (decision.Name.EndsWith(variantSuffix, StringComparison.OrdinalIgnoreCase) && decision.Name.Length > variantSuffix.Length)
						{
							byName.TryGetValue(decision.Name.Substring(0, decision.Name.Length - variantSuffix.Length), out value);
						}
						if (value == null || value.Biome == null)
						{
							byName.TryGetValue(decision.Name + variantSuffix, out value);
						}
						if (value != null && value.Biome != null)
						{
							decision.Biome = value.Biome;
							decision.BiomeSource = "variant of " + value.Name;
							flag = true;
							break;
						}
					}
				}
			}
		}
	}

	private static string DropBiome(CreatureFacts facts, IList<KeyValuePair<string, HashSet<string>>> biomeMaterials)
	{
		if (biomeMaterials == null || facts.DropItems.Count == 0)
		{
			return null;
		}
		int i;
		for (i = biomeMaterials.Count - 1; i >= 0; i--)
		{
			if (facts.DropItems.Any((string item) => biomeMaterials[i].Value.Contains(item)))
			{
				return biomeMaterials[i].Key;
			}
		}
		return null;
	}

	private static Dictionary<string, float> ReferenceHealth(List<CreatureDecision> decisions, CreatureSorterSettings settings)
	{
		Dictionary<string, float> dictionary = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
		foreach (IGrouping<string, CreatureDecision> item in decisions.Where((CreatureDecision d) => d.Biome != null && d.Action != CreatureAction.Excluded && !d.Facts.Boss && d.Facts.Health > 0f).GroupBy((CreatureDecision d) => d.Biome, StringComparer.OrdinalIgnoreCase))
		{
			List<float> list = (from d in item
				select d.Facts.Health into h
				orderby h
				select h).ToList();
			dictionary[item.Key] = ((list.Count % 2 == 1) ? list[list.Count / 2] : ((list[list.Count / 2 - 1] + list[list.Count / 2]) / 2f));
		}
		foreach (KeyValuePair<string, CreatureLadder> ladder in settings.Ladders)
		{
			float? num = ladder.Value?.ReferenceHealth;
			if (num.HasValue)
			{
				float valueOrDefault = num.GetValueOrDefault();
				if (valueOrDefault > 0f)
				{
					dictionary[ladder.Key] = valueOrDefault;
				}
			}
		}
		return dictionary;
	}

	private static CreatureClass ClassOf(CreatureDecision decision, Dictionary<string, float> referenceHealth, CreatureSorterSettings settings, out float ratio)
	{
		ratio = ((decision.Biome != null && referenceHealth.TryGetValue(decision.Biome, out var value) && value > 0f) ? (decision.Facts.Health / value) : 1f);
		if (decision.Facts.Boss)
		{
			return CreatureClass.Boss;
		}
		if (ratio >= settings.EliteRatio)
		{
			return CreatureClass.Elite;
		}
		if (ratio >= settings.StrongRatio)
		{
			return CreatureClass.Strong;
		}
		if (ratio < settings.WeakRatio)
		{
			return CreatureClass.Weak;
		}
		return CreatureClass.Normal;
	}

	public static bool GlobMatch(string text, string pattern)
	{
		if (text == null || string.IsNullOrEmpty(pattern))
		{
			return false;
		}
		string[] array = pattern.Split(new char[1] { '*' });
		int num = 0;
		for (int i = 0; i < array.Length; i++)
		{
			string text2 = array[i];
			if (text2.Length == 0)
			{
				continue;
			}
			if (i == 0)
			{
				if (!text.StartsWith(text2, StringComparison.OrdinalIgnoreCase))
				{
					return false;
				}
				num = text2.Length;
				continue;
			}
			if (i == array.Length - 1)
			{
				if (text.Length - text2.Length >= num)
				{
					return text.EndsWith(text2, StringComparison.OrdinalIgnoreCase);
				}
				return false;
			}
			int num2 = text.IndexOf(text2, num, StringComparison.OrdinalIgnoreCase);
			if (num2 < 0)
			{
				return false;
			}
			num = num2 + text2.Length;
		}
		if (array.Length <= 1)
		{
			return string.Equals(text, pattern, StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public static MergeResult Merge(LootTable[] tables, IEnumerable<CreatureDecision> decisions)
	{
		if (tables == null)
		{
			tables = Array.Empty<LootTable>();
		}
		Dictionary<string, CreatureDecision> dictionary = decisions.Where((CreatureDecision d) => d.Action == CreatureAction.Assign).GroupBy((CreatureDecision d) => d.Name, StringComparer.Ordinal).ToDictionary((IGrouping<string, CreatureDecision> g) => g.Key, (IGrouping<string, CreatureDecision> g) => g.First(), StringComparer.Ordinal);
		HashSet<string> hashSet = new HashSet<string>(from t in tables
			where t != null && t.Auto != true && !string.IsNullOrEmpty(t.Object)
			select t.Object, StringComparer.Ordinal);
		MergeResult result = new MergeResult
		{
			Added = new List<string>(),
			Updated = new List<string>(),
			Removed = new List<string>()
		};
		List<LootTable> list = new List<LootTable>(tables.Length + dictionary.Count);
		HashSet<string> hashSet2 = new HashSet<string>(StringComparer.Ordinal);
		LootTable[] array = tables;
		foreach (LootTable lootTable in array)
		{
			CreatureDecision value;
			if (lootTable == null || lootTable.Auto != true)
			{
				list.Add(lootTable);
			}
			else if (lootTable.Object != null && dictionary.TryGetValue(lootTable.Object, out value) && !hashSet.Contains(lootTable.Object) && hashSet2.Add(lootTable.Object))
			{
				LootTable lootTable2 = MakeStub(value);
				if (SameStub(lootTable, lootTable2))
				{
					list.Add(lootTable);
					continue;
				}
				list.Add(lootTable2);
				result.Updated.Add(lootTable.Object);
			}
			else
			{
				result.Removed.Add(lootTable.Object ?? "<unnamed>");
			}
		}
		foreach (CreatureDecision item in dictionary.Values.OrderBy((CreatureDecision d) => d.Name, StringComparer.Ordinal))
		{
			if (!hashSet2.Contains(item.Name) && !hashSet.Contains(item.Name))
			{
				list.Add(MakeStub(item));
				result.Added.Add(item.Name);
			}
		}
		result.Tables = list.ToArray();
		return result;
	}

	public static LootTable MakeStub(CreatureDecision decision)
	{
		LootModifiers lootModifiers = decision.Extras?.Modifiers;
		return new LootTable
		{
			Object = decision.Name,
			RefObject = decision.Template,
			Auto = true,
			StarMultiplier = decision.Extras?.StarMultiplier,
			Modifiers = ((lootModifiers == null) ? null : new LootModifiers
			{
				DropRate = lootModifiers.DropRate,
				BonusDrops = lootModifiers.BonusDrops,
				RarityShift = lootModifiers.RarityShift
			})
		};
	}

	private static bool SameStub(LootTable a, LootTable b)
	{
		if (a.RefObject == b.RefObject && a.StarMultiplier == b.StarMultiplier && a.StarScaling == null && a.Modifiers?.DropRate == b.Modifiers?.DropRate && a.Modifiers?.BonusDrops == b.Modifiers?.BonusDrops && a.Modifiers?.RarityShift == b.Modifiers?.RarityShift)
		{
			if (a.LeveledLoot != null)
			{
				return a.LeveledLoot.Count == 0;
			}
			return true;
		}
		return false;
	}

	public static string FormatReport(IEnumerable<CreatureDecision> decisions, MergeResult? merge, string header)
	{
		StringBuilder stringBuilder = new StringBuilder();
		stringBuilder.AppendLine(header);
		if (merge.HasValue)
		{
			MergeResult valueOrDefault = merge.GetValueOrDefault();
			stringBuilder.AppendLine($"Added {valueOrDefault.Added.Count}, updated {valueOrDefault.Updated.Count}, removed {valueOrDefault.Removed.Count} generated entries.");
			if (valueOrDefault.Removed.Count > 0)
			{
				stringBuilder.AppendLine("Removed: " + string.Join(", ", valueOrDefault.Removed));
			}
		}
		stringBuilder.AppendLine();
		stringBuilder.AppendLine("Creature | HP | Faction | Biome (evidence) | HP ratio | Class | Template | Result");
		foreach (CreatureDecision item in decisions.OrderBy((CreatureDecision d) => d.Action).ThenBy((CreatureDecision d) => d.Biome ?? "~", StringComparer.OrdinalIgnoreCase).ThenBy((CreatureDecision d) => d.Facts.Health)
			.ThenBy((CreatureDecision d) => d.Name, StringComparer.Ordinal))
		{
			bool flag = item.Action == CreatureAction.Assign || item.Action == CreatureAction.NoTemplate || (item.Action == CreatureAction.OwnTable && item.Template != null);
			stringBuilder.Append(item.Name).Append(" | ").Append(item.Facts.Health.ToString("0", CultureInfo.InvariantCulture))
				.Append(" | ")
				.Append(item.Facts.Faction ?? "-")
				.Append(" | ")
				.Append((item.Biome != null) ? (item.Biome + " (" + item.BiomeSource + ")") : "-")
				.Append(" | ")
				.Append(flag ? item.HealthRatio.ToString("0.##", CultureInfo.InvariantCulture) : "-")
				.Append(" | ")
				.Append(flag ? item.Class.ToString() : "-")
				.Append(" | ")
				.Append(item.Template ?? "-")
				.Append(" | ")
				.Append(item.Action)
				.Append((item.Reason != null) ? (": " + item.Reason) : "")
				.AppendLine();
		}
		return stringBuilder.ToString();
	}
}
