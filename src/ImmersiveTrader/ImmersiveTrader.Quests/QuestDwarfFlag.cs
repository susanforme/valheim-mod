using System.Collections;
using HarmonyLib;
using UnityEngine;

namespace ImmersiveTrader.Quests;

internal static class QuestDwarfFlag
{
	internal const string Key = "it_dwarf";

	internal static bool Is(Component c)
	{
		ZNetView zNetView = ((c != null) ? c.GetComponent<ZNetView>() : null);
		ZDO zDO = ((zNetView != null) ? zNetView.GetZDO() : null);
		if (zDO != null)
		{
			return !string.IsNullOrEmpty(zDO.GetString("it_dwarf"));
		}
		return false;
	}

	internal static GameObject Find(string key, Vector3 near)
	{
		if (ZNetScene.instance == null)
		{
			return null;
		}
		if (!(AccessTools.Field(typeof(ZNetScene), "m_instances").GetValue(ZNetScene.instance) is IDictionary dictionary))
		{
			return null;
		}
		foreach (object value in dictionary.Values)
		{
			ZNetView zNetView = value as ZNetView;
			if ((bool)zNetView && zNetView.IsValid() && !(zNetView.GetZDO().GetString("it_dwarf") != key))
			{
				Vector3 vector = zNetView.transform.position - near;
				vector.y = 0f;
				if (vector.magnitude <= 40f)
				{
					return zNetView.gameObject;
				}
			}
		}
		return null;
	}
}
