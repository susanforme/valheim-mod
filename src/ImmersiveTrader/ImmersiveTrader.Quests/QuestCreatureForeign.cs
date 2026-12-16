using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestCreatureForeign
{
	private static readonly HashSet<string> told = new HashSet<string>();

	internal static void Report(GameObject prefab, GameObject made, string creature)
	{
		try
		{
			Dictionary<Type, int> dictionary = new Dictionary<Type, int>();
			Component[] componentsInChildren = prefab.GetComponentsInChildren<Component>(includeInactive: true);
			foreach (Component component in componentsInChildren)
			{
				if (!(component == null))
				{
					Type type = component.GetType();
					dictionary[type] = ((!dictionary.TryGetValue(type, out var value)) ? 1 : (value + 1));
				}
			}
			Dictionary<Type, int> dictionary2 = new Dictionary<Type, int>();
			componentsInChildren = made.GetComponentsInChildren<Component>(includeInactive: true);
			foreach (Component component2 in componentsInChildren)
			{
				if (!(component2 == null))
				{
					Type type2 = component2.GetType();
					dictionary2[type2] = ((!dictionary2.TryGetValue(type2, out var value2)) ? 1 : (value2 + 1));
				}
			}
			List<string> list = new List<string>();
			bool flag = false;
			foreach (KeyValuePair<Type, int> item in dictionary2)
			{
				dictionary.TryGetValue(item.Key, out var value3);
				if (item.Value <= value3)
				{
					continue;
				}
				Assembly assembly = item.Key.Assembly;
				string text = assembly.GetName().Name ?? "";
				if (!(assembly == typeof(Plugin).Assembly) && !text.StartsWith("UnityEngine", StringComparison.Ordinal) && !text.StartsWith("Unity.", StringComparison.Ordinal))
				{
					string text2 = WorldCheck.PluginOf(item.Key);
					if (text2 == null)
					{
						flag = true;
					}
					list.Add(item.Key.Name + ((item.Value - value3 > 1) ? (" x" + (item.Value - value3)) : "") + " (" + ((text2 != null) ? ("from " + text2) : "the game's own component, put there by another mod") + ")");
				}
			}
			if (list.Count != 0)
			{
				string text3 = "the " + creature + " made for a quest has components that the game's " + creature + " does not have: " + string.Join(", ", list) + (flag ? WorldCheck.PatchedBy((typeof(Character), "Awake"), (typeof(Humanoid), "Awake"), (typeof(MonsterAI), "Awake")) : "") + ". They are not ours; they are taken off him";
				if (told.Add(text3))
				{
					WorldCheck.Finding(text3);
				}
			}
		}
		catch (Exception)
		{
		}
	}
}
