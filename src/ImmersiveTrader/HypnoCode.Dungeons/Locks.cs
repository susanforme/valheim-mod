using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Dungeons;

internal static class Locks
{
	internal static void Make(Transform root, RoomState state, Dictionary<string, Mover> movers, string moverId, string item, string name, bool toggle = false, Vector3? hotspot = null)
	{
		string[] array = moverId.Split('|');
		if (!movers.TryGetValue(array[0], out var door))
		{
			Host.Log.LogWarning("IT dung lock: no mover " + moverId);
			return;
		}
		List<Mover> companions = new List<Mover>();
		for (int i = 1; i < array.Length; i++)
		{
			if (movers.TryGetValue(array[i], out var value))
			{
				companions.Add(value);
			}
		}
		Func<string> text = () =>
		{
			if (door.IsOpen)
			{
				if (!toggle)
				{
					return "";
				}
				return Host.F("Close {0}", Host.T(name));
			}
			if (item.Length == 0)
			{
				return Host.F("Open {0}", Host.T(name));
			}
			return (Use.Carried(Player.m_localPlayer, item) == null) ? Host.F("Unlock {0} (needs a key)", Host.T(name)) : Host.F("Unlock {0}", Host.T(name));
		};
		Func<Humanoid, bool> onUse = (Humanoid user) =>
		{
			if (door.IsOpen)
			{
				if (!toggle)
				{
					return false;
				}
				door.SetOpen(open: false);
				foreach (Mover item2 in companions)
				{
					item2.SetOpen(open: false);
				}
				return true;
			}
			if (item.Length > 0)
			{
				ItemDrop.ItemData itemData = Use.Carried(user, item);
				if (itemData == null)
				{
					user.Message(MessageHud.MessageType.Center, Host.T("It is locked. You need a key."));
					return true;
				}
				user.GetInventory().RemoveOneItem(itemData);
				user.Message(MessageHud.MessageType.Center, Host.T("The key turns."));
			}
			door.SetOpen(open: true, door.AwayFrom(user.transform.position));
			foreach (Mover item3 in companions)
			{
				item3.SetOpen(open: true, item3.AwayFrom(user.transform.position));
			}
			return true;
		};
		Use.On(door.gameObject, name, text, onUse);
		if (hotspot.HasValue)
		{
			Use.Make(root, name, hotspot.Value, new Vector3(2.4f, 2.8f, 2.4f), text, onUse);
		}
	}
}
