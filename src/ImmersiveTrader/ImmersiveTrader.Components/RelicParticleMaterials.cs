using System.Collections.Generic;
using UnityEngine;

namespace ImmersiveTrader.Components;

internal sealed class RelicParticleMaterials : MonoBehaviour
{
	internal readonly List<Material> All = new List<Material>();

	private void OnDestroy()
	{
		foreach (Material item in All)
		{
			if ((bool)item)
			{
				if (Application.isPlaying)
				{
					Object.Destroy(item);
				}
				else
				{
					Object.DestroyImmediate(item);
				}
			}
		}
	}
}
