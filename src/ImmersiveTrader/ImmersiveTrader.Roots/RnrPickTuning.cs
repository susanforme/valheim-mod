using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrPickTuning : MonoBehaviour
{
	public string Kind;

	private void Awake()
	{
		Pickable component = GetComponent<Pickable>();
		if ((bool)component && RootsModule.FlowersPerPick != null)
		{
			switch (Kind)
			{
			case "flower":
				component.m_amount = RootsModule.FlowersPerPick.Value;
				component.m_respawnTimeMinutes = RootsModule.FlowerRegrowMinutes.Value;
				break;
			case "oyster":
				component.m_respawnTimeMinutes = RootsModule.OysterRegrowMinutes.Value;
				break;
			case "rosemary":
				component.m_respawnTimeMinutes = RootsModule.RosemaryRegrowMinutes.Value;
				break;
			}
		}
	}

	private void Start()
	{
		Pickable component = GetComponent<Pickable>();
		if ((bool)component)
		{
			component.CancelInvoke("UpdateRespawn");
			component.InvokeRepeating("UpdateRespawn", Random.Range(0.2f, 1f), 1f);
		}
	}
}
