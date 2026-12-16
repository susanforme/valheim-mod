using System;
using System.Collections.Generic;
using UnityEngine;

namespace HypnoCode.Sea;

internal static class SeaWrecks
{
	internal static readonly string[] Real = new string[9] { "shipwreck_karve_bottomboards", "shipwreck_karve_bow", "shipwreck_karve_dragonhead", "shipwreck_karve_stern", "shipwreck_karve_sternpost", "shipwreck_vikingship_front", "shipwreck_vikingship_frontpiece", "shipwreck_vikingship_mast1", "shipwreck_vikingship_rear" };

	internal static readonly string[] Whole = new string[4] { "ShipWreck01", "ShipWreck02", "ShipWreck03", "ShipWreck04" };

	internal static readonly string[] DeepNorth = new string[3] { "frozenship", "frozenship02", "frozenship03" };

	internal static readonly string[] Asked = new string[29]
	{
		"shipwreck_drakkar_bottomboards", "shipwreck_drakkar_bow", "shipwreck_drakkar_bow_drachen", "shipwreck_drakkar_dragonhead", "shipwreck_drakkar_mast", "shipwreck_drakkar_ribs", "shipwreck_drakkar_stern", "shipwreck_karve_bottomboards", "shipwreck_karve_bow", "shipwreck_karve_mast",
		"shipwreck_karve_ribs", "shipwreck_karve_stern", "shipwreck_longship_bottomboards", "shipwreck_longship_bow", "shipwreck_longship_mast", "shipwreck_longship_ribs", "shipwreck_longship_stern", "ShipWreck01", "ShipWreck02", "ShipWreck03",
		"ShipWreck04", "VikingGraveyard01", "VikingGraveyard02", "VikingGraveyard03", "VikingGraveyard04", "VikingGraveyard05", "frozenship", "frozenship02", "frozenship03"
	};

	internal static string[] Pool()
	{
		ZNetScene instance = ZNetScene.instance;
		List<string> list = new List<string>();
		string[] real = Real;
		foreach (string text in real)
		{
			if (instance == null || instance.GetPrefab(text) != null)
			{
				list.Add(text);
			}
		}
		if (instance != null)
		{
			real = Whole;
			foreach (string text2 in real)
			{
				if (instance.GetPrefab(text2) != null)
				{
					list.Add(text2);
				}
			}
		}
		if (instance != null)
		{
			real = DeepNorth;
			foreach (string text3 in real)
			{
				if (instance.GetPrefab(text3) != null)
				{
					list.Add(text3);
				}
			}
		}
		return list.ToArray();
	}

	internal static void Thaw(GameObject go)
	{
		ZNetScene instance = ZNetScene.instance;
		GameObject gameObject = ((instance != null) ? instance.GetPrefab("VikingShip") : null);
		if (gameObject == null || go == null)
		{
			return;
		}
		Material material = null;
		Material material2 = null;
		Renderer[] componentsInChildren = gameObject.GetComponentsInChildren<Renderer>(includeInactive: true);
		for (int i = 0; i < componentsInChildren.Length; i++)
		{
			Material[] sharedMaterials = componentsInChildren[i].sharedMaterials;
			foreach (Material material3 in sharedMaterials)
			{
				if (!(material3 == null))
				{
					if (material == null && material3.name.StartsWith("ship_worn", StringComparison.Ordinal))
					{
						material = material3;
					}
					else if (material2 == null && material3.name == "sail")
					{
						material2 = material3;
					}
				}
			}
		}
		componentsInChildren = go.GetComponentsInChildren<Renderer>(includeInactive: true);
		foreach (Renderer renderer in componentsInChildren)
		{
			Material[] sharedMaterials2 = renderer.sharedMaterials;
			bool flag = false;
			for (int k = 0; k < sharedMaterials2.Length; k++)
			{
				if (!(sharedMaterials2[k] == null))
				{
					string name = sharedMaterials2[k].name;
					if (material != null && name.StartsWith("ship_frozen_mat", StringComparison.Ordinal))
					{
						sharedMaterials2[k] = material;
						flag = true;
					}
					else if (material2 != null && name.StartsWith("sail_frozen", StringComparison.Ordinal))
					{
						sharedMaterials2[k] = material2;
						flag = true;
					}
				}
			}
			if (flag)
			{
				renderer.sharedMaterials = sharedMaterials2;
			}
		}
	}

	internal static void Float(GameObject go, float share = 0.4f)
	{
		(go.GetComponent<WreckBob>() ?? go.AddComponent<WreckBob>()).Share = share;
	}

	internal static bool Wintry(string name)
	{
		if (!name.EndsWith("_DN", StringComparison.Ordinal))
		{
			return name.StartsWith("FrozenShip", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}
}
