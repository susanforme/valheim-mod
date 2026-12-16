using UnityEngine;

namespace ImmersiveTrader.Quests;

internal sealed class QuestMarker : MonoBehaviour
{
	internal GameObject Vfx;

	internal Beacon Wish;

	private void Awake()
	{
		QuestMarkers.All.Add(this);
	}

	private void OnDestroy()
	{
		QuestMarkers.All.Remove(this);
	}

	internal void Stop()
	{
		if ((bool)Vfx)
		{
			Object.Destroy(Vfx);
		}
		if ((bool)Wish)
		{
			Object.Destroy(Wish);
		}
		Object.Destroy(this);
	}
}
