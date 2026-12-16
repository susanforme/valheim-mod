using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestDwarfOwn
{
	internal static void Strip(GameObject dwarf)
	{
		if (dwarf == null)
		{
			return;
		}
		List<string> list = new List<string>();
		Component[] componentsInChildren = dwarf.GetComponentsInChildren<Component>(includeInactive: true);
		foreach (Component component in componentsInChildren)
		{
			try
			{
				if (!(component == null) && !(component is Transform) && !(component is Character))
				{
					Type type = component.GetType();
					Assembly assembly = type.Assembly;
					if (!(assembly == typeof(ImmersiveTrader.Plugin).Assembly) && (WorldCheck.PluginOf(type) != null || component is Trader || component is Tameable || (component is Interactable && assembly != typeof(Character).Assembly)))
					{
						UnityEngine.Object.DestroyImmediate(component);
						list.Add(type.Name);
					}
				}
			}
			catch (Exception ex)
			{
				ImmersiveTrader.Plugin.Log.LogInfo("Quest dwarf: a component could not be taken off: " + ex.Message);
			}
		}
		if (list.Count > 0)
		{
			ImmersiveTrader.Plugin.Log.LogInfo("Quest dwarf '" + dwarf.name + "': taken off him: " + string.Join(", ", list) + ".");
		}
	}
}
