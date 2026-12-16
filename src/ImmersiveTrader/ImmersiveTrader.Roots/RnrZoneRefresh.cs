using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrZoneRefresh : MonoBehaviour
{
	private ZNetView view;

	private void Awake()
	{
		view = GetComponent<ZNetView>();
		InvokeRepeating("Check", Random.Range(6f, 11f), 5f);
	}

	private void Check()
	{
		WorldRefresh.Zone(view, transform.position);
	}
}
