// Based on Unbound v41 by leka2002 (https://www.nexusmods.com/valheim/mods/3702).
using System.Collections.Generic;
using HarmonyLib;

namespace AllInOne;

internal static class EquipWhileRunning
{
	private static AccessTools.FieldRef<Player, List<Player.MinorActionData>> _queueRef;

	private static readonly List<Player.MinorActionData> Saved = new List<Player.MinorActionData>();

	internal static bool Enabled
	{
		get
		{
			if (!EquipOn)
			{
				return ReloadOn;
			}
			return true;
		}
	}

	private static bool EquipOn
	{
		get
		{
			if (AllInOnePlugin.EquipWhileRunning != null)
			{
				return AllInOnePlugin.EquipWhileRunning.Value;
			}
			return false;
		}
	}

	private static bool ReloadOn
	{
		get
		{
			if (AllInOnePlugin.ReloadWhileRunning != null)
			{
				return AllInOnePlugin.ReloadWhileRunning.Value;
			}
			return false;
		}
	}

	private static List<Player.MinorActionData> Queue(Player player)
	{
		if (_queueRef == null)
		{
			_queueRef = AccessTools.FieldRefAccess<Player, List<Player.MinorActionData>>("m_actionQueue");
		}
		if (_queueRef != null)
		{
			return _queueRef(player);
		}
		return null;
	}

	private static bool IsEquipAction(Player.MinorActionData action)
	{
		if (action == null)
		{
			return false;
		}
		if (action.m_type == Player.MinorActionData.ActionType.Reload)
		{
			return ReloadOn;
		}
		if (EquipOn)
		{
			if (action.m_type != Player.MinorActionData.ActionType.Equip)
			{
				return action.m_type == Player.MinorActionData.ActionType.Unequip;
			}
			return true;
		}
		return false;
	}

	internal static void Remember(Player player)
	{
		Saved.Clear();
		if (!Enabled || (object)player != Player.m_localPlayer)
		{
			return;
		}
		List<Player.MinorActionData> list = Queue(player);
		if (list == null || list.Count == 0)
		{
			return;
		}
		for (int i = 0; i < list.Count; i++)
		{
			if (IsEquipAction(list[i]))
			{
				Saved.Add(list[i]);
			}
		}
	}

	internal static void Restore(Player player)
	{
		if (Saved.Count == 0)
		{
			return;
		}
		List<Player.MinorActionData> list = Queue(player);
		if (list == null)
		{
			Saved.Clear();
			return;
		}
		if (list.Count > 0)
		{
			Saved.Clear();
			return;
		}
		for (int i = 0; i < Saved.Count; i++)
		{
			list.Add(Saved[i]);
		}
		Saved.Clear();
	}
}

[HarmonyPatch(typeof(Player), "CheckRun")]
internal static class Patch_Player_CheckRun
{
	private static void Prefix(Player __instance)
	{
		EquipWhileRunning.Remember(__instance);
	}

	private static void Postfix(Player __instance)
	{
		EquipWhileRunning.Restore(__instance);
	}
}
