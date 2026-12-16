using UnityEngine;

namespace ImmersiveTrader.Roots;

public sealed class RnrGardenStages : MonoBehaviour
{
	public GameObject Trimmed;

	public GameObject Grown;

	private void Update()
	{
		if ((bool)Trimmed && (bool)Grown)
		{
			Trimmed.SetActive(!Grown.activeSelf);
		}
	}
}
