using Jotunn.Entities;
using UnityEngine;

namespace AllInOne.TerrainTools;

public class RemoveForestry : ConsoleCommand
{
	public override string Name => "remove_forestry";

	public override string Help => Loc.T("hoe.forestry", LandscapeSettings.forestRadius.Value);

	public override void Run(string[] args)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer) return;
		var centre = localPlayer.transform.position;
		var radius = LandscapeSettings.forestRadius.Value;
		HoeAuthority.Run(HoeAuthority.Operation.Forestry, centre, radius, () =>
		{
			if (!Clear(centre, radius, flat: false)) localPlayer.Message(MessageHud.MessageType.Center, "$msg_privatezone");
		});
	}

	internal static bool Clear(Vector3 center, float radius, bool flat)
	{
		bool flag = false;
		TreeBase[] array = Object.FindObjectsByType<TreeBase>(FindObjectsSortMode.None);
		foreach (TreeBase treeBase in array)
		{
			if (InRange(treeBase.transform.position, center, radius, flat))
			{
				flag |= !RemovePieces.DestroyOwned(treeBase.GetComponent<ZNetView>());
			}
		}
		Destructible[] array2 = Object.FindObjectsByType<Destructible>(FindObjectsSortMode.None);
		foreach (Destructible destructible in array2)
		{
			if ((destructible.m_destructibleType == DestructibleType.Tree || destructible.m_destructibleType == DestructibleType.Default) && InRange(destructible.gameObject, center, radius, flat))
			{
				flag |= !RemovePieces.DestroyOwned(destructible.GetComponent<ZNetView>());
			}
		}
		MineRock5[] array3 = Object.FindObjectsByType<MineRock5>(FindObjectsSortMode.None);
		foreach (MineRock5 mineRock in array3)
		{
			if (InRange(mineRock.gameObject, center, radius, flat))
			{
				flag |= !RemovePieces.DestroyOwned(mineRock.GetComponent<ZNetView>());
			}
		}
		MineRock[] array4 = Object.FindObjectsByType<MineRock>(FindObjectsSortMode.None);
		foreach (MineRock mineRock2 in array4)
		{
			if (InRange(mineRock2.gameObject, center, radius, flat))
			{
				flag |= !RemovePieces.DestroyOwned(mineRock2.GetComponent<ZNetView>());
			}
		}
		Pickable[] array5 = Object.FindObjectsByType<Pickable>(FindObjectsSortMode.None);
		foreach (Pickable pickable in array5)
		{
			if (InRange(pickable.transform.position, center, radius, flat))
			{
				flag |= !RemovePieces.DestroyOwned(pickable.GetComponent<ZNetView>());
			}
		}
		flag |= !PebbleClear.Clear(center, radius);
		return !flag;
	}

	private static bool InRange(Vector3 position, Vector3 center, float radius, bool flat)
	{
		if (flat)
		{
			position.y = center.y;
		}
		return Vector3.Distance(position, center) < radius;
	}

	private static bool InRange(GameObject go, Vector3 center, float radius, bool flat)
	{
		if (InRange(go.transform.position, center, radius, flat))
		{
			return true;
		}
		Collider[] componentsInChildren = go.GetComponentsInChildren<Collider>();
		foreach (Collider collider in componentsInChildren)
		{
			if (!collider.isTrigger)
			{
				Bounds bounds = collider.bounds;
				Vector3 point = center;
				if (flat)
				{
					point.y = bounds.center.y;
				}
				if (InRange(bounds.ClosestPoint(point), center, radius, flat))
				{
					return true;
				}
			}
		}
		return false;
	}
}
