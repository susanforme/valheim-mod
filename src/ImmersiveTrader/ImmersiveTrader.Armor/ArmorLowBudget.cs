using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace ImmersiveTrader.Armor;

internal static class ArmorLowBudget
{
	internal static void Validate(AssetBundle bundle, JObject data, int budget)
	{
		int num = 0;
		int num2 = 0;
		int num3 = 0;
		foreach (JObject item in (JArray)data["pieces"])
		{
			GameObject gameObject = bundle.LoadAsset<GameObject>((string?)item["id"] + "_visual");
			num3 += gameObject.transform.Find("log").GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
			Transform transform = gameObject.transform.Find("attach");
			if (transform != null)
			{
				int num4 = transform.GetComponent<MeshFilter>().sharedMesh.triangles.Length / 3;
				num += num4;
				num2 += num4;
			}
			SkinnedMeshRenderer[] componentsInChildren = gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(includeInactive: true);
			foreach (SkinnedMeshRenderer obj in componentsInChildren)
			{
				int num5 = obj.sharedMesh.triangles.Length / 3;
				if (obj.name == "male")
				{
					num += num5;
				}
				else
				{
					num2 += num5;
				}
			}
		}
		if (num > budget || num2 > budget || num3 > budget)
		{
			throw new InvalidOperationException("Low-poly complete-set budget exceeded: " + num + "/" + num2 + "/" + num3 + " > " + budget);
		}
	}
}
