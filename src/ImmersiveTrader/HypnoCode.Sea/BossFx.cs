using System;
using HypnoCode.Dungeons;
using UnityEngine;

namespace HypnoCode.Sea;

public sealed class BossFx : MonoBehaviour
{
	private void Start()
	{
		Character component = GetComponent<Character>();
		if (component == null)
		{
			return;
		}
		string prefabName = Utils.GetPrefabName(gameObject);
		int num = prefabName.IndexOf("Boss", StringComparison.Ordinal);
		string[] names = ((num >= 0 && num + 4 < prefabName.Length) ? prefabName[num + 4] : '3') switch
		{
			'2' => new string[2] { "bluntward", "pathfinder" },
			'4' => new string[3] { "frostward", "frost", "pathfinder" },
			'5' => new string[3] { "lightningward", "storm", "pathfinder" },
			'6' => new string[3] { "spiritward", "spirit", "pathfinder" },
			'7' => new string[3] { "fireward", "embers", "pathfinder" },
			_ => new string[3] { "poisonward", "venom", "pathfinder" },
		};
		try
		{
			ScrollFx.AttachTo(component, names, 1f);
		}
		catch (Exception ex)
		{
			SeaLog.Warn("boss effects of " + prefabName + ": " + ex.Message);
		}
	}
}
