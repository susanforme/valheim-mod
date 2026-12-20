using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using Jotunn.Managers;
using UnityEngine;

namespace Common;

internal static class ItemConfigDrawer
{
	private static readonly Dictionary<string, bool> Expanded = new Dictionary<string, bool>();

	private static readonly Dictionary<object, List<string[]>> RecipeRows = new Dictionary<object, List<string[]>>();

	private static int _order = 0;

	private static readonly KeyValuePair<string, ItemStat[]>[] StatGroups = new KeyValuePair<string, ItemStat[]>[5]
	{
		new KeyValuePair<string, ItemStat[]>("Damage", new ItemStat[20]
		{
			ItemStat.slash,
			ItemStat.slash_per_level,
			ItemStat.blunt,
			ItemStat.blunt_per_level,
			ItemStat.pierce,
			ItemStat.pierce_per_level,
			ItemStat.fire,
			ItemStat.fire_per_level,
			ItemStat.lightning,
			ItemStat.lightning_per_level,
			ItemStat.frost,
			ItemStat.frost_per_level,
			ItemStat.poison,
			ItemStat.poison_per_level,
			ItemStat.spirit,
			ItemStat.spirit_per_level,
			ItemStat.pickaxe,
			ItemStat.pickaxe_per_level,
			ItemStat.chop,
			ItemStat.chop_per_level
		}),
		new KeyValuePair<string, ItemStat[]>("Combat", new ItemStat[20]
		{
			ItemStat.attack_force,
			ItemStat.primary_attack_force_multiply,
			ItemStat.secondary_attack_force_multiply,
			ItemStat.primary_attack_stamina,
			ItemStat.primary_attack_eitr,
			ItemStat.primary_attack_flat_health_cost,
			ItemStat.primary_attack_percent_health_cost,
			ItemStat.primary_attack_health_returned,
			ItemStat.primary_attack_damage_bonus_per_missing_hp,
			ItemStat.primary_attack_projectile_count,
			ItemStat.secondary_attack_stamina,
			ItemStat.secondary_attack_eitr,
			ItemStat.secondary_attack_flat_health_cost,
			ItemStat.secondary_attack_percent_health_cost,
			ItemStat.projectile_velocity,
			ItemStat.projectile_accuracy_max,
			ItemStat.bow_draw_speed,
			ItemStat.crossbow_reload_speed,
			ItemStat.crossbow_reload_stamina_drain,
			ItemStat.draw_stamina_drain
		}),
		new KeyValuePair<string, ItemStat[]>("Defense", new ItemStat[5]
		{
			ItemStat.block_armor,
			ItemStat.block_armor_per_level,
			ItemStat.parry,
			ItemStat.block_force,
			ItemStat.block_force_per_level
		}),
		new KeyValuePair<string, ItemStat[]>("Item", new ItemStat[6]
		{
			ItemStat.durability,
			ItemStat.durability_per_level,
			ItemStat.max_item_level,
			ItemStat.tool_level,
			ItemStat.movement_speed,
			ItemStat.amount
		}),
		new KeyValuePair<string, ItemStat[]>("Food", new ItemStat[5]
		{
			ItemStat.food_health,
			ItemStat.food_stamina,
			ItemStat.food_eitr,
			ItemStat.food_regen,
			ItemStat.food_duration
		})
	};

	internal static void Attach(ItemDefinition itemdef)
	{
		ConfigDrawHelpers.Hide(itemdef.StationLVLCfg);
		ConfigDrawHelpers.Hide(itemdef.CraftAmountCfg);
		ConfigDrawHelpers.Hide(itemdef.CraftedAtCfg);
		ConfigDrawHelpers.Hide(itemdef.Recipe.RecipeConfig);
		if (itemdef.ModifableStats != null)
		{
			foreach (ItemStatConfig value in itemdef.ModifableStats.Values)
			{
				if (value.Cfg != null)
				{
					ConfigDrawHelpers.Hide(value.Cfg);
				}
				if (value.CfgInt != null)
				{
					ConfigDrawHelpers.Hide(value.CfgInt);
				}
			}
		}
		if (itemdef.DamageMods != null)
		{
			foreach (HitCustomDamageMod value2 in itemdef.DamageMods.Values)
			{
				if (value2.DmgModCfg != null)
				{
					ConfigDrawHelpers.Hide(value2.DmgModCfg);
				}
			}
		}
		ConfigurationManagerAttributes attributes = ConfigDrawHelpers.GetAttributes(itemdef.CraftableCfg);
		if (attributes != null)
		{
			attributes.CustomDrawer = (ConfigEntryBase _) =>
			{
				Draw(itemdef);
			};
			attributes.HideSettingName = true;
			attributes.HideDefaultButton = true;
			attributes.Category = itemdef.Category.ToString();
			attributes.Order = _order--;
		}
	}

	private static void Draw(ItemDefinition itemdef)
	{
		ConfigDrawHelpers.EnsureStyles();
		GUILayout.BeginVertical(GUI.skin.box);
		bool flag = Expanded.TryGetValue(itemdef.DisplayName, out var value) & value;
		if (GUILayout.Button((flag ? "▾ " : "▸ ") + EpicText.Display(itemdef.Name), ConfigDrawHelpers.HeaderButton))
		{
			flag = !flag;
			Expanded[itemdef.DisplayName] = flag;
		}
		if (flag)
		{
			int num;
			if (SynchronizationManager.Instance != null)
			{
				num = (SynchronizationManager.Instance.PlayerIsAdmin ? 1 : 0);
				if (num == 0)
				{
					GUILayout.Label(EpicText.Display("Server-controlled – admin only."), ConfigDrawHelpers.Dim);
				}
			}
			else
			{
				num = 1;
			}
			bool enabled = GUI.enabled;
			GUI.enabled = (byte)num != 0;
			ConfigDrawHelpers.GroupHeader("Crafting");
			ConfigDrawHelpers.DrawBool("Craftable", itemdef.CraftableCfg);
			ConfigDrawHelpers.DrawString("Crafted at", itemdef.CraftedAtCfg);
			ConfigDrawHelpers.DrawInt("Station level", itemdef.StationLVLCfg);
			ConfigDrawHelpers.DrawInt("Craft amount", itemdef.CraftAmountCfg);
			DrawRecipeEditor(itemdef);
			HashSet<ItemStat> drawn = new HashSet<ItemStat>();
			KeyValuePair<string, ItemStat[]>[] statGroups = StatGroups;
			for (int i = 0; i < statGroups.Length; i++)
			{
				KeyValuePair<string, ItemStat[]> keyValuePair = statGroups[i];
				List<ItemStat> list = keyValuePair.Value.Where((ItemStat s) => IsConfigurable(itemdef, s)).ToList();
				bool flag2 = keyValuePair.Key == "Damage" && itemdef.DamageMods != null && itemdef.DamageMods.Count > 0;
				if (list.Count == 0 && !flag2)
				{
					continue;
				}
				ConfigDrawHelpers.GroupHeader(keyValuePair.Key);
				foreach (ItemStat item in list)
				{
					DrawStat(itemdef, item);
					drawn.Add(item);
				}
				if (!flag2)
				{
					continue;
				}
				foreach (KeyValuePair<HitData.DamageType, HitCustomDamageMod> damageMod in itemdef.DamageMods)
				{
					if (damageMod.Value.Configurable && damageMod.Value.DmgModCfg != null)
					{
						ConfigDrawHelpers.DrawChoice(damageMod.Key.ToString() + " resistance", damageMod.Value.DmgModCfg);
					}
				}
			}
			if (itemdef.ModifableStats != null)
			{
				List<ItemStat> list2 = itemdef.ModifableStats.Keys.Where((ItemStat s) => !drawn.Contains(s) && IsConfigurable(itemdef, s)).ToList();
				if (list2.Count > 0)
				{
					ConfigDrawHelpers.GroupHeader("Other");
					foreach (ItemStat item2 in list2)
					{
						DrawStat(itemdef, item2);
					}
				}
			}
			GUI.enabled = enabled;
		}
		GUILayout.EndVertical();
	}

	private static bool IsConfigurable(ItemDefinition itemdef, ItemStat s)
	{
		if (itemdef.ModifableStats != null && itemdef.ModifableStats.TryGetValue(s, out var value))
		{
			return value.Configurable;
		}
		return false;
	}

	private static void DrawStat(ItemDefinition itemdef, ItemStat s)
	{
		ItemStatConfig itemStatConfig = itemdef.ModifableStats[s];
		string label = s.ToString().Replace('_', ' ');
		if (itemStatConfig.IsInt)
		{
			ConfigDrawHelpers.DrawInt(label, itemStatConfig.CfgInt);
		}
		else
		{
			ConfigDrawHelpers.DrawFloat(label, itemStatConfig.Cfg);
		}
	}

	private static void DrawRecipeEditor(ItemDefinition itemdef)
	{
		ConfigEntry<string> recipeConfig = itemdef.Recipe.RecipeConfig;
		ConfigDrawHelpers.GroupHeader("Recipe");
		if (!RecipeRows.TryGetValue(recipeConfig, out var value))
		{
			value = ParseCsv(recipeConfig.Value, 3);
			RecipeRows[recipeConfig] = value;
		}
		GUILayout.BeginHorizontal();
		GUILayout.Label(EpicText.Display("Resource (prefab)"), GUILayout.Width(200f));
		GUILayout.Label(EpicText.Display("Amount"), GUILayout.Width(60f));
		GUILayout.Label(EpicText.Display("Per level"), GUILayout.Width(70f));
		GUILayout.EndHorizontal();
		for (int i = 0; i < value.Count; i++)
		{
			string[] array = value[i];
			GUILayout.BeginHorizontal();
			array[0] = GUILayout.TextField(array[0] ?? "", GUILayout.Width(200f));
			array[1] = DigitsOnly(GUILayout.TextField(array[1] ?? "", GUILayout.Width(60f)));
			array[2] = DigitsOnly(GUILayout.TextField(array[2] ?? "", GUILayout.Width(70f)));
			bool flag = GUILayout.Button("✕", GUILayout.Width(26f));
			GUILayout.EndHorizontal();
			if (flag)
			{
				value.RemoveAt(i);
				i--;
			}
		}
		GUILayout.BeginHorizontal();
		if (GUILayout.Button(EpicText.Display("Add resource"), GUILayout.Width(120f)))
		{
			value.Add(new string[3] { "", "1", "0" });
		}
		if (GUILayout.Button(EpicText.Display("Apply"), GUILayout.Width(80f)))
		{
			recipeConfig.Value = SerializeCsv(value);
		}
		if (GUILayout.Button(EpicText.Display("Reload"), GUILayout.Width(80f)))
		{
			RecipeRows[recipeConfig] = ParseCsv(recipeConfig.Value, 3);
		}
		GUILayout.EndHorizontal();
		GUILayout.Label(EpicText.Display("Applied: ") + recipeConfig.Value, ConfigDrawHelpers.Dim);
	}

	internal static List<string[]> ParseCsv(string csv, int cols)
	{
		List<string[]> list = new List<string[]>();
		string[] array = (csv ?? "").Split(new char[1] { '|' });
		foreach (string text in array)
		{
			if (!string.IsNullOrEmpty(text) && text.Trim().Length != 0)
			{
				string[] array2 = text.Split(new char[1] { ',' });
				string[] array3 = new string[cols];
				for (int j = 0; j < cols; j++)
				{
					array3[j] = ((j < array2.Length) ? array2[j] : "");
				}
				list.Add(array3);
			}
		}
		return list;
	}

	internal static string SerializeCsv(List<string[]> rows)
	{
		return string.Join("|", (from r in rows
			where !string.IsNullOrEmpty(r[0]) && r[0].Trim().Length > 0
			select string.Join(",", r)).ToArray());
	}

	internal static string DigitsOnly(string s)
	{
		return new string((s ?? "").Where((char ch) => char.IsDigit(ch) || ch == '-').ToArray());
	}
}
