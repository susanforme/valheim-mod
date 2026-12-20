using UnityEngine;

namespace EpicLoot;

public class PendingChestLootDriver : MonoBehaviour
{
	private static PendingChestLootDriver _instance;

	public static void Ensure()
	{
		if (!(_instance != null))
		{
			GameObject gameObject = new GameObject("EpicLoot_PendingChestLootDriver");
			Object.DontDestroyOnLoad(gameObject);
			_instance = gameObject.AddComponent<PendingChestLootDriver>();
		}
	}

	public void LateUpdate()
	{
		PendingChestLoot.PumpDeferredRolls();
		PendingChestLoot.SweepUnloaded();
	}
}
