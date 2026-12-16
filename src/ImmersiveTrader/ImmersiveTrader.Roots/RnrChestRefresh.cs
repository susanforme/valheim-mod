using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrChestRefresh : MonoBehaviour
{
	private Container chest;

	private void Awake()
	{
		chest = GetComponent<Container>();
		InvokeRepeating("Check", Random.Range(4f, 8f), 10f);
	}

	private void Check()
	{
		WorldRefresh.Chest(chest);
	}
}
