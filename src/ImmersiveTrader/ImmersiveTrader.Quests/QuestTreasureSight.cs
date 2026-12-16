using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestTreasureSight : MonoBehaviour
{
	private float next;

	private bool hidden;

	internal static bool Others(GameObject go)
	{
		Player localPlayer = Player.m_localPlayer;
		if (!localPlayer || !go)
		{
			return false;
		}
		long num = QuestMarkers.OwnerOf(go);
		if (num != 0L)
		{
			return num != localPlayer.GetPlayerID();
		}
		return false;
	}

	private void LateUpdate()
	{
		if (Time.time < next)
		{
			return;
		}
		next = Time.time + 0.25f;
		bool flag = Others(gameObject);
		if (flag || hidden)
		{
			hidden = flag;
			QuestMarker component = GetComponent<QuestMarker>();
			if (flag && (bool)component)
			{
				component.Stop();
			}
			Renderer[] componentsInChildren = GetComponentsInChildren<Renderer>(includeInactive: true);
			for (int i = 0; i < componentsInChildren.Length; i++)
			{
				componentsInChildren[i].forceRenderingOff = flag;
			}
			Light[] componentsInChildren2 = GetComponentsInChildren<Light>(includeInactive: true);
			for (int i = 0; i < componentsInChildren2.Length; i++)
			{
				componentsInChildren2[i].enabled = !flag;
			}
			ItemDrop component2 = GetComponent<ItemDrop>();
			if ((bool)component2)
			{
				component2.m_autoPickup = !flag;
			}
		}
	}
}
