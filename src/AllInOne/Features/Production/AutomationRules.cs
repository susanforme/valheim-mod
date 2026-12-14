// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace AllInOne;

internal enum AutomationAction
{
	Input,
	Fuel,
	Output
}

internal static class AutomationRules
{
	private sealed class Station
	{
		internal GameObject Prefab;

		internal string Label;

		internal bool Input;

		internal bool Fuel;

		internal bool Output;
	}

	private static readonly List<Station> Stations = new List<Station>();

	private static ZNetScene _scene;

	private static readonly string[] Raw = new string[3];

	private static readonly HashSet<string>[] Off = new HashSet<string>[3];

	private static ConfigEntry<string> Entry(AutomationAction action)
	{
		return action switch
		{
			AutomationAction.Fuel => AllInOnePlugin.AutomationNoFuel,
			AutomationAction.Input => AllInOnePlugin.AutomationNoInput,
			_ => AllInOnePlugin.AutomationNoOutput,
		};
	}

	private static HashSet<string> Disabled(AutomationAction action)
	{
		ConfigEntry<string> configEntry = Entry(action);
		string text = ((configEntry == null) ? "" : configEntry.Value);
		if (Off[(int)action] == null || Raw[(int)action] != text)
		{
			Raw[(int)action] = text;
			Off[(int)action] = FeaturePolicy.ReadSet(text);
		}
		return Off[(int)action];
	}

	internal static bool Allows(Component station, AutomationAction action)
	{
		if (station != null)
		{
			return !Disabled(action).Contains(ChestSizes.Key(station.gameObject));
		}
		return false;
	}

	private static void Choice(Station station, AutomationAction action, bool supported, string label)
	{
		if (!supported)
		{
			return;
		}
		HashSet<string> hashSet = Disabled(action);
		bool num = !hashSet.Contains(station.Prefab.name);
		bool flag = GUILayout.Toggle(num, label, ConfigWindow.ToggleStyle);
		if (num != flag)
		{
			if (flag)
			{
				hashSet.Remove(station.Prefab.name);
			}
			else
			{
				hashSet.Add(station.Prefab.name);
			}
			Entry(action).Value = FeaturePolicy.WriteSet(hashSet);
		}
	}

	internal static void Draw()
	{
		if (ZNetScene.instance == null)
		{
			GUILayout.Label(Loc.T("auto_pin_choose_world", "Load into a world to see the list."), ConfigWindow.DescStyle);
			return;
		}
		if (_scene != ZNetScene.instance)
		{
			_scene = ZNetScene.instance;
			Stations.Clear();
			foreach (GameObject prefab in _scene.m_prefabs)
			{
				if (!(prefab == null))
				{
					Smelter component = prefab.GetComponent<Smelter>();
					CookingStation component2 = prefab.GetComponent<CookingStation>();
					Fermenter component3 = prefab.GetComponent<Fermenter>();
					Beehive component4 = prefab.GetComponent<Beehive>();
					Fireplace component5 = prefab.GetComponent<Fireplace>();
					SapCollector component6 = prefab.GetComponent<SapCollector>();
					if (!(component == null) || !(component2 == null) || !(component3 == null) || !(component4 == null) || !(component5 == null) || !(component6 == null))
					{
						Stations.Add(new Station
						{
							Prefab = prefab,
							Label = ((component != null) ? component.m_name : ((component2 != null) ? component2.m_name : ((component3 != null) ? component3.m_name : ((component4 != null) ? component4.m_name : ((component6 != null) ? component6.m_name : component5.m_name))))),
							Input = ((component != null && component.m_maxOre > 0) || (component2 != null && !component2.m_recordCrafter) || component3 != null),
							Fuel = ((component != null && component.m_maxFuel > 0) || (component2 != null && component2.m_useFuel) || (component5 != null && component5.m_canRefill && !component5.m_infiniteFuel)),
							Output = (component != null || (component2 != null && !component2.m_recordCrafter) || component3 != null || component4 != null || component6 != null)
						});
					}
				}
			}
			Stations.Sort((Station a, Station b) => string.Compare(a.Prefab.name, b.Prefab.name, StringComparison.Ordinal));
		}
		foreach (Station station in Stations)
		{
			string text = (string.IsNullOrEmpty(station.Label) ? station.Prefab.name : station.Label);
			GUILayout.Label((Localization.instance != null) ? Localization.instance.Localize(text) : text, ConfigWindow.LabelStyle);
			GUILayout.BeginHorizontal();
			Choice(station, AutomationAction.Input, station.Input, Loc.T("station_input", "Load"));
			Choice(station, AutomationAction.Fuel, station.Fuel, Loc.T("station_fuel", "Fuel"));
			Choice(station, AutomationAction.Output, station.Output, Loc.T("station_output", "Collect"));
			GUILayout.EndHorizontal();
		}
	}
}
